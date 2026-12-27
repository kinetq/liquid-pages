using Fluid;
using Fluid.Ast;
using Kinetq.LiquidPages.Builders;
using Kinetq.LiquidPages.Interfaces;
using Kinetq.LiquidPages.Models;
using Kinetq.LiquidPages.Pages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Parlot.Fluent;
using System.Globalization;
using System.Reflection;

namespace Kinetq.LiquidPages;

public class LiquidStartup : ILiquidStartup
{
    private readonly ILiquidRoutesManager _liquidRoutesManager;
    private readonly ILiquidFilterManager _liquidFilterManager;
    private readonly ILiquidRegisteredTypesManager _liquidRegisteredTypesManager;
    private readonly ITemplateOptionsManager _templateOptionsManager;
    private readonly IEnumerable<ILiquidFilter> _liquidFilters;
    private readonly IEnumerable<LiquidPageModel> _liquidPageModels;
    private readonly IEnumerable<LiquidComponentModel> _liquidComponentModels;
    private readonly IFluidParserManager _fluidParserManager;
    private readonly ILiquidComponentsManager _liquidComponentsManager;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public LiquidStartup(
        ILiquidRoutesManager liquidRoutesManager,
        IEnumerable<ILiquidFilter> liquidFilters,
        ILiquidFilterManager liquidFilterManager,
        IEnumerable<LiquidPageModel> liquidPageModels,
        IEnumerable<LiquidComponentModel> liquidComponentModels,
        ILiquidRegisteredTypesManager liquidRegisteredTypesManager,
        ITemplateOptionsManager templateOptionsManager,
        IFluidParserManager fluidParserManager,
        ILiquidComponentsManager liquidComponentsManager,
        IServiceScopeFactory serviceScopeFactory)
    {
        _liquidRoutesManager = liquidRoutesManager;
        _liquidFilters = liquidFilters;
        _liquidFilterManager = liquidFilterManager;
        _liquidPageModels = liquidPageModels;
        _liquidComponentModels = liquidComponentModels;
        _liquidRegisteredTypesManager = liquidRegisteredTypesManager;
        _templateOptionsManager = templateOptionsManager;
        _fluidParserManager = fluidParserManager;
        _liquidComponentsManager = liquidComponentsManager;
        _serviceScopeFactory = serviceScopeFactory;
    }

    public void RegisterComponents() => RegisterComponents(_ => { });

    public void RegisterComponents(Action<LiquidComponentsOptionsBuilder> buildOptionsAction)
    {
        var optionsBuilder = new LiquidComponentsOptionsBuilder();
        buildOptionsAction(optionsBuilder);
        var options = optionsBuilder.Build();

        foreach (var componentModel in _liquidComponentModels)
        {
            var componentType = componentModel.GetType();
            var attr = componentType.GetCustomAttribute<LiquidComponentAttribute>();
            if (attr == null)
                continue;

            _liquidComponentsManager.RegisterComponent(attr.ComponentName, new LiquidComponent
            {
                ComponentName = attr.ComponentName,
                LiquidTemplatePath = attr.TemplatePath,
                ComponentModelType = componentType,
                DisableTemplateCache = options.DisableTemplateCache
            });

            _liquidRegisteredTypesManager.RegisterType(componentType);

            var baseProperties = typeof(LiquidComponentModel).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var derivedProperties = componentType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var additionalProperties = derivedProperties.Where(p => !baseProperties.Any(bp => bp.Name == p.Name));

            var processedTypes = new HashSet<Type>();
            foreach (var property in additionalProperties)
                RegisterTypeRecursively(property.PropertyType, processedTypes);
        }

        // Build a Parlot parser for: {% component name [key: value ...] %}
        // Arg values support quoted strings, decimals, and identifiers (e.g. true/false).
        var argValueParser =
            Terms.String().Then(ts => ts.ToString())
            .Or(Terms.Decimal().Then(d => d.ToString(CultureInfo.InvariantCulture)))
            .Or(Terms.Identifier().Then(id => id.ToString()));

        var argParser =
            Terms.Identifier()
            .AndSkip(Terms.Char(':'))
            .And(argValueParser)
            .Then(kv => (Key: kv.Item1.ToString(), Value: kv.Item2));

        var componentNameParser =
            Terms.String().Then(ts => ts.ToString())
            .Or(Terms.Identifier().Then(id => id.ToString()));

        var componentStatementParser =
            componentNameParser
            .And(Parsers.ZeroOrMany(argParser))
            .Then(result => new ComponentTagStatement(
                result.Item1,
                result.Item2.ToDictionary(kv => kv.Key, kv => kv.Value)));

        _fluidParserManager.FluidParser.RegisterParserTag(
            "component",
            componentStatementParser,
            async (statement, writer, encoder, context) =>
            {
                var component = _liquidComponentsManager.GetComponent(statement.ComponentName);
                if (component == null)
                    return Completion.Normal;

                var componentContext = new ComponentContext
                {
                    Args = statement.Args
                };

                using var scope = _serviceScopeFactory.CreateScope();
                var componentInstance = (LiquidComponentModel)scope.ServiceProvider.GetRequiredService(component.ComponentModelType);
                await componentInstance.OnRenderAsync(componentContext);

                component.TemplateOptions ??= _templateOptionsManager.GetTemplateOptions("/");

                // Use a LiquidRoute stub so the renderer's DisableTemplateCache logic is applied.
                var componentRoute = new LiquidRoute
                {
                    RouteTemplate = $"__component__{component.ComponentName}",
                    LiquidTemplatePath = component.LiquidTemplatePath,
                    TemplateOptions = component.TemplateOptions,
                    DisableTemplateCache = component.DisableTemplateCache
                };

                var htmlRenderer = scope.ServiceProvider.GetRequiredService<IHtmlRenderer>();
                var renderModel = new RenderModel { ViewModel = componentInstance };
                string? html = await htmlRenderer.RenderHtml(renderModel, componentRoute);

                if (!string.IsNullOrEmpty(html))
                    await writer.WriteAsync(html);

                return Completion.Normal;
            });
    }

    public void RegisterFileProvider(string prefix, IFileProvider fileProvider)
    {
        if (!_liquidRegisteredTypesManager.RegisteredTypes.Any())
        {
            throw new Exception(
                "There are no registered types! Call RegisterPageModels before registering the file provider.");
        }
        
        _templateOptionsManager.RegisterTemplateOptions(prefix, fileProvider);
    }

    public void RegisterFilters()
    {
        foreach (var liquidFilter in _liquidFilters)
        {
            var filter = liquidFilter.GetFilter();
            _liquidFilterManager.RegisterFilter(filter.Name, filter.FilterDelegate);
        }
    }

    public void RegisterPageModels(Action<LiquidPagesOptionsBuilder> buildOptionsAction)
    {
        var optionsBuilder = new LiquidPagesOptionsBuilder();
        buildOptionsAction(optionsBuilder);

        var options = optionsBuilder.Build();
        foreach (var optionsPageRoute in options.PageRoutes)
        {
            var liquidPageModel = _liquidPageModels.FirstOrDefault(x => x.GetType() == optionsPageRoute.PageType);
            if (liquidPageModel == null)
            {
                continue;
            }

            var liquidPageAttribute = liquidPageModel.GetType().GetCustomAttribute<LiquidPageAttribute>();
            if (liquidPageAttribute == null)
            {
                continue;
            }

            var pageModelType = liquidPageModel.GetType();
            _liquidRoutesManager.RegisterRoute(new LiquidRoute
            {
                RouteTemplate = optionsPageRoute.RouteTemplate,
                LiquidTemplatePath = liquidPageAttribute.TemplatePath,
                PageModelType = pageModelType,
                DisableTemplateCache = options.DisableTemplateCache,
                Execute = async (request) =>
                {
                    if (request.Method == "POST")
                        await request.LiquidPageModel!.OnPostAsync(request);
                    else
                        await request.LiquidPageModel!.OnGetAsync(request);

                    return request.LiquidPageModel;
                }
            });
        }

        RegisterPageModels();
    }

    public void RegisterPageModels()
    {
        foreach (var liquidPageModel in _liquidPageModels)
        {
            var pageModelType = liquidPageModel.GetType();
            var liquidPageAttribute = liquidPageModel.GetType().GetCustomAttribute<LiquidPageAttribute>();
            if (liquidPageAttribute != null && !string.IsNullOrEmpty(liquidPageAttribute.RouteTemplate))
            {
                _liquidRoutesManager.RegisterRoute(new LiquidRoute
                {
                    RouteTemplate = liquidPageAttribute.RouteTemplate,
                    LiquidTemplatePath = liquidPageAttribute.TemplatePath,
                    PageModelType = pageModelType,
                    Execute = async (request) =>
                    {
                        if (request.Method == "POST")
                            await request.LiquidPageModel!.OnPostAsync(request);
                        else
                            await request.LiquidPageModel!.OnGetAsync(request);

                        return request.LiquidPageModel;
                    }
                });
            }

            var liquidErrorPageAttribute =
                liquidPageModel.GetType().GetCustomAttribute<LiquidErrorPageAttribute>();
            if (liquidErrorPageAttribute != null)
            {
                _liquidRoutesManager.RegisterErrorRoute((int)liquidErrorPageAttribute.StatusCode, new LiquidRoute
                {
                    LiquidTemplatePath = liquidErrorPageAttribute.TemplatePath,
                    PageModelType = pageModelType,
                    Execute = async (request) =>
                    {
                        if (request.Method == "POST")
                            await request.LiquidPageModel!.OnPostAsync(request);
                        else
                            await request.LiquidPageModel!.OnGetAsync(request);

                        return request.LiquidPageModel;
                    }
                });
            }

            _liquidRegisteredTypesManager.RegisterType(liquidPageModel.GetType());
            var derivedType = liquidPageModel.GetType();
            var baseType = typeof(LiquidPageModel);
            var baseProperties = baseType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var derivedProperties = derivedType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            var additionalProperties = derivedProperties.Where(p => !baseProperties.Any(bp => bp.Name == p.Name));

            var processedTypes = new HashSet<Type>();
            foreach (var property in additionalProperties)
            {
                RegisterTypeRecursively(property.PropertyType, processedTypes);
            }
        }
    }

    private void RegisterTypeRecursively(Type type, HashSet<Type> processedTypes)
    {
        if (processedTypes.Contains(type))
            return;

        processedTypes.Add(type);

        // Skip primitive types, strings, and other basic value types
        if (type.IsPrimitive || type == typeof(string) || type == typeof(decimal) ||
            type == typeof(DateTime) || type == typeof(DateTimeOffset) ||
            type == typeof(TimeSpan) || type == typeof(Guid) || type.IsEnum)
        {
            return;
        }

        // Handle enumerable types - recurse into element types but don't register the collection itself
        if (typeof(System.Collections.IEnumerable).IsAssignableFrom(type) && type != typeof(string))
        {
            if (type.IsGenericType)
            {
                var genericArgs = type.GetGenericArguments();
                foreach (var arg in genericArgs)
                {
                    RegisterTypeRecursively(arg, processedTypes);
                }
            }
            else if (type.IsArray)
            {
                RegisterTypeRecursively(type.GetElementType()!, processedTypes);
            }
            return;
        }

        // Register complex types only
        _liquidRegisteredTypesManager.RegisterType(type);

        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var property in properties)
        {
            RegisterTypeRecursively(property.PropertyType, processedTypes);
        }
    }
}

/// <summary>Parsed data from a {% component name [key: value ...] %} tag.</summary>
internal record ComponentTagStatement(string ComponentName, Dictionary<string, string> Args);
using System.Reflection;
using System.Text;
using Kinetq.LiquidPages.Exceptions;

namespace Kinetq.LiquidPages.Models;

/// <summary>
/// Holds the raw string arguments passed to a component via the Liquid tag.
/// </summary>
public class ComponentContext
{
    /// <summary>
    /// Raw string arguments keyed by argument name, as parsed from the Liquid template tag.
    /// For example: {% component hero title: "Hello" section_title: "World" %} produces {"title": "Hello", "section_title": "World"}.
    /// </summary>
    public IReadOnlyDictionary<string, string> Args { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// The HTTP request that triggered the page render containing this component.
    /// Populated automatically; null only when the component is rendered outside of a normal page request.
    /// </summary>
    public LiquidRequestModel? Request { get; set; }
}

/// <summary>
/// Typed component context that automatically maps string args to a strongly-typed <typeparamref name="TProps"/> object.
/// Keys are matched case-insensitively against both the property name and its snake_case equivalent, so a C# property
/// <c>SectionTitle</c> can be passed as either <c>SectionTitle:</c> or <c>section_title:</c> in the template.
/// A type conversion failure throws <see cref="ComponentPropsException"/> with a clear diagnostic message.
/// </summary>
/// <typeparam name="TProps">A <see cref="ComponentProps"/> subclass that declares the expected arguments.</typeparam>
public sealed class ComponentContext<TProps> : ComponentContext
    where TProps : ComponentProps, new()
{
    private readonly Lazy<TProps> _props;

    public ComponentContext(IReadOnlyDictionary<string, string> args)
    {
        Args = args;
        _props = new Lazy<TProps>(BindProps);
    }

    /// <summary>
    /// The strongly-typed props, lazily bound from <see cref="ComponentContext.Args"/>.
    /// </summary>
    public TProps Props => _props.Value;

    private TProps BindProps()
    {
        var props = new TProps();
        var argsLookup = new Dictionary<string, string>(Args, StringComparer.OrdinalIgnoreCase);

        var properties = typeof(TProps)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite);

        foreach (var property in properties)
        {
            // Match on PascalCase name or snake_case equivalent (e.g. SectionLabel → section_label).
            if (!argsLookup.TryGetValue(property.Name, out var strValue) &&
                !argsLookup.TryGetValue(ToSnakeCase(property.Name), out strValue))
                continue;

            var targetType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

            try
            {
                var converted = Convert.ChangeType(strValue, targetType, System.Globalization.CultureInfo.InvariantCulture);
                property.SetValue(props, converted);
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
            {
                throw new ComponentPropsException(
                    $"Component '{typeof(TProps).DeclaringType?.Name ?? typeof(TProps).Name}': " +
                    $"cannot cast prop '{property.Name}' value \"{strValue}\" to type '{property.PropertyType.Name}'. " +
                    $"Ensure the value passed in the template is compatible with '{property.PropertyType.Name}'.",
                    ex);
            }
        }

        return props;
    }

    /// <summary>Converts <c>PascalCase</c> or <c>camelCase</c> to <c>snake_case</c>.</summary>
    public static string ToSnakeCase(string name)
    {
        if (string.IsNullOrEmpty(name))
            return name;

        var sb = new StringBuilder(name.Length + 4);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsUpper(c) && i > 0)
                sb.Append('_');
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}

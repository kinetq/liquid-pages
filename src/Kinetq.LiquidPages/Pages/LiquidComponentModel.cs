using Kinetq.LiquidPages.Models;

namespace Kinetq.LiquidPages.Pages;

/// <summary>
/// Base class for all Liquid component models.
/// Implement <see cref="OnRenderAsync"/> to populate properties before the component template is rendered.
/// </summary>
public abstract class LiquidComponentModel
{
    /// <summary>
    /// Called before the component template is rendered.
    /// Populate public properties here; they become available in the Liquid template as snake_case variables.
    /// </summary>
    public abstract Task OnRenderAsync(ComponentContext context);
}

/// <summary>
/// Strongly-typed component model. Define <typeparamref name="TProps"/> as a <see cref="ComponentProps"/>
/// subclass to receive typed, auto-converted props from the Liquid tag arguments.
/// </summary>
/// <example>
/// <code>
/// public class HeroProps : ComponentProps
/// {
///     public string Title { get; set; } = string.Empty;
///     public int Count { get; set; }
/// }
///
/// [LiquidComponent("hero", "Components/Hero.liquid")]
/// public class HeroComponent : LiquidComponentModel&lt;HeroProps&gt;
/// {
///     public string Heading { get; set; } = string.Empty;
///
///     public override Task OnRenderAsync(ComponentContext&lt;HeroProps&gt; context)
///     {
///         Heading = context.Props.Title;
///         return Task.CompletedTask;
///     }
/// }
/// </code>
/// </example>
/// <typeparam name="TProps">A <see cref="ComponentProps"/> subclass declaring the expected arguments.</typeparam>
public abstract class LiquidComponentModel<TProps> : LiquidComponentModel
    where TProps : ComponentProps, new()
{
    /// <summary>
    /// Bridges the base <see cref="ComponentContext"/> to the typed <see cref="ComponentContext{TProps}"/>.
    /// Do not override this method; override <see cref="OnRenderAsync(ComponentContext{TProps})"/> instead.
    /// </summary>
    public sealed override Task OnRenderAsync(ComponentContext context)
        => OnRenderAsync(new ComponentContext<TProps>(context.Args) { Request = context.Request });

    /// <summary>
    /// Called before the component template is rendered.
    /// <paramref name="context"/>.Props exposes the strongly-typed, auto-converted arguments.
    /// </summary>
    public abstract Task OnRenderAsync(ComponentContext<TProps> context);
}
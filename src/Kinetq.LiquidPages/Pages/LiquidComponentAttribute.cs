namespace Kinetq.LiquidPages.Pages;

/// <summary>
/// Marks a class as a Liquid component model, associating it with a component name
/// (used in the {% component %} tag) and a Liquid template file path.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class LiquidComponentAttribute : Attribute
{
    /// <summary>The name used to invoke the component in a Liquid template: {% component name %}.</summary>
    public string ComponentName { get; }

    /// <summary>Relative path to the component's Liquid template file.</summary>
    public string TemplatePath { get; }

    public LiquidComponentAttribute(string componentName, string templatePath)
    {
        ComponentName = componentName;
        TemplatePath = templatePath;
    }
}

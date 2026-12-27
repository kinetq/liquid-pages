using Fluid;

namespace Kinetq.LiquidPages.Models;

public class LiquidComponent
{
    public required string ComponentName { get; init; }
    public required string LiquidTemplatePath { get; init; }
    public required Type ComponentModelType { get; init; }
    public TemplateOptions? TemplateOptions { get; set; }
    public bool DisableTemplateCache { get; set; }
}
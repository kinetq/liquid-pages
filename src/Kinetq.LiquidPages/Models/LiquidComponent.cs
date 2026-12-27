using Fluid;

namespace Kinetq.LiquidPages.Models;

public class LiquidComponent
{
    public string ComponentName { get; init; }
    public string LiquidTemplatePath { get; init; }
    public Func<LiquidRequestModel, Task<object>> Execute { get; init; }
    public Type? ComponentModelType { get; init; }
    public TemplateOptions? TemplateOptions { get; set; }
    public bool DisableTemplateCache { get; set; }
}
}
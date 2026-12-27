using Kinetq.LiquidPages.Models;

namespace Kinetq.LiquidPages.Builders;

public class LiquidComponentsOptionsBuilder
{
    private readonly LiquidComponentsOptions _options = new();

    public LiquidComponentsOptionsBuilder DisableTemplateCache()
    {
        _options.DisableTemplateCache = true;
        return this;
    }

    internal LiquidComponentsOptions Build() => _options;
}

using Kinetq.LiquidPages.Models;
using Kinetq.LiquidPages.Pages;

namespace Kinetq.LiquidPages.AspNetCore.Sample.Components;

public class HeroProps : ComponentProps
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
}

[LiquidComponent("hero", "Components/Hero.liquid")]
public class Hero : LiquidComponentModel<HeroProps>
{
    public string Heading { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;

    public override Task OnRenderAsync(ComponentContext<HeroProps> context)
    {
        Heading = context.Props.Title;
        Subtitle = context.Props.Subtitle;
        return Task.CompletedTask;
    }
}

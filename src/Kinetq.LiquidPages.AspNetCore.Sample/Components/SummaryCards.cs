using Kinetq.LiquidPages.Models;
using Kinetq.LiquidPages.Pages;

namespace Kinetq.LiquidPages.AspNetCore.Sample.Components;

public class SummaryCardsProps : ComponentProps
{
    public string SectionLabel { get; set; } = string.Empty;
}

public class StatCard
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

[LiquidComponent("summary_cards", "Components/SummaryCards.liquid")]
public class SummaryCards : LiquidComponentModel<SummaryCardsProps>
{
    public string SectionLabel { get; set; } = string.Empty;
    public IList<StatCard> Cards { get; set; } = [];

    public override Task OnRenderAsync(ComponentContext<SummaryCardsProps> context)
    {
        SectionLabel = context.Props.SectionLabel;
        Cards =
        [
            new StatCard { Label = "Requests/sec", Value = "18,420" },
            new StatCard { Label = "Avg Latency",  Value = "23 ms"  },
            new StatCard { Label = "P95 Latency",  Value = "71 ms"  },
            new StatCard { Label = "Error Rate",   Value = "0.14%"  }
        ];
        return Task.CompletedTask;
    }
}

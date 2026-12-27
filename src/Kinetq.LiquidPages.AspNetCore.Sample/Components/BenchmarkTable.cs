using Kinetq.LiquidPages.Models;
using Kinetq.LiquidPages.Pages;

namespace Kinetq.LiquidPages.AspNetCore.Sample.Components;

public class BenchmarkTableProps : ComponentProps
{
    public string Caption { get; set; } = string.Empty;
}

public class BenchmarkRow
{
    public string Endpoint  { get; set; } = string.Empty;
    public int    Rps       { get; set; }
    public int    P95       { get; set; }
    public string ErrorRate { get; set; } = string.Empty;
}

[LiquidComponent("benchmark_table", "Components/BenchmarkTable.liquid")]
public class BenchmarkTable : LiquidComponentModel<BenchmarkTableProps>
{
    public string Caption { get; set; } = string.Empty;
    public IList<BenchmarkRow> Rows { get; set; } = [];

    public override Task OnRenderAsync(ComponentContext<BenchmarkTableProps> context)
    {
        Caption = context.Props.Caption;

        string[] endpoints = ["GET /", "GET /products", "GET /search", "GET /cart", "POST /checkout", "GET /api/items"];

        var rows = endpoints
            .Select((endpoint, i) => new BenchmarkRow
            {
                Endpoint  = endpoint,
                Rps       = (9000 + i) * 2,
                P95       = (18 + i + 1) * 3,
                ErrorRate = $"0.{i + 1}%"
            });

        Rows = context.Request?.QueryParams?["sort"] switch
        {
            "rps" => rows.OrderByDescending(r => r.Rps).ToList<BenchmarkRow>(),
            "p95" => rows.OrderBy(r => r.P95).ToList<BenchmarkRow>(),
            _     => rows.ToList<BenchmarkRow>()
        };

        return Task.CompletedTask;
    }
}

using Kinetq.LiquidPages.Models;
using Kinetq.LiquidPages.Pages;
using Microsoft.Extensions.Logging;

namespace Kinetq.LiquidPages.SimpleW.Sample.Pages;

[LiquidPage("/", "Pages/Home.liquid")]
public class HomeModel : LiquidPageModel
{
    private readonly ILogger<HomeModel> _logger;

    public HomeModel(ILogger<HomeModel> logger)
    {
        _logger = logger;
    }

    public string Title { get; set; } = "LiquidPages Components Demo";

    public override Task OnGetAsync(LiquidRequestModel request)
    {
        return Task.CompletedTask;
    }
}

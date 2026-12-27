namespace Kinetq.LiquidPages.Models;

public class RenderModel
{
    public object ViewModel { get; set; }
    public LiquidRequestModel? Request { get; set; }
    public IServiceProvider? ServiceProvider { get; set; }
}
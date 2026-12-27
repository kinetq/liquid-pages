using AspNetStatic;
using Kinetq.LiquidPages.AspNetCore;
using Kinetq.LiquidPages.AspNetCore.Static;
using Kinetq.LiquidPages.Helpers;
using Kinetq.LiquidPages.Interfaces;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLiquidPages(typeof(Program).Assembly);

builder.Services.AddSingleton<IStaticResourcesInfoProvider, LiquidPagesStaticResourcesInfoProvider>();
builder.Services.AddSingleton<Func<LiquidPagesStaticResourcesInfoProvider, Task>>((provider =>
{
    var liquidRoutesManager = provider.GetRequiredService<ILiquidRoutesManager>();
    return async infoProvider =>
    {
        // OutFile paths are relative to the static-output folder so the
        // generated site works when opened directly from the file system.
        infoProvider.Add(new PageResource("/") { OutFile = "index.html" });
        infoProvider.Add(new CssResource("/css/site.css") { OutFile = "css/site.css" });
        infoProvider.Add(new JsResource("/js/site.js") { OutFile = "js/site.js" });
    };
}));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var startup = scope.ServiceProvider.GetRequiredService<ILiquidStartup>();
    startup.RegisterPageModels();
    startup.RegisterComponents();

    startup.RegisterFileProvider("/", new EmbeddedFileProvider(typeof(Program).Assembly));
}

app.MapStaticAssets();
app.UseLiquidPages();

var generateOnly = args.Contains("--generate");
var staticOutputPath = Path.Combine(builder.Environment.ContentRootPath, "static-output");

app.GenerateStaticContent(
    staticOutputPath,
    exitWhenDone: generateOnly);

await app.RunAsync();

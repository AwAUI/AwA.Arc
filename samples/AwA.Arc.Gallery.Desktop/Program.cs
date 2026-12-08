using System;
using AwA.Arc.Gallery;
using AwAUI.Desktop;
using AwAUI.DevTools;

bool preferGpu = Array.IndexOf(args, "--software") < 0;
bool openDevTools = Array.IndexOf(args, "--devtools") >= 0;
bool dark = Array.IndexOf(args, "--dark") >= 0;
string? page = Option("--page");

return AwAppBuilder.Create()
    .UsePlatformDetect()
    .UseGpuRenderer(preferGpu)
    .UseDefaultTextEngine()
    .ConfigureHost((host, ctx) =>
    {
        var panel = DevToolsPanel.Attach(host, ctx.Platform, ctx.Renderer, ctx.TextEngine);
        if (openDevTools)
        {
            panel.Open();
        }
    })
    .RunApplication(new ArcGalleryApp(page, dark), args);

string? Option(string name)
{
    int i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

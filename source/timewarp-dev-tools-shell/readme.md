# TimeWarp.DevTools.Shell

Blazor Server shell for [TimeWarp DevTools](https://github.com/TimeWarpEngineering/timewarp-dev-tools).
It hosts plugins written against `TimeWarp.DevTools.Abstractions`: chrome with the product name,
plugin navigation and a theme switch, one route per plugin (`/{plugin-id}`), and an error panel
when a plugin throws. The built-in About plugin lists the registered plugins and answers
`GET /_devtools/plugins`.

The shell fills the window: the header and the navigation stay in place and the content area
scrolls, so a plugin page needs no `overflow` rule. Scroll bars and native controls follow the
active theme (`color-scheme`).

```csharp
WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(args);
webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddPlugin<MyPlugin>());
webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>(); // TimeWarp.Mediator.Generators in the host

WebApplication webApplication = webApplicationBuilder.Build();
webApplication.MapStaticAssets();
webApplication.MapTimeWarpDevTools();
webApplication.Run();
```

Development only. No authentication.

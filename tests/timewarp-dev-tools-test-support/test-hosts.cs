#region Purpose
// Create in-process State servers and interactive bUnit contexts.
#endregion

#region Design
// Each runfile registers its own generated mediator. bUnit supplies its own renderer services.
#endregion

namespace TimeWarp.DevTools.TestSupport;

public static class TestHosts
{
  public static async Task<WebApplication> StartStateAsync(Action<IServiceCollection> registerMediator)
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
    webApplicationBuilder.WebHost.UseTestServer();
    webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddState());
    registerMediator(webApplicationBuilder.Services);
    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.MapTimeWarpDevTools();
    await webApplication.StartAsync();
    return webApplication;
  }

  public static BunitContext NewContext(IServiceCollection hostServiceCollection)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddRazorComponents().AddInteractiveServerComponents();
    HashSet<Type> serverTypes = [.. serviceCollection.Select(serviceDescriptor => serviceDescriptor.ServiceType)];

    BunitContext bunitContext = new();
    bunitContext.JSInterop.Mode = JSRuntimeMode.Loose;
    foreach (ServiceDescriptor serviceDescriptor in hostServiceCollection.Where(serviceDescriptor => !serverTypes.Contains(serviceDescriptor.ServiceType)))
    {
      bunitContext.Services.Add(serviceDescriptor);
    }

    bunitContext.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    return bunitContext;
  }
}

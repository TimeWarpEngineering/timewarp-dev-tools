#region Purpose
// Adds a composed TimeWarp DevTools host to an Aspire AppHost, in run mode only.
#endregion

#region Design
// The shell is a library and each app composes its own thin host (the plugins it wants), so the
// AppHost names that host project: AddTimeWarpDevTools<Projects.my_devtools_host>(), or the csproj
// path. There is no packaged default host. Aspire 17 made AddProject obsolete; both overloads go
// through AddDotnetProject (Aspire.Hosting.Dotnet) with the project path.
// Run mode: the project resource gets one http endpoint named "http" (the launch profile is
// excluded, so the endpoint does not depend on launchSettings.json), ASPNETCORE_ENVIRONMENT is
// Development, the dashboard link reads "TimeWarp DevTools", and ExcludeFromManifest is set.
// Publish mode: nothing is added to the model. The method returns a builder over a resource that
// is not in the model, so the caller can chain without branching on the mode, and publish output
// has no reference to DevTools. Same facts as AddTimeWarpStateDevTools in timewarp-state.
// Development only: no authentication, and the endpoint is the localhost endpoint Aspire allocates.
#endregion

namespace TimeWarp.DevTools.Hosting;

public static class TimeWarpDevToolsHosting
{
  public const string DefaultResourceName = "timewarp-dev-tools";

  public const string UiEndpointName = "http";

  public const string DashboardLinkText = "TimeWarp DevTools";

  public const string AspNetCoreEnvironmentVariable = "ASPNETCORE_ENVIRONMENT";

  public const string DevelopmentEnvironmentName = "Development";
}

public static class TimeWarpDevToolsHostingExtensions
{
  public static IResourceBuilder<DotnetProjectResource> AddTimeWarpDevTools<TProject>
  (
    this IDistributedApplicationBuilder distributedApplicationBuilder,
    string name = TimeWarpDevToolsHosting.DefaultResourceName
  )
    where TProject : IProjectMetadata, new()
  {
    ArgumentNullException.ThrowIfNull(distributedApplicationBuilder);
    return distributedApplicationBuilder.AddTimeWarpDevTools(new TProject().ProjectPath, name);
  }

  public static IResourceBuilder<DotnetProjectResource> AddTimeWarpDevTools
  (
    this IDistributedApplicationBuilder distributedApplicationBuilder,
    string projectPath,
    string name = TimeWarpDevToolsHosting.DefaultResourceName
  )
  {
    ArgumentNullException.ThrowIfNull(distributedApplicationBuilder);
    ArgumentException.ThrowIfNullOrWhiteSpace(projectPath);
    ArgumentException.ThrowIfNullOrWhiteSpace(name);

    string fullPath = Path.GetFullPath(projectPath, distributedApplicationBuilder.AppHostDirectory);
    if (!distributedApplicationBuilder.ExecutionContext.IsRunMode)
    {
      string workingDirectory = Path.GetDirectoryName(fullPath) ?? distributedApplicationBuilder.AppHostDirectory;
      return distributedApplicationBuilder.CreateResourceBuilder(new DotnetProjectResource(name, workingDirectory));
    }

    return distributedApplicationBuilder
      .AddDotnetProject(name, fullPath, projectResourceOptions => projectResourceOptions.ExcludeLaunchProfile = true)
      .WithHttpEndpoint(name: TimeWarpDevToolsHosting.UiEndpointName)
      .WithEnvironment
      (
        TimeWarpDevToolsHosting.AspNetCoreEnvironmentVariable,
        TimeWarpDevToolsHosting.DevelopmentEnvironmentName
      )
      .WithUrlForEndpoint
      (
        TimeWarpDevToolsHosting.UiEndpointName,
        resourceUrlAnnotation => resourceUrlAnnotation.DisplayText = TimeWarpDevToolsHosting.DashboardLinkText
      )
      .ExcludeFromManifest();
  }
}

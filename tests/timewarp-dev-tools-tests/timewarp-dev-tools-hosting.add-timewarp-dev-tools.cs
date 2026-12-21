#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-hosting/timewarp-dev-tools-hosting.csproj
#:property PublishAot=false

#region Purpose
// Aspire model test for AddTimeWarpDevTools: run mode adds the DevTools host with a labelled http
// endpoint, Development environment, and no manifest entry; publish mode adds nothing.
#endregion

#region Design
// Model only, like timewarp-architecture's state-dev-tools-model-tests.cs: the builder is created
// with the operation's arguments and never built, so nothing starts. Environment callbacks run
// against a run-mode context. The host project is this repo's standalone host; both overloads
// (csproj path and IProjectMetadata) are checked. Literals, not the package constants, so a
// changed constant fails here.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace TimeWarpDevToolsHosting_
{
  using Aspire.Hosting;
  using Aspire.Hosting.ApplicationModel;
  using Aspire.Hosting.Dotnet;
  using TimeWarp.DevTools.Hosting;

  [TestTag("Hosting")]
  public class AddTimeWarpDevTools_Given_
  {
    private const string ResourceName = "timewarp-dev-tools";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<AddTimeWarpDevTools_Given_>();

    public static async Task RunMode_Should_AddDevToolsWithLabelledHttpEndpoint()
    {
      IDistributedApplicationBuilder distributedApplicationBuilder = NewBuilder([]);
      distributedApplicationBuilder.ExecutionContext.IsRunMode.ShouldBeTrue();

      IResourceBuilder<DotnetProjectResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpDevTools(HostProjectPath());

      DotnetProjectResource dotnetProjectResource = distributedApplicationBuilder.Resources.OfType<DotnetProjectResource>().Single(candidateDotnetProjectResource => candidateDotnetProjectResource.Name == ResourceName);
      dotnetProjectResource.ShouldBeSameAs(resourceBuilder.Resource);
      dotnetProjectResource.Annotations.OfType<EndpointAnnotation>().Select(endpointAnnotation => endpointAnnotation.Name).ShouldBe(["http"]);
      dotnetProjectResource.Annotations.OfType<EndpointAnnotation>().Single().UriScheme.ShouldBe("http");
      dotnetProjectResource.Annotations.OfType<ResourceUrlsCallbackAnnotation>().ShouldNotBeEmpty();
      dotnetProjectResource.Annotations.OfType<ManifestPublishingCallbackAnnotation>()
        .ShouldContain(manifestPublishingCallbackAnnotation => manifestPublishingCallbackAnnotation == ManifestPublishingCallbackAnnotation.Ignore);

      Dictionary<string, object> environment = await RunModeEnvironmentAsync(dotnetProjectResource);
      environment["ASPNETCORE_ENVIRONMENT"].ShouldBe("Development");
    }

    public static async Task ProjectMetadata_Should_AddTheSameResource()
    {
      IDistributedApplicationBuilder distributedApplicationBuilder = NewBuilder([]);

      distributedApplicationBuilder.AddTimeWarpDevTools<StandaloneHostProject>("devtools");

      DotnetProjectResource dotnetProjectResource = distributedApplicationBuilder.Resources.OfType<DotnetProjectResource>().Single(candidateDotnetProjectResource => candidateDotnetProjectResource.Name == "devtools");
      dotnetProjectResource.Annotations.OfType<EndpointAnnotation>().Select(endpointAnnotation => endpointAnnotation.Name).ShouldBe(["http"]);
      await Task.CompletedTask;
    }

    public static async Task PublishMode_Should_AddNothing()
    {
      IDistributedApplicationBuilder distributedApplicationBuilder = NewBuilder(["--operation", "publish"]);
      distributedApplicationBuilder.ExecutionContext.IsPublishMode.ShouldBeTrue();

      IResourceBuilder<DotnetProjectResource> resourceBuilder = distributedApplicationBuilder.AddTimeWarpDevTools(HostProjectPath())
        .WithEnvironment("CHAINED", "still-works");

      resourceBuilder.Resource.Name.ShouldBe(ResourceName);
      distributedApplicationBuilder.Resources.ShouldNotContain(resource => resource.Name == ResourceName);
      distributedApplicationBuilder.Resources.ShouldNotContain(resource => resource == resourceBuilder.Resource);
      await Task.CompletedTask;
    }

    private static IDistributedApplicationBuilder NewBuilder(string[] args) =>
      DistributedApplication.CreateBuilder(new DistributedApplicationOptions { Args = args, DisableDashboard = true });

    private static async Task<Dictionary<string, object>> RunModeEnvironmentAsync(IResource resource)
    {
      EnvironmentCallbackContext environmentCallbackContext = new(new DistributedApplicationExecutionContext(DistributedApplicationOperation.Run), resource);
      foreach (EnvironmentCallbackAnnotation environmentCallbackAnnotation in resource.Annotations.OfType<EnvironmentCallbackAnnotation>())
      {
        await environmentCallbackAnnotation.Callback(environmentCallbackContext);
      }

      return environmentCallbackContext.EnvironmentVariables.ToDictionary(keyValuePair => keyValuePair.Key, keyValuePair => keyValuePair.Value);
    }

    internal static string HostProjectPath([CallerFilePath] string callerPath = "")
    {
      DirectoryInfo? directoryInfo = new FileInfo(callerPath).Directory;
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      string root = directoryInfo?.FullName ?? throw new InvalidOperationException($"No timewarp-dev-tools.slnx above {callerPath}.");
      return Path.Combine(root, "source", "timewarp-dev-tools-host", "timewarp-dev-tools-host.csproj");
    }
  }

  public sealed class StandaloneHostProject : IProjectMetadata
  {
    public string ProjectPath => AddTimeWarpDevTools_Given_.HostProjectPath();
  }
}

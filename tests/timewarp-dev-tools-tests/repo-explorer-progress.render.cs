#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package bunit
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// The Repo Explorer page's loading line (task 024): the stage, the project count and the elapsed time
// while a load runs; the summary and total time once it finishes; the message, with no progress line,
// when it fails; and the new load's stage when another choice replaces the load the page waits on.
#endregion

#region Design
// Renders RepoExplorerPage with bUnit the way repo-explorer-tree.render.cs does: the services
// AddTimeWarpDevTools registers (minus the server Razor component services), the generated mediator,
// an interactive renderer and loose JS interop. The loader is scripted: the test pushes each progress
// report into the running load and then finishes it with a one-project in-memory solution or fails
// it, so the page is caught at each stage. The mapping count it pushes stands in for the map builder,
// whose own n of N reports repository-explorer.progress.cs checks on the fixture. A superseding Open
// is called on the RepositoryExplorer singleton, as another circuit would. Each repository is an
// empty temp folder, which is all RepositoryExplorer checks before it calls the loader.
// The wait after the superseding Open finishes is WaitForAssertionAsync, not the blocking WaitForAssertion.
// The later load is a Task.Run task. The test's await on it can resume inline on the thread that
// finished it, ahead of the page's LatestAsync continuation, which is still waiting on the earlier
// load's map build. A blocking wait there holds that thread, so the page never adopts the result
// until the wait times out (task 027, CI red on master and PR #27).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerProgress_
{
  using System.Collections.Immutable;
  using Bunit;
  using Microsoft.AspNetCore.Components;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Components.Pages;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("RepoExplorer")]
  [Timeout(120_000)]
  public class Progress_Given_
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private static string TempRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Progress_Given_>();

    public static async Task IdlePage_Should_KeepItsMapOnFailureAndFollowTheNextOpen()
    {
      string root = Repository("idle");
      string laterRoot = Repository("next");
      await using BunitContext bunitContext = ProgressHost.NewContext(root);
      ScriptedRepositoryLoader scriptedRepositoryLoader = ProgressHost.Loader(bunitContext);
      RepositoryExplorer repositoryExplorer = bunitContext.Services.GetRequiredService<RepositoryExplorer>();
      IRenderedComponent<RepoExplorerPage> renderedComponent = bunitContext.Render<RepoExplorerPage>();
      await scriptedRepositoryLoader.StartedAsync(root).WaitAsync(Wait);
      scriptedRepositoryLoader.Finish(root);
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-summary]").ShouldNotBeNull(), Wait);

      await repositoryExplorer.OpenAsync(Path.Combine(root, "missing"));
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-out-of-date]").TextContent.ShouldContain(Path.Combine(root, "missing")), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-root]").TextContent.ShouldBe(root);
      renderedComponent.Find("[data-qa=repo-explorer-summary]").ShouldNotBeNull();

      await repositoryExplorer.OpenAsync("");
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-out-of-date]").TextContent.ShouldContain("empty path"), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-out-of-date]").TextContent.ShouldContain("Change repository");
      renderedComponent.Find("[data-qa=repo-explorer-root]").TextContent.ShouldBe(root);
      renderedComponent.Find("[data-qa=repo-explorer-summary]").ShouldNotBeNull();

      Task<RepositoryExplorerResult> later = repositoryExplorer.OpenAsync(laterRoot);
      await scriptedRepositoryLoader.StartedAsync(laterRoot).WaitAsync(Wait);
      scriptedRepositoryLoader.Finish(laterRoot);
      await later.WaitAsync(Wait);
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-root]").TextContent.ShouldBe(laterRoot), Wait);
      renderedComponent.FindAll("[data-qa=repo-explorer-out-of-date]").ShouldBeEmpty();
    }

    public static async Task ReplacedLoadFinishingAfterFailure_Should_AppearInTheChooser()
    {
      string root = Repository("replaced");
      await using BunitContext bunitContext = ProgressHost.NewContext(root);
      ScriptedRepositoryLoader scriptedRepositoryLoader = ProgressHost.Loader(bunitContext);
      RepositoryExplorer repositoryExplorer = bunitContext.Services.GetRequiredService<RepositoryExplorer>();
      IRenderedComponent<RepoExplorerPage> renderedComponent = bunitContext.Render<RepoExplorerPage>();
      await scriptedRepositoryLoader.StartedAsync(root).WaitAsync(Wait);

      await repositoryExplorer.OpenAsync(Path.Combine(root, "missing"));
      await renderedComponent.WaitForAssertionAsync(() => renderedComponent.Find("[data-qa=repo-explorer-message]").TextContent.ShouldContain("missing"), Wait);
      renderedComponent.FindAll("[data-qa=repo-explorer-recent-root]").ShouldBeEmpty();

      scriptedRepositoryLoader.Finish(root);
      await renderedComponent.WaitForAssertionAsync(() => renderedComponent.Find("[data-qa=repo-explorer-recent-root]").GetAttribute("data-root").ShouldBe(root), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-message]").TextContent.ShouldContain("missing");
    }

    public static async Task SetupOnce()
    {
      TempRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-progress-" + Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(TempRoot);
      await Task.CompletedTask;
    }

    public static async Task CleanUpOnce()
    {
      try
      {
        Directory.Delete(TempRoot, recursive: true);
      }
      catch (IOException)
      {
      }

      await Task.CompletedTask;
    }

    public static async Task RunningLoad_Should_ShowTheStageTheCountAndTheElapsedTime()
    {
      string repositoryRoot = Repository("running");
      await using BunitContext bunitContext = ProgressHost.NewContext(repositoryRoot);
      ScriptedRepositoryLoader scriptedRepositoryLoader = ProgressHost.Loader(bunitContext);
      IRenderedComponent<RepoExplorerPage> renderedComponent = bunitContext.Render<RepoExplorerPage>();
      IProgress<RepositoryLoadProgress> progress = await scriptedRepositoryLoader.StartedAsync(repositoryRoot).WaitAsync(Wait);

      renderedComponent.WaitForAssertion(() => Stage(renderedComponent).ShouldBe("OpeningSolution|Opening the solution..."), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-load-root]").TextContent.ShouldBe(repositoryRoot);

      progress.Report(RepositoryLoadProgress.Finished(RepositoryLoadStage.OpeningSolution));
      progress.Report(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));
      renderedComponent.WaitForAssertion(() => Stage(renderedComponent).ShouldBe("DesignTimeBuild|Running the design-time build..."), Wait);
      renderedComponent.WaitForAssertion(() => Elapsed(renderedComponent).ShouldBeGreaterThanOrEqualTo(1), Wait);
      int seconds = Elapsed(renderedComponent);
      renderedComponent.WaitForAssertion(() => Elapsed(renderedComponent).ShouldBeGreaterThan(seconds), Wait);

      progress.Report(new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 1, 3));
      renderedComponent.WaitForAssertion(() => Stage(renderedComponent).ShouldBe("MappingProjects|Mapping projects: 1 of 3 done..."), Wait);
      progress.Report(new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 2, 3));
      renderedComponent.WaitForAssertion(() => Stage(renderedComponent).ShouldBe("MappingProjects|Mapping projects: 2 of 3 done..."), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-loading]").GetAttribute("data-done").ShouldBe("2");
      renderedComponent.Find("[data-qa=repo-explorer-loading]").GetAttribute("data-total").ShouldBe("3");

      scriptedRepositoryLoader.Finish(repositoryRoot);

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-summary]").ShouldNotBeNull(), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-load-time]").TextContent.ShouldEndWith(" ms");
      renderedComponent.FindAll("[data-qa=repo-explorer-loading]").ShouldBeEmpty();
      await Task.Delay(RepositoryExplorer.HeartbeatInterval * 2);
      renderedComponent.FindAll("[data-qa=repo-explorer-loading]").ShouldBeEmpty();
    }

    public static async Task FailedLoad_Should_ShowTheMessageNotAProgressLine()
    {
      string repositoryRoot = Repository("failing");
      await using BunitContext bunitContext = ProgressHost.NewContext(repositoryRoot);
      ScriptedRepositoryLoader scriptedRepositoryLoader = ProgressHost.Loader(bunitContext);
      IRenderedComponent<RepoExplorerPage> renderedComponent = bunitContext.Render<RepoExplorerPage>();
      IProgress<RepositoryLoadProgress> progress = await scriptedRepositoryLoader.StartedAsync(repositoryRoot).WaitAsync(Wait);
      progress.Report(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));
      renderedComponent.WaitForAssertion(() => Stage(renderedComponent).ShouldBe("DesignTimeBuild|Running the design-time build..."), Wait);

      scriptedRepositoryLoader.Fail(repositoryRoot);

      renderedComponent.WaitForAssertion
      (
        () => renderedComponent.Find("[data-qa=repo-explorer-message]").TextContent
          .ShouldBe($"Loading the repository at {repositoryRoot} failed: {ScriptedRepositoryLoader.FailureMessage}"),
        Wait
      );
      renderedComponent.FindAll("[data-qa=repo-explorer-loading]").ShouldBeEmpty();
      renderedComponent.FindAll("[data-qa=repo-explorer-load-stage]").ShouldBeEmpty();
      await Task.Delay(RepositoryExplorer.HeartbeatInterval * 2);
      renderedComponent.FindAll("[data-qa=repo-explorer-loading]").ShouldBeEmpty();
    }

    public static async Task SupersededLoad_Should_ShowTheNewLoadsStageOnly()
    {
      string earlierRoot = Repository("earlier");
      string laterRoot = Repository("later");
      await using BunitContext bunitContext = ProgressHost.NewContext(earlierRoot);
      ScriptedRepositoryLoader scriptedRepositoryLoader = ProgressHost.Loader(bunitContext);
      RepositoryExplorer repositoryExplorer = bunitContext.Services.GetRequiredService<RepositoryExplorer>();
      IRenderedComponent<RepoExplorerPage> renderedComponent = bunitContext.Render<RepoExplorerPage>();
      IProgress<RepositoryLoadProgress> earlierProgress = await scriptedRepositoryLoader.StartedAsync(earlierRoot).WaitAsync(Wait);
      earlierProgress.Report(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));
      earlierProgress.Report(new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 4, 9));
      renderedComponent.WaitForAssertion(() => Stage(renderedComponent).ShouldBe("MappingProjects|Mapping projects: 4 of 9 done..."), Wait);

      Task<RepositoryExplorerResult> later = repositoryExplorer.OpenAsync(laterRoot);

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-load-root]").TextContent.ShouldBe(laterRoot), Wait);
      Stage(renderedComponent).ShouldBe("OpeningSolution|Opening the solution...");
      Elapsed(renderedComponent).ShouldBeLessThan(5);

      earlierProgress.Report(new RepositoryLoadProgress(RepositoryLoadStage.MappingProjects, 9, 9));
      scriptedRepositoryLoader.Finish(earlierRoot);
      IProgress<RepositoryLoadProgress> laterProgress = await scriptedRepositoryLoader.StartedAsync(laterRoot).WaitAsync(Wait);
      laterProgress.Report(RepositoryLoadProgress.Started(RepositoryLoadStage.DesignTimeBuild));

      renderedComponent.WaitForAssertion(() => Stage(renderedComponent).ShouldBe("DesignTimeBuild|Running the design-time build..."), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-load-root]").TextContent.ShouldBe(laterRoot);
      renderedComponent.FindAll("[data-qa=repo-explorer-summary]").ShouldBeEmpty();

      scriptedRepositoryLoader.Finish(laterRoot);
      (await later.WaitAsync(Wait)).RepositoryMap.ShouldNotBeNull();

      await renderedComponent.WaitForAssertionAsync(() => renderedComponent.Find("[data-qa=repo-explorer-root]").TextContent.ShouldBe(laterRoot), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-summary]").ShouldNotBeNull();
      renderedComponent.FindAll("[data-qa=repo-explorer-loading]").ShouldBeEmpty();
    }

    private static string Repository(string name)
    {
      string repositoryRoot = Path.Combine(TempRoot, name);
      Directory.CreateDirectory(repositoryRoot);
      return repositoryRoot;
    }

    private static string Stage(IRenderedComponent<RepoExplorerPage> renderedComponent) =>
      renderedComponent.Find("[data-qa=repo-explorer-loading]").GetAttribute("data-stage") + "|" +
      renderedComponent.Find("[data-qa=repo-explorer-load-stage]").TextContent;

    private static int Elapsed(IRenderedComponent<RepoExplorerPage> renderedComponent)
    {
      string text = renderedComponent.Find("[data-qa=repo-explorer-load-elapsed]").TextContent;
      text.ShouldEndWith(" s");
      return int.Parse(text[..^2], System.Globalization.NumberStyles.AllowThousands, System.Globalization.CultureInfo.InvariantCulture);
    }
  }

  file static class ProgressHost
  {
    public static BunitContext NewContext(string repositoryRoot)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<ScriptedRepositoryLoader>();
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader>(serviceProvider => serviceProvider.GetRequiredService<ScriptedRepositoryLoader>());
      hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddRepoExplorer(repositoryRoot));
      hostApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();

      ServiceCollection serviceCollection = new();
      serviceCollection.AddRazorComponents().AddInteractiveServerComponents();
      HashSet<Type> serverTypes = [.. serviceCollection.Select(serviceDescriptor => serviceDescriptor.ServiceType)];

      BunitContext bunitContext = new();
      bunitContext.JSInterop.Mode = JSRuntimeMode.Loose;
      foreach (ServiceDescriptor serviceDescriptor in hostApplicationBuilder.Services.Where(serviceDescriptor => !serverTypes.Contains(serviceDescriptor.ServiceType)))
      {
        bunitContext.Services.Add(serviceDescriptor);
      }

      bunitContext.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
      return bunitContext;
    }

    public static ScriptedRepositoryLoader Loader(BunitContext bunitContext) =>
      bunitContext.Services.GetRequiredService<ScriptedRepositoryLoader>();
  }

  file sealed class ScriptedRepositoryLoader : IRepositoryLoader
  {
    public const string FailureMessage = "The scripted design-time build broke.";

    private readonly Lock RunsLock = new();
    private readonly Dictionary<string, (TaskCompletionSource<IProgress<RepositoryLoadProgress>> Started, TaskCompletionSource Finished)> Runs = new(StringComparer.Ordinal);

    public Task<IProgress<RepositoryLoadProgress>> StartedAsync(string repositoryRoot) => Run(repositoryRoot).Started.Task;

    public void Finish(string repositoryRoot) => Run(repositoryRoot).Finished.TrySetResult();

    public void Fail(string repositoryRoot) => Run(repositoryRoot).Finished.TrySetException(new IOException(FailureMessage));

    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken) =>
      LoadAsync(repositoryRoot, null, cancellationToken);

    public async Task<RepositoryLoad> LoadAsync(string repositoryRoot, IProgress<RepositoryLoadProgress>? progress, CancellationToken cancellationToken)
    {
      (TaskCompletionSource<IProgress<RepositoryLoadProgress>> startedTaskCompletionSource, TaskCompletionSource finishedTaskCompletionSource) = Run(repositoryRoot);
      startedTaskCompletionSource.TrySetResult(progress ?? throw new InvalidOperationException("RepositoryExplorer passes a progress."));
      await finishedTaskCompletionSource.Task.WaitAsync(cancellationToken).ConfigureAwait(false);

      string projectFolder = Path.Combine(repositoryRoot, "source", "app");
      AdhocWorkspace adhocWorkspace = new();
      ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, "app", "app", LanguageNames.CSharp, filePath: Path.Combine(projectFolder, "app.csproj"))
        .WithDefaultNamespace("App");
      Project project = adhocWorkspace.AddProject(projectInfo);
      adhocWorkspace.AddDocument
      (
        DocumentInfo.Create
        (
          DocumentId.CreateNewId(project.Id),
          "orders.cs",
          filePath: Path.Combine(projectFolder, "orders.cs"),
          loader: TextLoader.From(TextAndVersion.Create(SourceText.From("namespace App.Features.Orders;\n\npublic class Order;\n"), VersionStamp.Default))
        )
      );
      return RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "progress-repository.slnx"), ImmutableArray<string>.Empty, adhocWorkspace);
    }

    private (TaskCompletionSource<IProgress<RepositoryLoadProgress>> Started, TaskCompletionSource Finished) Run(string repositoryRoot)
    {
      lock (RunsLock)
      {
        if (!Runs.TryGetValue(repositoryRoot, out (TaskCompletionSource<IProgress<RepositoryLoadProgress>> Started, TaskCompletionSource Finished) run))
        {
          run = (new(TaskCreationOptions.RunContinuationsAsynchronously), new(TaskCreationOptions.RunContinuationsAsynchronously));
          Runs[repositoryRoot] = run;
        }

        return run;
      }
    }
  }
}

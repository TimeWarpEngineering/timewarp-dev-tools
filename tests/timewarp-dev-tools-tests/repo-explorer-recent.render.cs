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
// The Repo Explorer chooser's recent repositories (task 022): the popover lists the repositories this
// host run mapped, most recent first and once each, as buttons; picking one maps it without typing a
// path; a removed one shows the existing message and the list keeps working in the in-place chooser.
#endregion

#region Design
// Renders RepoExplorerPage with bUnit the way repo-explorer-progress.render.cs does: the services
// AddTimeWarpDevTools registers (minus the server Razor component services), the generated mediator,
// an interactive renderer and loose JS interop. The loader maps every root at once to a one-project
// in-memory solution, so each pick brings a map without a design-time build. Each repository is an
// empty temp folder; deleting one stands in for a repository that disappeared. The order, dedupe and
// cap rules themselves are repository-explorer.recent.cs's; this file checks the page shows them.
// Each Find and its event run inside InvokeAsync: the previous pick's handler may still re-render the
// page as it finishes, which would leave a found element's handler id stale. For the same reason the
// path box's value is awaited: the page writes it as the pick's handler ends.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerRecent_
{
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
  public class Recent_Given_
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private static string TempRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Recent_Given_>();

    public static async Task SetupOnce()
    {
      TempRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-recent-" + Guid.NewGuid().ToString("N"));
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

    public static async Task TwoRepositories_Should_ListMostRecentFirstAndPickWithoutTyping()
    {
      string configured = Repository("pick-configured");
      string other = Repository("pick-other");
      await using BunitContext bunitContext = RecentHost.NewContext(configured);
      IRenderedComponent<RepoExplorerPage> renderedComponent = bunitContext.Render<RepoExplorerPage>();
      WaitForMap(renderedComponent, configured);

      await OpenChooserAsync(renderedComponent);
      RecentRoots(renderedComponent).ShouldBe([configured]);
      CurrentRoot(renderedComponent).ShouldBe(configured);

      await OpenTypedPathAsync(renderedComponent, other);
      WaitForMap(renderedComponent, other);
      renderedComponent.FindAll("[data-qa=repo-explorer-chooser-panel]").ShouldBeEmpty();

      await OpenChooserAsync(renderedComponent);
      RecentRoots(renderedComponent).ShouldBe([other, configured]);
      CurrentRoot(renderedComponent).ShouldBe(other);
      foreach (AngleSharp.Dom.IElement recentElement in renderedComponent.FindAll("[data-qa=repo-explorer-recent-root]"))
      {
        recentElement.TagName.ShouldBe("BUTTON");
        recentElement.HasAttribute("tabindex").ShouldBeFalse();
        recentElement.GetAttribute("title").ShouldBe("Open " + recentElement.GetAttribute("data-root"));
      }

      await ClickRecentAsync(renderedComponent, configured);
      WaitForMap(renderedComponent, configured);

      await OpenChooserAsync(renderedComponent);
      RecentRoots(renderedComponent).ShouldBe([configured, other]);
      CurrentRoot(renderedComponent).ShouldBe(configured);
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-path]").GetAttribute("value").ShouldBe(configured), Wait);
    }

    public static async Task RemovedRepository_Should_ShowTheMessageAndKeepTheList()
    {
      string kept = Repository("removed-kept");
      string removed = Repository("removed-gone");
      await using BunitContext bunitContext = RecentHost.NewContext(kept);
      IRenderedComponent<RepoExplorerPage> renderedComponent = bunitContext.Render<RepoExplorerPage>();
      WaitForMap(renderedComponent, kept);
      await OpenChooserAsync(renderedComponent);
      await OpenTypedPathAsync(renderedComponent, removed);
      WaitForMap(renderedComponent, removed);
      Directory.Delete(removed);

      await OpenChooserAsync(renderedComponent);
      await ClickRecentAsync(renderedComponent, removed);

      renderedComponent.WaitForAssertion
      (
        () => renderedComponent.Find("[data-qa=repo-explorer-message]").TextContent.ShouldBe($"The repository path {removed} does not exist."),
        Wait
      );
      renderedComponent.Find("[data-qa=repo-explorer-chooser-panel]").ClassList.ShouldContain("in-place");
      RecentRoots(renderedComponent).ShouldBe([removed, kept]);
      renderedComponent.FindAll("[data-qa=repo-explorer-recent-current]").ShouldBeEmpty();

      await ClickRecentAsync(renderedComponent, kept);
      WaitForMap(renderedComponent, kept);
      await OpenChooserAsync(renderedComponent);
      RecentRoots(renderedComponent).ShouldBe([kept, removed]);
    }

    private static void WaitForMap(IRenderedComponent<RepoExplorerPage> renderedComponent, string repositoryRoot) =>
      renderedComponent.WaitForAssertion
      (
        () =>
        {
          renderedComponent.Find("[data-qa=repo-explorer-summary]").ShouldNotBeNull();
          renderedComponent.Find("[data-qa=repo-explorer-root]").TextContent.ShouldBe(repositoryRoot);
        },
        Wait
      );

    private static async Task OpenTypedPathAsync(IRenderedComponent<RepoExplorerPage> renderedComponent, string repositoryRoot)
    {
      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-path]").Input(repositoryRoot));
      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-open]").Click());
    }

    private static Task ClickRecentAsync(IRenderedComponent<RepoExplorerPage> renderedComponent, string repositoryRoot) =>
      renderedComponent.InvokeAsync(() => RecentButton(renderedComponent, repositoryRoot).Click());

    private static async Task OpenChooserAsync(IRenderedComponent<RepoExplorerPage> renderedComponent)
    {
      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-change]").Click());
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-chooser-panel]").ClassList.ShouldContain("popover"), Wait);
    }

    private static string?[] RecentRoots(IRenderedComponent<RepoExplorerPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=repo-explorer-recent-root]").Select(recentElement => recentElement.GetAttribute("data-root"))];

    private static string? CurrentRoot(IRenderedComponent<RepoExplorerPage> renderedComponent)
    {
      renderedComponent.FindAll("[data-qa=repo-explorer-recent-current]").Count.ShouldBe(1);
      return renderedComponent.Find("[data-qa=repo-explorer-recent-root][aria-current=true]").GetAttribute("data-root");
    }

    private static AngleSharp.Dom.IElement RecentButton(IRenderedComponent<RepoExplorerPage> renderedComponent, string repositoryRoot) =>
      renderedComponent.FindAll("[data-qa=repo-explorer-recent-root]").Single(recentElement => recentElement.GetAttribute("data-root") == repositoryRoot);

    private static string Repository(string name)
    {
      string repositoryRoot = Path.Combine(TempRoot, name);
      Directory.CreateDirectory(repositoryRoot);
      return repositoryRoot;
    }
  }

  file static class RecentHost
  {
    public static BunitContext NewContext(string repositoryRoot)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader, MappingRepositoryLoader>();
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
  }

  file sealed class MappingRepositoryLoader : IRepositoryLoader
  {
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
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
      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "recent-repository.slnx"), [], adhocWorkspace));
    }
  }
}

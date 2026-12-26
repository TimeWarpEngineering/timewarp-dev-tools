#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package bunit
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:project $(TestsDirectory)timewarp-dev-tools-diagrams-test-providers/timewarp-dev-tools-diagrams-test-providers.csproj
#:property PublishAot=false

#region Purpose
// The Diagrams page under a deep link (task 028): a cold link selects its diagram and its element, a
// sidebar click puts the diagram in the URL and Back restores the one before, an element click
// replaces the URL with the element's, an unknown link shows the not-found note while the sidebar
// still works (also after Back with the list hidden), Open returns to /diagrams and its default
// diagram, and the element bar and the source pane's heading link to the Repo Explorer's type
// pane only when the element or file resolves to one mapped type and the host registers the Repo
// Explorer. The rule on its own is diagram-route.match.cs.
#endregion

#region Design
// Renders DiagramsPage with bUnit the way diagrams-sidebar.render.cs does (the services
// AddTimeWarpDevTools registers minus the server Razor services, the generated mediator, an
// interactive renderer, loose JS interop, the fake diagram providers) under a CascadingValue of
// DevToolsPluginContext, which is what the shell's PluginHost cascades. RoutedPage stands in for the
// shell's router as in repo-explorer-routes.render.cs: Follow reads bUnit's NavigationManager URL
// inside a dispatcher work item and cascades a new context with its sub-path, the way the router
// does after a navigation; Back navigates to the URL before. The browser's own history and the
// drawing's highlight are diagrams-deep-links.browser.cs.
// The repository is tests/fixtures/diagrams/sample-repository. FileRepositoryLoader opens its
// projects in an AdhocWorkspace with each file's real text (the Repo Explorer's map needs the
// declarations; no restore, no design-time build). The Repo Explorer host registers both plugins on
// that root; the Diagrams-only host registers Diagrams alone, so no map is loaded. The class model
// door-parts draws Finish, Door, Lock and SmartLock: Door, Lock and SmartLock are declared in its
// folder (one type each), Finish twice in door-contracts (several), and the door machine's states
// match no type (none).
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramsDeepLinks_
{
  using System.Collections.Immutable;
  using AngleSharp.Dom;
  using Bunit;
  using Microsoft.AspNetCore.Components;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools;
  using TimeWarp.DevTools.Diagrams;
  using TimeWarp.DevTools.Diagrams.Catalog;
  using TimeWarp.DevTools.Diagrams.Components;
  using TimeWarp.DevTools.Diagrams.Components.Pages;
  using TimeWarp.DevTools.Diagrams.TestProviders;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("Diagrams")]
  [Timeout(120_000)]
  public class DeepLinks_Given_
  {
    private const string ClassModel = "class-model/source-door-model-door-class-model-door-parts";
    private const string Machine = "state-machine/source-door-model-door-machine-door";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<DeepLinks_Given_>();

    public static async Task ColdLink_Should_SelectItsDiagram()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: false);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel);

      routedPage.WaitForSelected("door-parts");
      routedPage.Find("[data-qa=diagrams-item][aria-current=true]").GetAttribute("data-name").ShouldBe("door-parts");
      routedPage.FindAll("[data-qa=diagrams-not-found]").ShouldBeEmpty();
      routedPage.FindAll("[data-qa=diagrams-element]").ShouldBeEmpty();
      await Task.CompletedTask;
    }

    public static async Task SidebarClick_Should_PutTheDiagramInTheUrlAndBackRestoresTheOneBefore()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: false);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel);
      routedPage.WaitForSelected("door-parts");

      await routedPage.ClickItemAsync("door");
      await routedPage.FollowAsync();

      routedPage.WaitForSelected("door");
      routedPage.Url.ShouldBe("/diagrams/" + Machine);

      await routedPage.BackAsync();

      routedPage.WaitForSelected("door-parts");
      routedPage.Url.ShouldBe("/diagrams/" + ClassModel);

      await routedPage.NavigateAsync(Machine);

      routedPage.WaitForSelected("door");
    }

    public static async Task BareUrl_Should_ShowTheDefaultSelection()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: false);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel);
      routedPage.WaitForSelected("door-parts");

      await routedPage.NavigateAsync("");

      routedPage.WaitForSelected("door");
      routedPage.FindAll("[data-qa=diagrams-not-found]").ShouldBeEmpty();
    }

    public static async Task UnknownLink_Should_ShowTheNotFoundNoteAndTheSidebarStillWorks()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: false);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "class-model/no-such-model");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=diagrams-not-found]").TextContent.ShouldBe("The diagram “class-model/no-such-model” was not found in this repository."));
      routedPage.FindAll("[data-qa=diagrams-selected-name]").ShouldBeEmpty();
      routedPage.FindAll("[data-qa=diagram-viewport]").ShouldBeEmpty();
      routedPage.FindAll("[data-qa=diagrams-item]").Count.ShouldBe(3);

      await routedPage.ClickItemAsync("door");
      await routedPage.FollowAsync();

      routedPage.WaitForSelected("door");
      routedPage.FindAll("[data-qa=diagrams-not-found]").ShouldBeEmpty();
      routedPage.Url.ShouldBe("/diagrams/" + Machine);
    }

    public static async Task BackToUnknownLinkWithTheListHidden_Should_KeepShowList()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: false);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "class-model/no-such-model");
      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=diagrams-not-found]").ShouldNotBeNull());

      await routedPage.ClickItemAsync("door-parts");
      await routedPage.FollowAsync();
      routedPage.WaitForSelected("door-parts");
      await routedPage.ClickAsync("[data-qa=diagrams-toggle-list]");
      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=diagrams-sidebar]").ShouldBeEmpty());

      await routedPage.BackAsync();

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=diagrams-not-found]").ShouldNotBeNull());
      routedPage.FindAll("[data-qa=diagrams-selected-name]").ShouldBeEmpty();
      routedPage.Find("[data-qa=diagrams-toggle-list]").TextContent.Trim().ShouldBe("Show list");

      await routedPage.ClickAsync("[data-qa=diagrams-toggle-list]");

      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=diagrams-item]").Count.ShouldBe(3));
      routedPage.FindAll("[data-qa=diagrams-toggle-list]").ShouldBeEmpty();
    }

    public static async Task AnotherTabOpeningADifferentRepository_Should_ClearTheDiagramLink()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: false);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel + "/elements/lock");
      routedPage.WaitForSelected("door-parts");

      DiagramWorkspace diagramWorkspace = bunitContext.Services.GetRequiredService<DiagramWorkspace>();
      await diagramWorkspace.OpenAsync(DeepLinksHost.Fixture("many-repository"));

      routedPage.WaitForAssertion(() => routedPage.Url.ShouldBe("/diagrams"));
      await routedPage.FollowAsync();
      routedPage.WaitForSelected("credit-hold");
      routedPage.FindAll("[data-qa=diagrams-element]").ShouldBeEmpty();
      routedPage.FindAll("[data-qa=diagrams-not-found]").ShouldBeEmpty();
    }

    public static async Task OpenFromANonDefaultSelection_Should_ShowTheBareUrlAndTheDefaultDiagram()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: false);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel);
      routedPage.WaitForSelected("door-parts");

      await routedPage.ClickAsync("[data-qa=diagrams-open]");
      await routedPage.FollowAsync();

      routedPage.WaitForSelected("door");
      routedPage.Url.ShouldBe("/diagrams");
      routedPage.Find("[data-qa=diagrams-item][aria-current=true]").GetAttribute("data-name").ShouldBe("door");
      routedPage.FindAll("[data-qa=diagrams-not-found]").ShouldBeEmpty();
    }

    public static async Task ChangingExplorerRoot_Should_RefreshAnOpenDiagramWithoutMappingAnotherRepository()
    {
      string otherRoot = DeepLinksHost.Fixture("plain-repository");
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: true, explorerRoot: otherRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel + "/elements/lock");
      routedPage.WaitForSelected("door-parts");
      RepositoryExplorer repositoryExplorer = bunitContext.Services.GetRequiredService<RepositoryExplorer>();
      await routedPage.WaitForAssertionAsync(() => routedPage.Find("[data-qa=diagrams-repository-mismatch]").TextContent.ShouldContain(otherRoot));
      routedPage.FindAll("[data-qa=diagrams-open-in-repo-explorer]").ShouldBeEmpty();
      repositoryExplorer.RepositoryLoadStatus.ShouldBeNull();
      repositoryExplorer.RecentRepositories.ShouldBeEmpty();

      await repositoryExplorer.OpenAsync(DeepLinksHost.Fixture("sample-repository"));
      await routedPage.WaitForAssertionAsync(() => routedPage.Find("[data-qa=diagrams-open-in-repo-explorer]").GetAttribute("href").ShouldBe("/repo-explorer/types/door-parts-lock"));
      routedPage.FindAll("[data-qa=diagrams-repository-mismatch]").ShouldBeEmpty();

      await repositoryExplorer.OpenAsync(otherRoot);
      await routedPage.WaitForAssertionAsync(() => routedPage.Find("[data-qa=diagrams-repository-mismatch]").TextContent.ShouldContain(otherRoot));
      routedPage.FindAll("[data-qa=diagrams-open-in-repo-explorer]").ShouldBeEmpty();
    }

    public static async Task LoadingAnotherExplorerRoot_Should_HideBothLinksOnRender()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel + "/elements/lock");
      await routedPage.WaitForAssertionAsync(() => routedPage.Find("[data-qa=diagrams-open-in-repo-explorer]").ShouldNotBeNull());
      string otherRoot = DeepLinksHost.Fixture("plain-repository");
      TaskCompletionSource<RepositoryLoad> taskCompletionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
      ((FileRepositoryLoader)bunitContext.Services.GetRequiredService<IRepositoryLoader>()).PendingLoad = taskCompletionSource.Task;
      Task<RepositoryExplorerResult> opening = bunitContext.Services.GetRequiredService<RepositoryExplorer>().OpenAsync(otherRoot);
      try
      {
        await routedPage.ClickAsync("[data-qa=diagrams-toggle-source]");
        await routedPage.WaitForAssertionAsync(() => routedPage.Find("[data-qa=diagrams-source-pane]").ShouldNotBeNull());
        opening.IsCompleted.ShouldBeFalse();
        routedPage.Find("[data-qa=diagrams-repository-mismatch]").TextContent.ShouldContain(otherRoot);
        routedPage.FindAll("[data-qa=diagrams-open-in-repo-explorer]").ShouldBeEmpty();
        routedPage.FindAll("a[data-qa=diagrams-source-path]").ShouldBeEmpty();
      }
      finally
      {
        taskCompletionSource.SetResult(RepositoryLoad.FromMessage("Test load finished."));
        await opening;
      }
    }

    public static async Task ElementLink_Should_ShowTheElementWithItsRepoExplorerLink()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel + "/elements/lock");

      routedPage.WaitForSelected("door-parts");
      routedPage.Find("[data-qa=diagrams-element]").GetAttribute("data-element").ShouldBe("Lock");
      routedPage.Find("[data-qa=diagram-viewport]").GetAttribute("data-selected-element").ShouldBe("Lock");
      routedPage.Find("[data-qa=diagrams-element-reference]").GetAttribute("data-copy").ShouldBe("source/door-model/door-class-model.cs:21 — Lock");
      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=diagrams-open-in-repo-explorer]").GetAttribute("href").ShouldBe("/repo-explorer/types/door-parts-lock"));
      routedPage.Find("[data-qa=diagrams-clear-element]").GetAttribute("href").ShouldBe("/diagrams/" + ClassModel);
    }

    public static async Task ElementWithOneTypeNoneOrSeveral_Should_LinkOnlyTheOne()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel + "/elements/door");
      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=diagrams-open-in-repo-explorer]").GetAttribute("href").ShouldBe("/repo-explorer/types/door-parts-door"));

      await routedPage.NavigateAsync(ClassModel + "/elements/finish");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=diagrams-element]").GetAttribute("data-element").ShouldBe("Finish"));
      routedPage.FindAll("[data-qa=diagrams-open-in-repo-explorer]").ShouldBeEmpty();

      await routedPage.NavigateAsync(ClassModel + "/elements/smartlock");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=diagrams-open-in-repo-explorer]").GetAttribute("href").ShouldBe("/repo-explorer/types/door-parts-smartlock"));

      await routedPage.NavigateAsync(Machine + "/elements/closed");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=diagrams-element]").GetAttribute("data-element").ShouldBe("Closed"));
      routedPage.FindAll("[data-qa=diagrams-open-in-repo-explorer]").ShouldBeEmpty();
    }

    public static async Task ElementClick_Should_ReplaceTheUrlWithTheElements()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel);
      routedPage.WaitForSelected("door-parts");
      int historyCount = routedPage.HistoryCount;

      await routedPage.SelectElementAsync("SmartLock");
      await routedPage.FollowAsync();

      routedPage.Url.ShouldBe("/diagrams/" + ClassModel + "/elements/smartlock");
      routedPage.LastNavigationReplaced.ShouldBeTrue();
      routedPage.HistoryCount.ShouldBe(historyCount, "an element click replaces the history entry");
      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=diagrams-element]").GetAttribute("data-element").ShouldBe("SmartLock"));
    }

    public static async Task StaleElement_Should_KeepTheDiagramAndSayTheElementIsGone()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: false);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel + "/elements/hinge");

      routedPage.WaitForSelected("door-parts");
      routedPage.Find("[data-qa=diagrams-not-found]").TextContent.ShouldBe("No element “hinge” in the diagram door-parts.");
      routedPage.FindAll("[data-qa=diagrams-element]").ShouldBeEmpty();
      await Task.CompletedTask;
    }

    public static async Task SourcePaneHeading_Should_LinkToTheFilesType()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel);
      routedPage.WaitForSelected("door-parts");

      await routedPage.ClickAsync("[data-qa=diagrams-toggle-source]");

      routedPage.WaitForAssertion(() => routedPage.Find("a[data-qa=diagrams-source-path]").GetAttribute("href").ShouldBe("/repo-explorer/types/door-doorclassmodel"));
      routedPage.Find("a[data-qa=diagrams-source-path]").TextContent.ShouldBe("source/door-model/door-class-model.cs");
    }

    public static async Task HostWithoutTheRepoExplorer_Should_DrawNoLink()
    {
      await using BunitContext bunitContext = DeepLinksHost.NewContext(withRepoExplorer: false);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, ClassModel + "/elements/lock");
      routedPage.WaitForSelected("door-parts");

      await routedPage.ClickAsync("[data-qa=diagrams-toggle-source]");

      routedPage.WaitForAssertion(() => routedPage.Find("[data-qa=diagrams-source-pane]").ShouldNotBeNull());
      routedPage.Find("[data-qa=diagrams-element]").GetAttribute("data-element").ShouldBe("Lock");
      routedPage.FindAll("[data-qa=diagrams-open-in-repo-explorer]").ShouldBeEmpty();
      routedPage.Find("[data-qa=diagrams-source-path]").TagName.ShouldBe("SPAN");
      routedPage.FindAll("a[href^='/repo-explorer']").ShouldBeEmpty();
    }
  }

  file sealed class RoutedPage
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private readonly DiagramsPlugin DiagramsPlugin = new();
    private readonly IRenderedComponent<CascadingValue<DevToolsPluginContext>> RenderedComponent;
    private readonly NavigationManager NavigationManager;

    private RoutedPage(BunitContext bunitContext, string subPath)
    {
      NavigationManager = bunitContext.Services.GetRequiredService<NavigationManager>();
      NavigationManager.NavigateTo(Link(subPath));
      RenderedComponent = bunitContext.Render<CascadingValue<DevToolsPluginContext>>
      (
        componentParameterCollectionBuilder => componentParameterCollectionBuilder
          .Add(cascadingValue => cascadingValue.Value, new DevToolsPluginContext(DiagramsPlugin, subPath))
          .AddChildContent<DiagramsPage>()
      );
      RenderedComponent.WaitForAssertion(() => RenderedComponent.Find("[data-qa=diagrams-summary]").ShouldNotBeNull(), Wait);
    }

    public string Url => "/" + NavigationManager.ToBaseRelativePath(NavigationManager.Uri);

    public int HistoryCount => BunitNavigationManager.History.Count;

    public bool LastNavigationReplaced => BunitNavigationManager.History.First().Options.ReplaceHistoryEntry;

    private Bunit.TestDoubles.BunitNavigationManager BunitNavigationManager => (Bunit.TestDoubles.BunitNavigationManager)NavigationManager;

    public static RoutedPage Render(BunitContext bunitContext, string subPath) => new(bunitContext, subPath);

    public IElement Find(string selector) => RenderedComponent.Find(selector);

    public IReadOnlyList<IElement> FindAll(string selector) => RenderedComponent.FindAll(selector);

    public Task WaitForAssertionAsync(Action assertion) => RenderedComponent.WaitForAssertionAsync(assertion, Wait);

    public void WaitForAssertion(Action assertion) => RenderedComponent.WaitForAssertion(assertion, Wait);

    public void WaitForSelected(string name) =>
      WaitForAssertion(() => Find("[data-qa=diagrams-selected-name]").TextContent.ShouldBe(name));

    public Task ClickAsync(string selector) => RenderedComponent.InvokeAsync(() => Find(selector).ClickAsync(new()));

    public Task ClickItemAsync(string name) => ClickAsync($"[data-qa=diagrams-item][data-name=\"{name}\"]");

    public Task SelectElementAsync(string elementName) =>
      RenderedComponent.InvokeAsync(() => RenderedComponent.FindComponent<DiagramViewport>().Instance.SelectElement(elementName));

    public Task FollowAsync() =>
      RenderedComponent.InvokeAsync
      (
        () =>
        {
          string relative = NavigationManager.ToBaseRelativePath(NavigationManager.Uri);
          string path = relative.Split('#', '?')[0];
          string subPath = path.Length > DiagramsPlugin.Id.Length ? path[(DiagramsPlugin.Id.Length + 1)..] : "";
          RenderedComponent.Render
          (
            componentParameterCollectionBuilder => componentParameterCollectionBuilder
              .Add(cascadingValue => cascadingValue.Value, new DevToolsPluginContext(DiagramsPlugin, subPath))
              .AddChildContent<DiagramsPage>()
          );
        }
      );

    public async Task NavigateAsync(string subPath)
    {
      NavigationManager.NavigateTo(Link(subPath));
      await FollowAsync();
    }

    public async Task BackAsync()
    {
      string previous = BunitNavigationManager.History.Skip(1).First().Uri;
      NavigationManager.NavigateTo(previous);
      await FollowAsync();
    }

    private string Link(string subPath) => new DevToolsPluginContext(DiagramsPlugin, subPath).Link(subPath);
  }

  file static class DeepLinksHost
  {
    public static BunitContext NewContext(bool withRepoExplorer, string? explorerRoot = null)
    {
      string repositoryRoot = Fixture("sample-repository");
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader, FileRepositoryLoader>();
      hostApplicationBuilder.Services.Configure<DiagramsOptions>(diagramsOptions => diagramsOptions.DebounceMilliseconds = 50);
      hostApplicationBuilder.AddTimeWarpDevTools
      (
        devToolsBuilder =>
        {
          if (withRepoExplorer)
          {
            devToolsBuilder.AddRepoExplorer(explorerRoot ?? repositoryRoot);
          }

          devToolsBuilder.AddDiagrams(repositoryRoot);
        }
      );
      hostApplicationBuilder.Services.AddFakeDiagramProviders();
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

    public static string Fixture(string name)
    {
      DirectoryInfo? directoryInfo = new FileInfo(ThisFile()).Directory;
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      string root = directoryInfo?.FullName ?? throw new InvalidOperationException("No timewarp-dev-tools.slnx above the test file.");
      return Path.Combine(root, "tests", "fixtures", "diagrams", name);
    }

    private static string ThisFile([CallerFilePath] string callerPath = "") => callerPath;
  }

  file sealed class FileRepositoryLoader : IRepositoryLoader
  {
    public Task<RepositoryLoad>? PendingLoad { get; set; }

    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken) =>
      PendingLoad ?? LoadFilesAsync(repositoryRoot);

    private static Task<RepositoryLoad> LoadFilesAsync(string repositoryRoot)
    {
      string[] solutionPaths = Directory.GetFiles(repositoryRoot, "*.slnx");
      if (solutionPaths.Length == 0)
      {
        return Task.FromResult(RepositoryLoad.FromMessage($"No .slnx file at the repository root {repositoryRoot}."));
      }

      AdhocWorkspace adhocWorkspace = new();
      foreach (string projectPath in Directory.GetFiles(repositoryRoot, "*.csproj", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
      {
        string projectName = Path.GetFileNameWithoutExtension(projectPath);
        Project project = adhocWorkspace.AddProject(ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, projectName, projectName, LanguageNames.CSharp, filePath: projectPath));
        IEnumerable<string> documentPaths = Directory.GetFiles(Path.GetDirectoryName(projectPath)!, "*.cs", SearchOption.AllDirectories)
          .Where(documentPath => !documentPath.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) && !documentPath.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
          .Order(StringComparer.Ordinal);
        foreach (string documentPath in documentPaths)
        {
          SourceText sourceText = SourceText.From(File.ReadAllText(documentPath));
          adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), Path.GetFileName(documentPath), filePath: documentPath, loader: TextLoader.From(TextAndVersion.Create(sourceText, VersionStamp.Default))));
        }
      }

      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, solutionPaths[0], ImmutableArray<string>.Empty, adhocWorkspace));
    }
  }
}

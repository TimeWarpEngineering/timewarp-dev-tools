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
#:project $(TestsDirectory)timewarp-dev-tools-diagrams-test-providers/timewarp-dev-tools-diagrams-test-providers.csproj
#:property PublishAot=false

#region Purpose
// Diagrams' related links in the Repo Explorer (task 029): a type a diagram draws links to that
// diagram's element, a slice whose folder declares models lists those diagrams, a type or slice no
// diagram draws or declares shows no Diagrams group, and so does a host without the Diagrams plugin.
// A catalog load that fails for the repository on screen shows the Diagrams failure note beside the
// intact pane, never a silently missing group.
// A live reload of a model and a Reload of the Repo Explorer update the links without a refresh.
// The rules on their own: DiagramRelatedLinks against the same catalog and map.
#endregion

#region Design
// The page harness is repo-explorer-related-links.render.cs's (RepoExplorerPage under a cascaded
// DevToolsPluginContext, RoutedPage for the router); the host is diagrams-deep-links.render.cs's
// (both plugins, the fake diagram providers, FileRepositoryLoader opening the projects in an
// AdhocWorkspace). The repository is a copy of tests/fixtures/diagrams/sample-repository in a
// temporary folder, so the live-reload test can edit a model, with a 50 ms debounce. The class model
// door-parts draws Finish, Door, Lock and SmartLock; Door, Lock and SmartLock are declared in its
// folder (source/door-model, one type each), Finish twice in door-contracts (no type). door-model's
// types are all outside its slice root (Door.Features), so its one slice is Outside slices, whose
// folder source/door-model holds both models; door-contracts' slice holds none.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramsRelatedLinks_
{
  using System.Collections.Immutable;
  using AngleSharp.Dom;
  using Bunit;
  using Microsoft.AspNetCore.Components;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.DependencyInjection.Extensions;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools;
  using TimeWarp.DevTools.Diagrams;
  using TimeWarp.DevTools.Diagrams.Catalog;
  using TimeWarp.DevTools.Diagrams.Reading;
  using TimeWarp.DevTools.Diagrams.TestProviders;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Components.Pages;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.RepoExplorer.Map;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("Diagrams")]
  [Timeout(120_000)]
  public class RelatedLinks_Given_
  {
    private const string LockType = "types/door-parts-lock";
    private const string DoorModelSlice = "projects/door-model/slices/outside-slices";
    private const string ClassModel = "class-model/source-door-model-door-class-model-door-parts";
    private const string Machine = "state-machine/source-door-model-door-machine-door";
    private static string RepositoryRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<RelatedLinks_Given_>();

    public static async Task SetupOnce()
    {
      RepositoryRoot = Path.Combine(Path.GetTempPath(), "diagrams-related-links-" + Guid.NewGuid().ToString("N"));
      string fixture = RelatedLinksHost.Fixture("sample-repository");
      foreach (string file in Directory.GetFiles(fixture, "*", SearchOption.AllDirectories).Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
      {
        string target = Path.Combine(RepositoryRoot, Path.GetRelativePath(fixture, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target);
      }

      await Task.CompletedTask;
    }

    public static async Task CleanUpOnce()
    {
      try
      {
        Directory.Delete(RepositoryRoot, recursive: true);
      }
      catch (IOException)
      {
      }

      await Task.CompletedTask;
    }

    public static async Task TypeDrawnByADiagram_Should_LinkToItsElement()
    {
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, withDiagrams: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, LockType);
      routedPage.WaitForPane("type");

      routedPage.WaitForAssertion(() => routedPage.Links("Diagrams").ShouldBe(["door-parts|Class Models|/diagrams/" + ClassModel + "/elements/lock"]));
      routedPage.FindAll("[data-qa=repo-explorer-related-failure]").ShouldBeEmpty();
    }

    public static async Task ChangingDiagramRoot_Should_ExplainAndRestoreLinksInAnOpenPane()
    {
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, withDiagrams: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, LockType);
      await routedPage.WaitForAssertionAsync(() => routedPage.Groups().ShouldBe(["Diagrams"]));
      DiagramWorkspace diagramWorkspace = bunitContext.Services.GetRequiredService<DiagramWorkspace>();

      string otherRoot = RelatedLinksHost.Fixture("sample-repository");
      (await diagramWorkspace.OpenAsync(otherRoot)).DiagramCatalog.ShouldNotBeNull();
      await routedPage.WaitForAssertionAsync(() => routedPage.Groups().ShouldBeEmpty());
      routedPage.Find("[data-qa=repo-explorer-repository-mismatch]").TextContent.ShouldContain(otherRoot);

      (await diagramWorkspace.OpenAsync(RepositoryRoot)).DiagramCatalog.ShouldNotBeNull();
      await routedPage.WaitForAssertionAsync(() => routedPage.Links("Diagrams").ShouldBe(["door-parts|Class Models|/diagrams/" + ClassModel + "/elements/lock"]));
      routedPage.FindAll("[data-qa=repo-explorer-repository-mismatch]").ShouldBeEmpty();
    }

    public static async Task SliceWhoseFolderDeclaresModels_Should_ListThem()
    {
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, withDiagrams: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, DoorModelSlice);
      routedPage.WaitForPane("slice");

      routedPage.WaitForAssertion
      (
        () => routedPage.Links("Diagrams").ShouldBe
        ([
          "door|State Machines|/diagrams/" + Machine,
          "door-parts|Class Models|/diagrams/" + ClassModel,
        ])
      );
    }

    public static async Task TypeAndSliceWithNoDiagrams_Should_ShowNoGroup()
    {
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, withDiagrams: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, LockType);
      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBe(["Diagrams"]));

      await routedPage.NavigateAsync("types/door-contracts-wood-finish");

      routedPage.WaitForPane("type");
      routedPage.Find("[data-qa=repo-explorer-pane-title]").TextContent.ShouldBe("Door.Contracts.Wood.Finish");
      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBeEmpty());

      string contractsSlice = (routedPage.Find("[data-qa=repo-explorer-type-slice]").GetAttribute("href") ?? "")["/repo-explorer/".Length..];
      await routedPage.NavigateAsync(DoorModelSlice);
      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBe(["Diagrams"]));

      await routedPage.NavigateAsync(contractsSlice);

      routedPage.WaitForPane("slice");
      routedPage.Find("[data-qa=repo-explorer-slice-project]").TextContent.ShouldBe("door-contracts");
      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBeEmpty());
    }

    public static async Task CatalogLoadThatFails_Should_ShowTheFailureNoteAndTheRestOfThePane()
    {
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, withDiagrams: true, failingCatalogLoader: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, LockType);
      routedPage.WaitForPane("type");

      routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBe(["Diagrams"]));
      routedPage.Failures("Diagrams").ShouldHaveSingleItem().ShouldBe($"Diagrams could not list its links: Loading the repository at {RepositoryRoot} failed: {FailingRepositoryLoader.FailureMessage}");
      routedPage.Links("Diagrams").ShouldBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-pane-title]").TextContent.ShouldBe("Door.Parts.Lock");
      routedPage.FindAll("[data-qa=repo-explorer-type-declaration]").ShouldNotBeEmpty();

      await routedPage.NavigateAsync(DoorModelSlice);

      routedPage.WaitForPane("slice");
      routedPage.WaitForAssertion(() => routedPage.Failures("Diagrams").ShouldHaveSingleItem());
      routedPage.Find("[data-qa=repo-explorer-slice-project]").TextContent.ShouldBe("door-model");
    }

    public static async Task HostWithoutTheDiagramsPlugin_Should_ShowNoGroup()
    {
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, withDiagrams: false);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, LockType);
      routedPage.WaitForPane("type");
      routedPage.Groups().ShouldBeEmpty();

      await routedPage.NavigateAsync(DoorModelSlice);

      routedPage.WaitForPane("slice");
      routedPage.Groups().ShouldBeEmpty();
    }

    public static async Task LiveReloadOfAModelAndReload_Should_UpdateTheLinksWithoutARefresh()
    {
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, withDiagrams: true);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, LockType);
      routedPage.WaitForAssertion(() => routedPage.Links("Diagrams").ShouldHaveSingleItem());

      string classModelFile = Path.Combine(RepositoryRoot, "source", "door-model", "door-class-model.cs");
      string text = await File.ReadAllTextAsync(classModelFile);
      try
      {
        await File.WriteAllTextAsync(classModelFile, text.Replace("\"Lock\"", "\"Latch\"", StringComparison.Ordinal));

        routedPage.WaitForAssertion(() => routedPage.Groups().ShouldBeEmpty());
      }
      finally
      {
        await File.WriteAllTextAsync(classModelFile, text);
      }

      routedPage.WaitForAssertion(() => routedPage.Links("Diagrams").ShouldBe(["door-parts|Class Models|/diagrams/" + ClassModel + "/elements/lock"]));

      await routedPage.ClickAsync("[data-qa=repo-explorer-reload]");

      routedPage.WaitForPane("type");
      routedPage.WaitForAssertion(() => routedPage.Links("Diagrams").ShouldBe(["door-parts|Class Models|/diagrams/" + ClassModel + "/elements/lock"]));
    }

    public static async Task Rules_Should_LinkOnlyTheTypeTheElementResolvesTo()
    {
      await using BunitContext bunitContext = RelatedLinksHost.NewContext(RepositoryRoot, withDiagrams: true);
      DiagramWorkspace diagramWorkspace = bunitContext.Services.GetRequiredService<DiagramWorkspace>();
      RepositoryExplorer repositoryExplorer = bunitContext.Services.GetRequiredService<RepositoryExplorer>();
      DiagramCatalog diagramCatalog = (await diagramWorkspace.LatestAsync(diagramWorkspace.GetAsync())).DiagramCatalog.ShouldNotBeNull();
      RepositoryMap repositoryMap = (await repositoryExplorer.LatestAsync(repositoryExplorer.GetAsync())).RepositoryMap.ShouldNotBeNull();

      DiagramRelatedLinks.ForType(repositoryMap, diagramCatalog, "Door.Parts.Lock", "source/door-model/door-parts.cs").Select(relatedLink => relatedLink.Href)
        .ShouldBe(["/diagrams/" + ClassModel + "/elements/lock"]);
      DiagramRelatedLinks.ForType(repositoryMap, diagramCatalog, "Door.Parts.Lock", "source/elsewhere/lock.cs").ShouldBeEmpty();
      DiagramRelatedLinks.ForType(repositoryMap, diagramCatalog, "Door.Contracts.Wood.Finish", "source/door-contracts/door-finishes.cs").ShouldBeEmpty();
      DiagramRelatedLinks.ForType(repositoryMap, diagramCatalog, "Door.DoorLog", "source/door-model/door-machine.cs").ShouldBeEmpty();
      DiagramRelatedLinks.ForFolders(diagramCatalog, ["source/door-model"]).Select(relatedLink => relatedLink.Label).ShouldBe(["door", "door-parts"]);
      DiagramRelatedLinks.ForFolders(diagramCatalog, ["source"]).ShouldBeEmpty();
      DiagramRelatedLinks.ForFolders(diagramCatalog, ["source/door-contracts"]).ShouldBeEmpty();
    }
  }

  file sealed class RoutedPage
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);
    private readonly RepoExplorerPlugin RepoExplorerPlugin = new();
    private readonly IRenderedComponent<CascadingValue<DevToolsPluginContext>> RenderedComponent;
    private readonly NavigationManager NavigationManager;

    private RoutedPage(BunitContext bunitContext, string subPath)
    {
      NavigationManager = bunitContext.Services.GetRequiredService<NavigationManager>();
      NavigationManager.NavigateTo(Link(subPath));
      RenderedComponent = bunitContext.Render<CascadingValue<DevToolsPluginContext>>
      (
        componentParameterCollectionBuilder => componentParameterCollectionBuilder
          .Add(cascadingValue => cascadingValue.Value, new DevToolsPluginContext(RepoExplorerPlugin, subPath))
          .AddChildContent<RepoExplorerPage>()
      );
      RenderedComponent.WaitForAssertion(() => RenderedComponent.Find("[data-qa=repo-explorer-tree]").ShouldNotBeNull(), Wait);
    }

    public static RoutedPage Render(BunitContext bunitContext, string subPath) => new(bunitContext, subPath);

    public IElement Find(string selector) => RenderedComponent.Find(selector);

    public IReadOnlyList<IElement> FindAll(string selector) => RenderedComponent.FindAll(selector);

    public Task WaitForAssertionAsync(Action assertion) => RenderedComponent.WaitForAssertionAsync(assertion, Wait);

    public void WaitForAssertion(Action assertion) => RenderedComponent.WaitForAssertion(assertion, Wait);

    public void WaitForPane(string pane) =>
      WaitForAssertion(() => Find("[data-qa=repo-explorer-pane]").GetAttribute("data-pane").ShouldBe(pane, Find("[data-qa=repo-explorer-detail]").TextContent));

    public string[] Failures(string group) =>
      [.. FindAll($"[data-qa=repo-explorer-related][data-group=\"{group}\"] [data-qa=repo-explorer-related-failure]").Select(element => element.TextContent.Trim())];

    public string[] Groups() => [.. FindAll("[data-qa=repo-explorer-related]").Select(element => element.GetAttribute("data-group") ?? "")];

    public string[] Links(string group) =>
    [
      .. FindAll($"[data-qa=repo-explorer-related][data-group=\"{group}\"] [data-qa=repo-explorer-related-link]")
        .Select
        (
          element => element.QuerySelector("[data-qa=repo-explorer-related-link-anchor]")!.TextContent + "|"
            + element.GetAttribute("data-kind") + "|"
            + element.QuerySelector("[data-qa=repo-explorer-related-link-anchor]")!.GetAttribute("href")
        ),
    ];

    public Task ClickAsync(string selector) => RenderedComponent.InvokeAsync(() => Find(selector).ClickAsync(new()));

    public Task FollowAsync() =>
      RenderedComponent.InvokeAsync
      (
        () =>
        {
          string relative = NavigationManager.ToBaseRelativePath(NavigationManager.Uri);
          string path = relative.Split('#', '?')[0];
          string subPath = path.Length > RepoExplorerPlugin.Id.Length ? path[(RepoExplorerPlugin.Id.Length + 1)..] : "";
          RenderedComponent.Render
          (
            componentParameterCollectionBuilder => componentParameterCollectionBuilder
              .Add(cascadingValue => cascadingValue.Value, new DevToolsPluginContext(RepoExplorerPlugin, subPath))
              .AddChildContent<RepoExplorerPage>()
          );
        }
      );

    public async Task NavigateAsync(string subPath)
    {
      NavigationManager.NavigateTo(Link(subPath));
      await FollowAsync();
    }

    private string Link(string subPath) => new DevToolsPluginContext(RepoExplorerPlugin, subPath).Link(subPath);
  }

  file static class RelatedLinksHost
  {
    public static BunitContext NewContext(string repositoryRoot, bool withDiagrams, bool failingCatalogLoader = false)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader, FileRepositoryLoader>();
      hostApplicationBuilder.Services.Configure<DiagramsOptions>(diagramsOptions => diagramsOptions.DebounceMilliseconds = 50);
      hostApplicationBuilder.AddTimeWarpDevTools
      (
        devToolsBuilder =>
        {
          devToolsBuilder.AddRepoExplorer(repositoryRoot);
          if (withDiagrams)
          {
            devToolsBuilder.AddDiagrams(repositoryRoot);
          }
        }
      );
      if (withDiagrams)
      {
        hostApplicationBuilder.Services.AddFakeDiagramProviders();
      }

      if (failingCatalogLoader)
      {
        hostApplicationBuilder.Services.Replace
        (
          ServiceDescriptor.Singleton
          (
            serviceProvider => new DiagramCatalogBuilder
            (
              new FailingRepositoryLoader(),
              serviceProvider.GetServices<IDiagramModelReader>(),
              serviceProvider.GetServices<ISolutionDiagramReader>()
            )
          )
        );
      }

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

  file sealed class FailingRepositoryLoader : IRepositoryLoader
  {
    public const string FailureMessage = "the catalog loader is down";

    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken) =>
      throw new InvalidOperationException(FailureMessage);
  }

  file sealed class FileRepositoryLoader : IRepositoryLoader
  {
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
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

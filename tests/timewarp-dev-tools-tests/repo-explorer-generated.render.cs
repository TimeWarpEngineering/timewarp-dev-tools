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
// Source-generated code in the Repo Explorer (task 030): the map builder reads each project's
// source-generated documents and records every declaration of a type; the type pane lists them,
// marks the generated ones with their header line and opens their source read-only; the tree
// counts and hides generated-only types; existing links keep their nodes.
#endregion

#region Design
// The fixture is an in-memory solution (AdhocWorkspace) whose first project carries a real
// incremental source generator through an AnalyzerReference, so Roslyn runs it in the compilation
// exactly as it runs a package's generator. The repository, ordered by relative path:
//   source/app-a  widget.cs: partial Widget (line 3), handwritten.
//                 Generator: App.Features.Widgets.Widget.g.cs, the other part of Widget (line 7,
//                 under an auto-generated marker and the header "Generated from fixture model
//                 'widgets'."); Extras.g.cs, the generated-only WidgetCache (line 3, no header);
//                 Clock.g.cs, a generated-only App.Shared.Clock.
//                 Also an analyzer reference that does not resolve.
//   source/app-b  clock.cs: a handwritten App.Shared.Clock, the same full name as app-a's
//                 generated one. It met no generated rival before task 030, so it keeps the bare
//                 anchor and the types/app-shared-clock link; app-a's generated Clock gets
//                 types/app-shared-clock-generated (review M1), and every type's link opens it.
// The page tests use repo-explorer-matrix.render.cs's harness: RepoExplorerPage under a cascaded
// DevToolsPluginContext, with RoutedPage standing in for the shell's router.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerGenerated_
{
  using System.Collections.Immutable;
  using AngleSharp.Dom;
  using Bunit;
  using Microsoft.AspNetCore.Components;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Diagnostics;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Components.Pages;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.RepoExplorer.Map;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("RepoExplorer")]
  [Timeout(120_000)]
  public class Generated_Given_
  {
    private const string WidgetLink = "types/app-features-widgets-widget";
    private const string WidgetCacheLink = "types/app-features-widgets-widgetcache";
    private const string GeneratedClockLink = "types/app-shared-clock-generated";
    private static string RepositoryRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Generated_Given_>();

    public static async Task SetupOnce()
    {
      RepositoryRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-generated-" + Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(RepositoryRoot);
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

    public static async Task MapBuilder_Should_MapAGeneratedOnlyTypeWithItsGeneratedDeclaration()
    {
      RepositoryMap repositoryMap = await BuildMapAsync();

      TypeMap widgetCacheTypeMap = TypeOf(repositoryMap, "app-a", "App.Features.Widgets.WidgetCache");
      widgetCacheTypeMap.GeneratedOnly.ShouldBeTrue();
      widgetCacheTypeMap.Declarations.Select(Describe).ShouldBe(["generated Extras.g.cs:3 header=(none)"]);
      widgetCacheTypeMap.Location.ShouldBe("Extras.g.cs:3");
      string sourceKey = widgetCacheTypeMap.Declarations[0].SourceKey.ShouldNotBeNull();
      repositoryMap.GeneratedSources[sourceKey].ShouldContain("public sealed class WidgetCache;");
    }

    public static async Task MapBuilder_Should_ListEveryDeclarationOfAPartialTypeHandwrittenFirst()
    {
      RepositoryMap repositoryMap = await BuildMapAsync();

      TypeMap widgetTypeMap = TypeOf(repositoryMap, "app-a", "App.Features.Widgets.Widget");
      widgetTypeMap.GeneratedOnly.ShouldBeFalse();
      widgetTypeMap.Declarations.Select(Describe).ShouldBe
      ([
        "handwritten source/app-a/widget.cs:3 header=(none)",
        "generated App.Features.Widgets.Widget.g.cs:7 header=Generated from fixture model 'widgets'.",
      ]);
      widgetTypeMap.Location.ShouldBe("source/app-a/widget.cs:3");
      widgetTypeMap.Declarations[0].SourceKey.ShouldBeNull();
      repositoryMap.GeneratedSources[widgetTypeMap.Declarations[1].SourceKey!].ShouldContain("public int Id { get; set; }");
    }

    public static async Task MapBuilder_Should_CountGeneratedOnlyTypesPerSliceProjectAndRepository()
    {
      RepositoryMap repositoryMap = await BuildMapAsync();

      repositoryMap.TypeCount.ShouldBe(4);
      repositoryMap.GeneratedOnlyTypeCount.ShouldBe(2);
      ProjectMap appAProjectMap = repositoryMap.Projects.Single(projectMap => projectMap.Name == "app-a");
      appAProjectMap.GeneratedOnlyTypeCount.ShouldBe(2);
      appAProjectMap.Slices.Single(sliceMap => sliceMap.Id == "Widgets").GeneratedOnlyTypeCount.ShouldBe(1);
      repositoryMap.Projects.Single(projectMap => projectMap.Name == "app-b").GeneratedOnlyTypeCount.ShouldBe(0);
    }

    public static async Task MapBuilder_Should_KeepTheHandwrittenTypesLinkAndGiveAGeneratedOnlyNamesakeItsOwn()
    {
      RepositoryMap repositoryMap = await BuildMapAsync();

      TypeMap handwrittenClockTypeMap = TypeOf(repositoryMap, "app-b", "App.Shared.Clock");
      TypeMap generatedClockTypeMap = TypeOf(repositoryMap, "app-a", "App.Shared.Clock");
      (handwrittenClockTypeMap.Anchor, generatedClockTypeMap.Anchor).ShouldBe(("type-app-shared-clock", "type-app-shared-clock-2"));
      NodeRoute.TypeSubPath(handwrittenClockTypeMap).ShouldBe("types/app-shared-clock");
      NodeRoute.TypeSubPath(generatedClockTypeMap).ShouldBe(GeneratedClockLink);
      generatedClockTypeMap.Declarations.Select(Describe).ShouldBe(["generated Clock.g.cs:3 header=(none)"]);
      foreach (ProjectMap projectMap in repositoryMap.Projects)
      {
        foreach (TypeMap typeMap in projectMap.Slices.SelectMany(sliceMap => sliceMap.Types))
        {
          NodePath nodePath = NodeRoute.Match(repositoryMap, NodeRoute.TypeSubPath(typeMap)).ShouldBeOfType<NodeRouteMatch.Node>().NodePath;
          (nodePath.ProjectMap, nodePath.TypeMap).ShouldBe((projectMap, typeMap));
        }
      }
    }

    public static async Task MapBuilder_Should_ReportAnAnalyzerReferenceThatDidNotResolve()
    {
      RepositoryMap repositoryMap = await BuildMapAsync();

      string diagnostic = repositoryMap.Diagnostics.ShouldHaveSingleItem();
      diagnostic.ShouldContain("/missing/fixture-analyzer.dll");
      diagnostic.ShouldContain(Path.Combine(RepositoryRoot, "source/app-a/app-a.csproj"));
      diagnostic.ShouldContain("source generators did not run");
    }

    public static async Task GeneratedHeader_Should_ReadTheFirstCommentLineUnderTheMarker()
    {
      RepositoryMapBuilder.GeneratedHeader("// <auto-generated/>\n// Generated from class model 'agent-human-links'.\n#nullable enable\n")
        .ShouldBe("Generated from class model 'agent-human-links'.");
      RepositoryMapBuilder.GeneratedHeader("\r\n// <auto-generated>\r\n//     This code was generated by a tool.\r\n// </auto-generated>\r\n")
        .ShouldBe("This code was generated by a tool.");
      RepositoryMapBuilder.GeneratedHeader("// <auto-generated/>\nnamespace App;\n// Generated later.\n").ShouldBeNull();
      RepositoryMapBuilder.GeneratedHeader("// Generated from nowhere.\n// <auto-generated/>\n").ShouldBeNull();
      RepositoryMapBuilder.GeneratedHeader("namespace App;\n").ShouldBeNull();
      await Task.CompletedTask;
    }

    public static async Task SourceExcerpt_Should_ShowTheLinesAroundTheDeclarationOfALongFile()
    {
      string text = string.Join('\n', Enumerable.Range(1, 1000).Select(line => "line " + line.ToString(System.Globalization.CultureInfo.InvariantCulture)));

      SourceExcerpt middleSourceExcerpt = SourceExcerpt.Of(text, 500);
      (middleSourceExcerpt.FirstLine, middleSourceExcerpt.LastLine, middleSourceExcerpt.LineCount, middleSourceExcerpt.Whole).ShouldBe((300, 700, 1000, false));
      middleSourceExcerpt.Text.Split('\n')[0].ShouldBe("line 300");
      middleSourceExcerpt.Text.Split('\n')[^1].ShouldBe("line 700");

      SourceExcerpt firstSourceExcerpt = SourceExcerpt.Of(text, 1);
      (firstSourceExcerpt.FirstLine, firstSourceExcerpt.LastLine).ShouldBe((1, 201));

      SourceExcerpt shortSourceExcerpt = SourceExcerpt.Of("a\nb\nc", 2);
      shortSourceExcerpt.Whole.ShouldBeTrue();
      shortSourceExcerpt.Text.ShouldBe("a\nb\nc");
      await Task.CompletedTask;
    }

    public static async Task TypePane_Should_ListDeclarationsMarkTheGeneratedOneAndShowItsHeader()
    {
      await using BunitContext bunitContext = GeneratedHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, WidgetLink);
      routedPage.WaitForPane("type");

      routedPage.FindAll("[data-qa=repo-explorer-type-declaration]")
        .Select(element => $"{element.GetAttribute("data-generated")} {element.GetAttribute("data-location")}")
        .ShouldBe(["false source/app-a/widget.cs:3", "true App.Features.Widgets.Widget.g.cs:7"]);
      routedPage.Find("[data-qa=repo-explorer-type-declaration-count]").TextContent.Trim().ShouldBe("2 (1 generated)");
      routedPage.Find("[data-qa=repo-explorer-type-location]").TextContent.ShouldBe("source/app-a/widget.cs:3");

      IElement generatedDeclarationElement = routedPage.Find("[data-qa=repo-explorer-type-declaration][data-generated=true]");
      generatedDeclarationElement.QuerySelector("[data-qa=repo-explorer-declaration-generated]").ShouldNotBeNull().TextContent.ShouldBe("generated");
      generatedDeclarationElement.QuerySelector("[data-qa=repo-explorer-declaration-header]").ShouldNotBeNull().TextContent.ShouldBe("Generated from fixture model 'widgets'.");

      IElement handwrittenDeclarationElement = routedPage.Find("[data-qa=repo-explorer-type-declaration][data-generated=false]");
      handwrittenDeclarationElement.QuerySelector("[data-qa=repo-explorer-declaration-generated]").ShouldBeNull();
      handwrittenDeclarationElement.QuerySelector("[data-qa=repo-explorer-declaration-source-toggle]").ShouldBeNull();
      routedPage.FindAll("[data-qa=repo-explorer-generated-source]").ShouldBeEmpty();
    }

    public static async Task TypePane_Should_OpenAGeneratedDeclarationsSourceReadOnlyAndCloseIt()
    {
      await using BunitContext bunitContext = GeneratedHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, WidgetLink);
      routedPage.WaitForPane("type");
      string url = routedPage.Url;

      IElement sourceToggleElement = routedPage.Find("[data-qa=repo-explorer-declaration-source-toggle]");
      sourceToggleElement.TextContent.ShouldBe("View source");
      sourceToggleElement.GetAttribute("aria-expanded").ShouldBe("false");
      await routedPage.ClickAsync("[data-qa=repo-explorer-declaration-source-toggle]");

      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=repo-explorer-generated-source]").ShouldHaveSingleItem());
      IElement sourceElement = routedPage.Find("[data-qa=repo-explorer-generated-source]");
      sourceElement.GetAttribute("data-location").ShouldBe("App.Features.Widgets.Widget.g.cs:7");
      sourceElement.GetAttribute("data-first-line").ShouldBe("1");
      routedPage.Find("[data-qa=repo-explorer-generated-source-text]").TagName.ShouldBe("PRE");
      routedPage.Find("[data-qa=repo-explorer-generated-source-text]").TextContent.ShouldContain("public int Id { get; set; }");
      routedPage.Find("[data-qa=repo-explorer-generated-source-caption]").TextContent.ShouldContain("read-only, from the compilation");
      routedPage.FindAll("[data-qa=repo-explorer-generated-source] textarea, [data-qa=repo-explorer-generated-source] input").ShouldBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-declaration-source-toggle]").TextContent.ShouldBe("Hide source");
      routedPage.Find("[data-qa=repo-explorer-declaration-source-toggle]").GetAttribute("aria-expanded").ShouldBe("true");
      routedPage.Url.ShouldBe(url);

      await routedPage.ClickAsync("[data-qa=repo-explorer-declaration-source-toggle]");

      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=repo-explorer-generated-source]").ShouldBeEmpty());
    }

    public static async Task Tree_Should_HideGeneratedOnlyTypesByDefaultAndSayHowMany()
    {
      await using BunitContext bunitContext = GeneratedHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, WidgetLink);
      routedPage.WaitForPane("type");

      routedPage.Find("[data-qa=repo-explorer-hide-generated]").HasAttribute("checked").ShouldBeTrue();
      routedPage.Find("[data-qa=repo-explorer-hidden-generated]").GetAttribute("data-count").ShouldBe("2");
      routedPage.Types().ShouldBe(["App.Features.Widgets.Widget=false"]);
      routedPage.Find("[data-qa=repo-explorer-project][data-project=app-a] [data-qa=repo-explorer-project-types]").GetAttribute("data-count").ShouldBe("1");

      await routedPage.ChangeAsync("[data-qa=repo-explorer-hide-generated]");

      routedPage.WaitForAssertion(() => routedPage.Types().ShouldBe(["App.Features.Widgets.Widget=false", "App.Features.Widgets.WidgetCache=true"]));
      routedPage.Find("[data-qa=repo-explorer-type][data-generated=true] [data-qa=repo-explorer-type-generated]").TextContent.ShouldBe("generated");
      routedPage.Find("[data-qa=repo-explorer-generated-count]").GetAttribute("data-count").ShouldBe("2");
      routedPage.FindAll("[data-qa=repo-explorer-hidden-generated]").ShouldBeEmpty();
      routedPage.Find("[data-qa=repo-explorer-project][data-project=app-a] [data-qa=repo-explorer-project-types]").GetAttribute("data-count").ShouldBe("3");
    }

    public static async Task LinkToAGeneratedOnlyType_Should_ShowHideGeneratedOffAndItsPane()
    {
      await using BunitContext bunitContext = GeneratedHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, WidgetCacheLink);
      routedPage.WaitForPane("type");

      routedPage.Find("[data-qa=repo-explorer-pane-title]").TextContent.ShouldBe("App.Features.Widgets.WidgetCache");
      routedPage.Find("[data-qa=repo-explorer-hide-generated]").HasAttribute("checked").ShouldBeFalse();
      routedPage.SelectedNodeKeys().ShouldBe(["type:type-app-features-widgets-widgetcache"]);
      routedPage.FindAll("[data-qa=repo-explorer-type-declaration]")
        .Select(element => $"{element.GetAttribute("data-generated")} {element.GetAttribute("data-location")}")
        .ShouldBe(["true Extras.g.cs:3"]);
      routedPage.FindAll("[data-qa=repo-explorer-declaration-header]").ShouldBeEmpty();
      routedPage.FindAll("[data-qa=repo-explorer-declaration-source-toggle]").ShouldHaveSingleItem();
    }

    public static async Task LinkToAGeneratedOnlyNamesake_Should_OpenItsPaneAndItsGeneratedSource()
    {
      await using BunitContext bunitContext = GeneratedHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, GeneratedClockLink);
      routedPage.WaitForPane("type");

      routedPage.Find("[data-qa=repo-explorer-pane-title]").TextContent.ShouldBe("App.Shared.Clock");
      routedPage.SelectedNodeKeys().ShouldBe(["type:type-app-shared-clock-2"]);

      await routedPage.ClickAsync("[data-qa=repo-explorer-declaration-source-toggle]");

      routedPage.WaitForAssertion(() => routedPage.FindAll("[data-qa=repo-explorer-generated-source]").ShouldHaveSingleItem());
      routedPage.Find("[data-qa=repo-explorer-generated-source]").GetAttribute("data-location").ShouldBe("Clock.g.cs:3");
      routedPage.Find("[data-qa=repo-explorer-generated-source-text]").TextContent.ShouldContain("public sealed class Clock;");

      await routedPage.NavigateAsync("types/app-shared-clock");

      routedPage.WaitForAssertion(() => routedPage.SelectedNodeKeys().ShouldBe(["type:type-app-shared-clock"]));
      routedPage.FindAll("[data-qa=repo-explorer-type-declaration]")
        .Select(element => $"{element.GetAttribute("data-generated")} {element.GetAttribute("data-location")}")
        .ShouldBe(["false source/app-b/clock.cs:3"]);
    }

    public static async Task Overview_Should_CountTheGeneratedOnlyTypes()
    {
      await using BunitContext bunitContext = GeneratedHost.NewContext(RepositoryRoot);
      RoutedPage routedPage = RoutedPage.Render(bunitContext, "");
      routedPage.WaitForPane("overview");

      routedPage.Find("[data-qa=repo-explorer-overview-types]").TextContent.ShouldBe("4");
      routedPage.Find("[data-qa=repo-explorer-overview-generated]").GetAttribute("data-count").ShouldBe("2");

      await routedPage.NavigateAsync("projects/app-a");

      routedPage.WaitForPane("project");
      routedPage.Find("[data-qa=repo-explorer-project-generated-count]").TextContent.ShouldBe("2");
      routedPage.FindAll("[data-qa=repo-explorer-pane-type-generated]").Count.ShouldBe(2);
    }

    private static async Task<RepositoryMap> BuildMapAsync()
    {
      using RepositoryLoad repositoryLoad = await new GeneratedRepositoryLoader().LoadAsync(RepositoryRoot, CancellationToken.None);
      return await RepositoryMapBuilder.BuildAsync(RepositoryRoot, repositoryLoad, null, CancellationToken.None);
    }

    private static TypeMap TypeOf(RepositoryMap repositoryMap, string projectName, string fullName) =>
      repositoryMap.Projects.Single(projectMap => projectMap.Name == projectName).Slices.SelectMany(sliceMap => sliceMap.Types).Single(typeMap => typeMap.FullName == fullName);

    private static string Describe(TypeDeclaration typeDeclaration) =>
      $"{(typeDeclaration.Generated ? "generated" : "handwritten")} {typeDeclaration.Location} header={typeDeclaration.Header ?? "(none)"}";
  }

  internal sealed class FixtureGenerator : IIncrementalGenerator
  {
    public void Initialize(IncrementalGeneratorInitializationContext context) =>
      context.RegisterPostInitializationOutput
      (
        incrementalGeneratorPostInitializationContext =>
        {
          incrementalGeneratorPostInitializationContext.AddSource
          (
            "App.Features.Widgets.Widget.g.cs",
            "// <auto-generated/>\n// Generated from fixture model 'widgets'.\n#nullable enable\n\nnamespace App.Features.Widgets;\n\npublic partial class Widget\n{\n  public int Id { get; set; }\n}\n"
          );
          incrementalGeneratorPostInitializationContext.AddSource("Extras.g.cs", "namespace App.Features.Widgets;\n\npublic sealed class WidgetCache;\n");
          incrementalGeneratorPostInitializationContext.AddSource("Clock.g.cs", "namespace App.Shared;\n\npublic sealed class Clock;\n");
        }
      );
  }

  file sealed class FixtureGeneratorReference : AnalyzerReference
  {
    private readonly ImmutableArray<ISourceGenerator> SourceGenerators = [new FixtureGenerator().AsSourceGenerator()];

    public override string FullPath => "/fixture/fixture-generator.dll";

    public override string Display => "fixture-generator";

    public override object Id => FullPath;

    public override ImmutableArray<DiagnosticAnalyzer> GetAnalyzersForAllLanguages() => [];

    public override ImmutableArray<DiagnosticAnalyzer> GetAnalyzers(string language) => [];

    public override ImmutableArray<ISourceGenerator> GetGeneratorsForAllLanguages() => SourceGenerators;

    public override ImmutableArray<ISourceGenerator> GetGenerators(string language) => SourceGenerators;
  }

  file sealed class GeneratedRepositoryLoader : IRepositoryLoader
  {
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      AdhocWorkspace adhocWorkspace = new();
      AddProject
      (
        adhocWorkspace, repositoryRoot, "source/app-a", "app-a",
        [new FixtureGeneratorReference(), new UnresolvedAnalyzerReference("/missing/fixture-analyzer.dll")],
        ("widget.cs", "namespace App.Features.Widgets;\n\npublic partial class Widget;\n")
      );
      AddProject(adhocWorkspace, repositoryRoot, "source/app-b", "app-b", [], ("clock.cs", "namespace App.Shared;\n\npublic sealed class Clock;\n"));
      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "generated-repository.slnx"), ImmutableArray<string>.Empty, adhocWorkspace));
    }

    private static void AddProject
    (
      AdhocWorkspace adhocWorkspace,
      string repositoryRoot,
      string folder,
      string name,
      AnalyzerReference[] analyzerReferences,
      params (string FileName, string Text)[] documents
    )
    {
      string projectFolder = Path.Combine(repositoryRoot, folder);
      ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, name, name, LanguageNames.CSharp, filePath: Path.Combine(projectFolder, name + ".csproj"))
        .WithDefaultNamespace("App")
        .WithMetadataReferences([MetadataReference.CreateFromFile(typeof(object).Assembly.Location)])
        .WithAnalyzerReferences(analyzerReferences);
      Project project = adhocWorkspace.AddProject(projectInfo);
      foreach ((string fileName, string text) in documents)
      {
        adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), fileName, filePath: Path.Combine(projectFolder, fileName), loader: TextLoader.From(TextAndVersion.Create(SourceText.From(text), VersionStamp.Default))));
      }
    }
  }

  file sealed class RoutedPage
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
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

    public string Url => "/" + NavigationManager.ToBaseRelativePath(NavigationManager.Uri);

    public static RoutedPage Render(BunitContext bunitContext, string subPath) => new(bunitContext, subPath);

    public IElement Find(string selector) => RenderedComponent.Find(selector);

    public IReadOnlyList<IElement> FindAll(string selector) => RenderedComponent.FindAll(selector);

    public void WaitForAssertion(Action assertion) => RenderedComponent.WaitForAssertion(assertion, Wait);

    public void WaitForPane(string pane) =>
      WaitForAssertion(() => Find("[data-qa=repo-explorer-pane]").GetAttribute("data-pane").ShouldBe(pane, Find("[data-qa=repo-explorer-detail]").TextContent));

    public string[] Types() => [.. FindAll("[data-qa=repo-explorer-type]").Select(element => $"{element.GetAttribute("data-type")}={element.GetAttribute("data-generated")}")];

    public string[] SelectedNodeKeys() => [.. FindAll("[data-qa=repo-explorer-node][aria-current=true]").Select(element => element.GetAttribute("data-node-key") ?? "")];

    public Task ClickAsync(string selector) => RenderedComponent.InvokeAsync(() => Find(selector).ClickAsync(new()));

    public Task ChangeAsync(string selector) => RenderedComponent.InvokeAsync(() => Find(selector).ChangeAsync(new ChangeEventArgs()));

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

  file static class GeneratedHost
  {
    public static BunitContext NewContext(string repositoryRoot)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader, GeneratedRepositoryLoader>();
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
}

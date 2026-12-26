#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:package bunit
#:package Microsoft.AspNetCore.TestHost
#:package TimeWarp.Mediator
#:package TimeWarp.Mediator.Generators
#:package TimeWarp.Amuru
#:project $(SourceDirectory)timewarp-dev-tools-shell/timewarp-dev-tools-shell.csproj
#:project $(SourceDirectory)timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:project $(TestsDirectory)timewarp-dev-tools-diagrams-test-providers/timewarp-dev-tools-diagrams-test-providers.csproj
#:property PublishAot=false

#region Purpose
// The Diagrams plugin registers as id diagrams, prerenders the fixture repository's diagrams through
// the real MSBuildWorkspace loader, and its page selects, shows source, and keeps the last good
// drawing dimmed when a live edit breaks a model. The plugin ships no reader, so the diagrams come
// from fake providers; with none registered the page shows its empty state, and the standalone host
// does not add the plugin.
#endregion

#region Design
// The readers are the fake providers in tests/timewarp-dev-tools-diagrams-test-providers (a domain's
// real providers live in its own repository), registered with AddFakeDiagramProviders.
// Prerender_Given_ starts a TestServer host in Development with only AddDiagrams, so the host's
// service validation covers every handler the generated mediator registers, the Repo Explorer's
// included (the plugin references that assembly; task 012's lesson). The State assembly is
// referenced too: the collection project references every plugin, and a standalone run of this
// file follows that graph. Those handlers take InspectorLog. This host does not add the State
// plugin (the plugin list stays diagrams, about), so it registers that log itself. SetupOnce
// restores the fixture (no package, so no network) because MSBuildWorkspace reads the restore output.
// Page_Given_ renders DiagramsPage with bUnit: the services AddTimeWarpDevTools registers, copied
// into bUnit without the server Razor component services, plus the generated mediator, an
// interactive renderer and loose JS interop (the viewport script does not run here; the browser
// test covers it). FolderRepositoryLoader is registered first, so the plugin's TryAdd keeps it: an
// AdhocWorkspace over the folder's files that needs no design-time build. Live-reload tests edit a
// temporary copy of the fixture and wait for the page to show the change.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace DiagramsPlugin_
{
  using System.Collections.Immutable;
  using System.Text.Json;
  using Bunit;
  using Microsoft.AspNetCore.Builder;
  using Microsoft.AspNetCore.Components;
  using Microsoft.AspNetCore.Hosting;
  using Microsoft.AspNetCore.TestHost;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.Configuration;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.Amuru;
  using TimeWarp.DevTools.Diagrams;
  using TimeWarp.DevTools.Diagrams.Catalog;
  using TimeWarp.DevTools.Diagrams.Components;
  using TimeWarp.DevTools.Diagrams.Components.Pages;
  using TimeWarp.DevTools.Diagrams.TestProviders;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.DevTools.State;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("Diagrams")]
  [Timeout(300_000)]
  public class Prerender_Given_
  {
    private static string SampleHtml = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Prerender_Given_>();

    public static async Task SetupOnce()
    {
      foreach (string fixture in new[] { "sample-repository", "plain-repository" })
      {
        CommandOutput commandOutput = await DotNet.Restore()
          .WithProject(Directory.GetFiles(DiagramsHost.Fixture(fixture), "*.slnx").Single())
          .WithNoValidation()
          .CaptureAsync();
        commandOutput.Success.ShouldBeTrue(commandOutput.Combined);
      }

      SampleHtml = await DiagramsHost.GetPageAsync(DiagramsHost.Fixture("sample-repository"));
    }

    public static async Task PluginEndpoint_Should_ListDiagramsThenAbout()
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await DiagramsHost.StartAsync(DiagramsHost.Fixture("sample-repository"));
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;

      string json = await httpClient.GetStringAsync(new Uri("/_devtools/plugins", UriKind.Relative));
      using JsonDocument jsonDocument = JsonDocument.Parse(json);
      JsonElement[] plugins = [.. jsonDocument.RootElement.GetProperty("plugins").EnumerateArray()];

      plugins.Select(plugin => plugin.GetProperty("id").GetString()).ShouldBe(["diagrams", "about"]);
      plugins[0].GetProperty("assembly").GetString().ShouldBe(typeof(DiagramsPlugin).Assembly.GetName().Name);
      plugins[0].GetProperty("name").GetString().ShouldBe("Diagrams");
    }

    public static async Task SamplePage_Should_ListTheDiagramsByKind()
    {
      SampleHtml.ShouldContain("aria-current=\"page\" data-plugin-id=\"diagrams\"");
      SampleHtml.ShouldContain("data-qa=\"diagrams-sidebar\"");
      SampleHtml.ShouldContain("data-kind=\"observed-package\"");
      SampleHtml.ShouldContain("data-kind=\"state-machine\"");
      SampleHtml.ShouldContain("data-kind=\"class-model\"");
      SampleHtml.ShouldContain("data-name=\"door\"");
      SampleHtml.ShouldContain("data-name=\"door-parts\"");
      SampleHtml.ShouldContain("data-name=\"Observed packages\"");
      SampleHtml.ShouldContain("sample-repository.slnx");
      SampleHtml.ShouldNotContain("data-qa=\"diagrams-empty\"");
      SampleHtml.ShouldNotContain("data-qa=\"plugin-error\"");
      await Task.CompletedTask;
    }

    public static async Task SamplePage_Should_DrawTheFirstModelInTheViewport()
    {
      SampleHtml.ShouldContain("data-qa=\"diagram-viewport\"");
      SampleHtml.ShouldContain("data-diagram-id=\"state-machine:source/door-model/door-machine.cs:door\"");
      SampleHtml.ShouldContain("data-qa=\"viewport-copy-mermaid\"");
      SampleHtml.ShouldContain("data-qa=\"viewport-download-png\"");
      SampleHtml.ShouldContain("<svg");
      SampleHtml.ShouldContain("data-id=\"Closed\"");
      await Task.CompletedTask;
    }

    public static async Task PlainRepository_Should_ShowTheEmptyStateAndThePackageDiagram()
    {
      string html = await DiagramsHost.GetPageAsync(DiagramsHost.Fixture("plain-repository"));

      html.ShouldContain("data-qa=\"diagrams-empty\"");
      html.ShouldContain("No models found.");
      html.ShouldContain("data-kind=\"observed-package\"");
      html.ShouldNotContain("data-kind=\"state-machine\"");
      html.ShouldContain("data-qa=\"diagram-viewport\"");
      html.ShouldContain("plain-library");
    }

    public static async Task MissingRepositoryPath_Should_RenderAMessageAndTheChooser()
    {
      string missing = Path.Combine(Path.GetTempPath(), "diagrams-missing-" + Guid.NewGuid().ToString("N"));

      string html = await DiagramsHost.GetPageAsync(missing);

      html.ShouldContain("data-qa=\"diagrams-message\"");
      html.ShouldContain("does not exist");
      html.ShouldContain("data-qa=\"diagrams-chooser\"");
      html.ShouldNotContain("data-qa=\"plugin-error\"");
    }

    public static async Task NoProviders_Should_ShowTheEmptyStateAndNoDiagrams()
    {
      string html = await DiagramsHost.GetPageAsync(DiagramsHost.Fixture("sample-repository"), withProviders: false);

      html.ShouldContain("data-qa=\"diagrams-empty\"");
      html.ShouldNotContain("data-qa=\"diagrams-kind\"");
      html.ShouldNotContain("data-qa=\"diagram-viewport\"");
      html.ShouldNotContain("data-qa=\"plugin-error\"");
    }

    public static async Task StandaloneHost_Should_NotRegisterTheDiagramsPlugin()
    {
      string program = await File.ReadAllTextAsync(DiagramsHost.RepoFile("source", "timewarp-dev-tools-host", "program.cs"));
      string project = await File.ReadAllTextAsync(DiagramsHost.RepoFile("source", "timewarp-dev-tools-host", "timewarp-dev-tools-host.csproj"));
      string solution = await File.ReadAllTextAsync(DiagramsHost.RepoFile("timewarp-dev-tools.slnx"));

      program.ShouldNotContain("AddDiagrams");
      project.ShouldNotContain("timewarp-dev-tools-diagrams.csproj");
      solution.ShouldContain("source/timewarp-dev-tools-diagrams/timewarp-dev-tools-diagrams.csproj");
    }

    public static async Task ConfigurationFallback_Should_UseTheRepoExplorerKey()
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
      webApplicationBuilder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { [RepoExplorerOptions.RepositoryRootKey] = "/from/repo-explorer" });
      webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddDiagrams());
      webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();
      await using WebApplication webApplication = webApplicationBuilder.Build();

      webApplication.Services.GetRequiredService<TimeWarp.DevTools.Diagrams.Catalog.DiagramWorkspace>().RepositoryRoot.ShouldBe("/from/repo-explorer");
    }
  }

  [TestTag("Diagrams")]
  [Timeout(120_000)]
  public class Page_Given_
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Page_Given_>();

    public static async Task SampleRepository_Should_SelectTheFirstModelAndListEveryKind()
    {
      await using BunitContext bunitContext = DiagramsHost.NewContext(DiagramsHost.Fixture("sample-repository"));

      IRenderedComponent<DiagramsPage> renderedComponent = bunitContext.Render<DiagramsPage>();

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-sidebar]").ShouldNotBeNull(), Wait);
      renderedComponent.FindAll("[data-qa=diagrams-kind]").Select(element => element.GetAttribute("data-kind")).ShouldBe(["observed-package", "state-machine", "class-model"]);
      renderedComponent.Find("[data-qa=diagrams-selected-name]").TextContent.ShouldBe("door");
      renderedComponent.Find("[data-qa=diagrams-item][aria-current=true]").GetAttribute("data-name").ShouldBe("door");
      renderedComponent.Find("[data-qa=diagram-viewport]").GetAttribute("data-stale").ShouldBe("false");
      renderedComponent.Find("[data-qa=diagrams-reference]").GetAttribute("data-copy").ShouldBe("source/door-model/door-machine.cs:14 — door");
      string elements = renderedComponent.Find("[data-qa=diagram-viewport]").GetAttribute("data-element-refs") ?? "";
      JsonDocument.Parse(elements).RootElement.GetProperty("Closed").GetString().ShouldBe("source/door-model/door-machine.cs:16 — Closed");
      renderedComponent.FindAll("[data-qa=diagrams-empty]").ShouldBeEmpty();
      renderedComponent.FindAll("[data-qa=diagrams-live]").Count.ShouldBe(1);
    }

    public static async Task Selection_Should_SwapTheViewportDiagram()
    {
      await using BunitContext bunitContext = DiagramsHost.NewContext(DiagramsHost.Fixture("sample-repository"));
      IRenderedComponent<DiagramsPage> renderedComponent = bunitContext.Render<DiagramsPage>();
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagram-viewport]").ShouldNotBeNull(), Wait);
      renderedComponent.FindAll("[data-qa=viewport-copy-mermaid]").Count.ShouldBe(1);

      await renderedComponent.Find("[data-qa=diagrams-item][data-name=door-parts]").ClickAsync(new());

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-selected-name]").TextContent.ShouldBe("door-parts"), Wait);
      renderedComponent.Find("[data-qa=diagram-viewport]").GetAttribute("data-diagram-id").ShouldBe("class-model:source/door-model/door-class-model.cs:door-parts");
      renderedComponent.Find("[data-qa=diagram-viewport] svg").OuterHtml.ShouldContain("SmartLock");
      renderedComponent.FindAll("[data-qa=viewport-copy-mermaid]").ShouldBeEmpty();
    }

    public static async Task SourcePane_Should_MarkOnlyDiagnosticsForTheDisplayedFile()
    {
      await using BunitContext bunitContext = new();
      DiagramEntry diagramEntry = new()
      {
        Id = "class-model:door.cs:door",
        DiagramKind = FakeClassModelReader.ClassModelDiagramKind,
        Name = "door",
        RelativePath = "door.cs",
        Source = "first\nsecond",
        Diagnostics = [DiagramDiagnostic.Warning("local", "door.cs", 1), DiagramDiagnostic.Error("other", "other/door.cs", 2)],
      };

      IRenderedComponent<DiagramSourcePane> renderedComponent = bunitContext.Render<DiagramSourcePane>(
        componentParameterCollectionBuilder => componentParameterCollectionBuilder.Add(diagramSourcePane => diagramSourcePane.DiagramEntry, diagramEntry));

      renderedComponent.FindAll("[data-qa=diagrams-diagnostic]").Count.ShouldBe(2);
      renderedComponent.FindAll(".diagnostic-line").Single().GetAttribute("data-line").ShouldBe("1");
    }

    public static async Task SourceToggle_Should_ShowAndHideTheReadOnlySource()
    {
      await using BunitContext bunitContext = DiagramsHost.NewContext(DiagramsHost.Fixture("sample-repository"));
      IRenderedComponent<DiagramsPage> renderedComponent = bunitContext.Render<DiagramsPage>();
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-toggle-source]").ShouldNotBeNull(), Wait);
      renderedComponent.FindAll("[data-qa=diagrams-source-pane]").ShouldBeEmpty();

      await renderedComponent.Find("[data-qa=diagrams-toggle-source]").ClickAsync(new());

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-source-pane]").ShouldNotBeNull(), Wait);
      renderedComponent.Find("[data-qa=diagrams-source-path]").TextContent.ShouldBe("source/door-model/door-machine.cs");
      renderedComponent.Find("[data-qa=diagrams-toggle-source]").GetAttribute("aria-pressed").ShouldBe("true");
      renderedComponent.Find(".source-line.model-line").GetAttribute("data-line").ShouldBe("14");
      renderedComponent.Find(".source-line[data-line='16'] .line-number").GetAttribute("data-copy").ShouldBe("source/door-model/door-machine.cs:16 — door");
      renderedComponent.Find(".source-line[data-line='14'] [data-line-text]").TextContent.ShouldContain("Machine.Named<DoorState, DoorLog>(\"door\")");
      renderedComponent.FindAll("textarea, [contenteditable]").ShouldBeEmpty();

      await renderedComponent.Find("[data-qa=diagrams-toggle-source]").ClickAsync(new());

      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=diagrams-source-pane]").ShouldBeEmpty(), Wait);
    }

    public static async Task PlainRepository_Should_ShowTheEmptyState()
    {
      await using BunitContext bunitContext = DiagramsHost.NewContext(DiagramsHost.Fixture("plain-repository"));

      IRenderedComponent<DiagramsPage> renderedComponent = bunitContext.Render<DiagramsPage>();

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-empty]").ShouldNotBeNull(), Wait);
      renderedComponent.FindAll("[data-qa=diagrams-item]").Select(element => element.GetAttribute("data-kind")).ShouldBe(["observed-package"]);
      renderedComponent.Find("[data-qa=diagram-viewport]").ShouldNotBeNull();
    }

    public static async Task BrokenLiveEdit_Should_KeepTheLastGoodDrawingDimmedUnderTheBanner()
    {
      using TemporaryCopy temporaryCopy = TemporaryCopy.Of(DiagramsHost.Fixture("sample-repository"));
      await using BunitContext bunitContext = DiagramsHost.NewContext(temporaryCopy.Root);
      IRenderedComponent<DiagramsPage> renderedComponent = bunitContext.Render<DiagramsPage>();
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagram-viewport]").ShouldNotBeNull(), Wait);
      await renderedComponent.Find("[data-qa=diagrams-toggle-source]").ClickAsync(new());
      string goodSvg = renderedComponent.Find("[data-qa=diagram-viewport] svg").OuterHtml;
      string machineFile = Path.Combine(temporaryCopy.Root, "source", "door-model", "door-machine.cs");
      string text = await File.ReadAllTextAsync(machineFile);

      await File.WriteAllTextAsync(machineFile, text.Replace("GoTo(DoorState.Locked)", "GoTo(DoorState.Jammed)", StringComparison.Ordinal));

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=diagrams-error-banner]").ShouldNotBeNull(), Wait);
      renderedComponent.Find("[data-qa=diagrams-error-banner]").TextContent.ShouldContain("The last good diagram is shown dimmed.");
      renderedComponent.Find("[data-qa=diagrams-banner-diagnostic]").GetAttribute("data-copy").ShouldStartWith("source/door-model/door-machine.cs:18 — ");
      renderedComponent.Find("[data-qa=diagram-viewport]").GetAttribute("data-stale").ShouldBe("true");
      renderedComponent.Find("[data-qa=diagram-viewport]").ClassList.ShouldContain("stale");
      renderedComponent.Find("[data-qa=diagram-viewport] svg").OuterHtml.ShouldBe(goodSvg);
      renderedComponent.Find("[data-qa=diagrams-item][data-name=door] [data-qa=diagrams-item-error]").ShouldNotBeNull();
      renderedComponent.Find("[data-qa=diagrams-source-lines]").TextContent.ShouldContain("DoorState.Jammed");
      (renderedComponent.Find("[data-qa=diagrams-diagnostic][data-severity=error]").GetAttribute("data-copy") ?? "").ShouldContain("Jammed");

      await File.WriteAllTextAsync(machineFile, text.Replace(".State(DoorState.Locked)", ".State(DoorState.Locked)\n        .On<OpenDoor>().GoTo(DoorState.Opened).Done()", StringComparison.Ordinal));

      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=diagrams-error-banner]").ShouldBeEmpty(), Wait);
      renderedComponent.Find("[data-qa=diagram-viewport]").GetAttribute("data-stale").ShouldBe("false");
      renderedComponent.Find("[data-qa=diagram-viewport] svg").OuterHtml.ShouldNotBe(goodSvg);
      renderedComponent.Find("[data-qa=diagrams-selected-name]").TextContent.ShouldBe("door");
    }
  }

  file static class DiagramsHost
  {
    public static async Task<(WebApplication HostWebApplication, HttpClient SessionHttpClient)> StartAsync(string repositoryRoot, bool withProviders = true)
    {
      WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
      webApplicationBuilder.WebHost.UseTestServer();
      webApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddDiagrams(repositoryRoot));
      if (withProviders)
      {
        webApplicationBuilder.Services.AddFakeDiagramProviders();
      }

      webApplicationBuilder.Services.AddGeneratedMediator<ClientPipeline>();
      webApplicationBuilder.Services.AddSingleton<InspectorLog>();

      WebApplication webApplication = webApplicationBuilder.Build();
      webApplication.MapTimeWarpDevTools();
      await webApplication.StartAsync();
      return (webApplication, webApplication.GetTestClient());
    }

    public static async Task<string> GetPageAsync(string repositoryRoot, bool withProviders = true)
    {
      (WebApplication webApplication, HttpClient sourceHttpClient) = await StartAsync(repositoryRoot, withProviders);
      await using WebApplication startedWebApplication = webApplication;
      using HttpClient httpClient = sourceHttpClient;
      return await httpClient.GetStringAsync(new Uri("/diagrams", UriKind.Relative));
    }

    public static BunitContext NewContext(string repositoryRoot)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader, FolderRepositoryLoader>();
      hostApplicationBuilder.Services.Configure<DiagramsOptions>(diagramsOptions => diagramsOptions.DebounceMilliseconds = 50);
      hostApplicationBuilder.AddTimeWarpDevTools(devToolsBuilder => devToolsBuilder.AddDiagrams(repositoryRoot));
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

    public static string Fixture(string name) => RepoFile("tests", "fixtures", "diagrams", name);

    public static string RepoFile(params string[] parts)
    {
      DirectoryInfo? directoryInfo = new FileInfo(ThisFile()).Directory;
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      string root = directoryInfo?.FullName ?? throw new InvalidOperationException("No timewarp-dev-tools.slnx above the test file.");
      return Path.Combine([root, .. parts]);
    }

    private static string ThisFile([CallerFilePath] string callerPath = "") => callerPath;
  }

  file sealed class FolderRepositoryLoader : IRepositoryLoader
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
        foreach (string documentPath in Directory.GetFiles(Path.GetDirectoryName(projectPath)!, "*.cs", SearchOption.AllDirectories))
        {
          adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), Path.GetFileName(documentPath), filePath: documentPath, loader: TextLoader.From(TextAndVersion.Create(SourceText.From(""), VersionStamp.Default))));
        }
      }

      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, solutionPaths[0], ImmutableArray<string>.Empty, adhocWorkspace));
    }
  }

  file sealed class TemporaryCopy : IDisposable
  {
    private TemporaryCopy(string root)
    {
      Root = root;
    }

    public string Root { get; }

    public static TemporaryCopy Of(string source)
    {
      string root = Path.Combine(Path.GetTempPath(), "diagrams-page-" + Guid.NewGuid().ToString("N"));
      foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories).Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
      {
        string target = Path.Combine(root, Path.GetRelativePath(source, file));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(file, target);
      }

      return new TemporaryCopy(root);
    }

    public void Dispose()
    {
      try
      {
        Directory.Delete(Root, recursive: true);
      }
      catch (IOException)
      {
      }
    }
  }
}

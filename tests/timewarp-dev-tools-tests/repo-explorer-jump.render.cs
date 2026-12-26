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
// The Repo Explorer jump box (task 025): JumpIndex ranks exact, prefix, substring, then capital
// initials, breaks ties by project order then name, counts every kind whatever the scopes and caps
// the hits with a total; and the box on the page opens from its button and from the shortcut's
// callback, filters with the scope chips, moves the highlight and its preview with the arrows,
// opens the highlighted hit's deep link on Enter and closes on Escape.
#endregion

#region Design
// Two halves. The ranking tests build a RepositoryMap by hand (the map records are public), so each
// rank class and tie-break has one entry that proves it. The page tests render RepoExplorerPage
// with bUnit the way repo-explorer-keyboard.render.cs does (AddTimeWarpDevTools services minus the
// server Razor component services, the generated mediator, an interactive renderer, loose JS
// interop, an in-memory AdhocWorkspace). Two projects, app-domain then app-web, with types chosen
// so the query "order" hits every rank class. Ctrl+K itself, the focus moves and Back are the
// browser's: repo-explorer-jump.browser.cs checks them; here the shortcut is the JSInvokable it
// calls (OpenFromShortcut). bUnit's NavigationManager records Enter's navigation. A key fired on
// the query bubbles to the box (bUnit bubbles events as the browser does). The preview's path and
// full name carry one <wbr> per '.' or '/', so they wrap between segments only.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace RepoExplorerJump_
{
  using System.Collections.Immutable;
  using AngleSharp.Dom;
  using Bunit;
  using Microsoft.AspNetCore.Components;
  using Microsoft.AspNetCore.Components.Web;
  using Microsoft.CodeAnalysis;
  using Microsoft.CodeAnalysis.Text;
  using Microsoft.Extensions.DependencyInjection;
  using Microsoft.Extensions.Hosting;
  using TimeWarp.DevTools.RepoExplorer;
  using TimeWarp.DevTools.RepoExplorer.Components;
  using TimeWarp.DevTools.RepoExplorer.Components.Pages;
  using TimeWarp.DevTools.RepoExplorer.Loading;
  using TimeWarp.DevTools.RepoExplorer.Map;
  using TimeWarp.DevTools.Shell;
  using TimeWarp.Mediator.Generated;
  using TimeWarp.State;

  [TestTag("RepoExplorer")]
  [Timeout(120_000)]
  public class Jump_Given_
  {
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);
    private static string RepositoryRoot = "";

    [ModuleInitializer]
    internal static void Register() => RegisterTests<Jump_Given_>();

    public static async Task SetupOnce()
    {
      RepositoryRoot = Path.Combine(Path.GetTempPath(), "repo-explorer-jump-" + Guid.NewGuid().ToString("N"));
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

    public static async Task Search_Should_RankExactPrefixSubstringThenInitialsAndBreakTiesByProjectThenName()
    {
      JumpIndex jumpIndex = JumpIndex.Of(HandMap.New());

      JumpResult jumpResult = jumpIndex.Search("order");

      jumpResult.Hits.Select(jumpHit => jumpHit.JumpEntry.Name).ShouldBe
      (
        ["Order", "Order", "OrderLine", "Orders", "Orders", "OrdersPage", "ReorderPolicy", "GET api/orders/{id}", "GetOrder.Query", "OpenRecordDraftEditRequest"]
      );
      jumpResult.Hits.Select(jumpHit => jumpHit.JumpMatch).ShouldBe
      (
        [
          JumpMatch.Exact, JumpMatch.Exact, JumpMatch.Prefix, JumpMatch.Prefix, JumpMatch.Prefix, JumpMatch.Prefix,
          JumpMatch.Substring, JumpMatch.Substring, JumpMatch.Substring, JumpMatch.Initials,
        ]
      );
      jumpResult.Hits.Select(jumpHit => jumpHit.JumpEntry.ProjectName).ShouldBe
      (
        ["app-domain", "app-web", "app-domain", "app-domain", "app-web", "app-web", "app-domain", "app-web", "app-web", "app-domain"]
      );
      jumpResult.Hits.Select(jumpHit => jumpHit.JumpEntry.JumpKind).ShouldBe
      (
        [JumpKind.Type, JumpKind.Type, JumpKind.Type, JumpKind.Slice, JumpKind.Slice, JumpKind.Type, JumpKind.Type, JumpKind.Route, JumpKind.Type, JumpKind.Type]
      );
      jumpResult.Total.ShouldBe(10);

      JumpHit routeJumpHit = jumpResult.Hits[7];
      routeJumpHit.JumpEntry.Where.ShouldBe("app-web › Orders");
      routeJumpHit.JumpEntry.Location.ShouldBe("source/app-web/get-order.cs:3");
      routeJumpHit.JumpEntry.SubPath.ShouldBe("routes/get/api-orders-id");
      jumpResult.Hits[0].JumpEntry.Where.ShouldBe("app-domain › Orders");
      jumpResult.Hits[0].JumpEntry.Location.ShouldBe("source/app-domain/orders.cs:3");
      jumpResult.Hits[0].JumpEntry.SubPath.ShouldBe("types/app-features-orders-order");
      jumpResult.Hits[3].JumpEntry.Where.ShouldBe("app-domain");
      jumpResult.Hits[3].JumpEntry.SubPath.ShouldBe("projects/app-domain/slices/orders");

      await Task.CompletedTask;
    }

    public static async Task Search_Should_MatchCapitalInitialsWithoutCase()
    {
      JumpIndex jumpIndex = JumpIndex.Of(HandMap.New());

      foreach (string query in new[] { "CRH", "crh", "C R H" })
      {
        JumpResult jumpResult = jumpIndex.Search(query);
        jumpResult.Hits.Select(jumpHit => jumpHit.JumpEntry.Name).ShouldBe(["CreateRoleHandler"], query);
        jumpResult.Hits[0].JumpMatch.ShouldBe(JumpMatch.Initials, query);
      }

      jumpIndex.Search("createrolehandler").Hits.Single().JumpMatch.ShouldBe(JumpMatch.Exact);
      jumpIndex.Search("Create").Hits.Single().JumpMatch.ShouldBe(JumpMatch.Prefix);
      jumpIndex.Search("ad").Hits.Select(jumpHit => (jumpHit.JumpEntry.Name, jumpHit.JumpMatch)).ShouldBe([("app-domain", JumpMatch.Initials)]);
      JumpIndex.InitialsOf("CreateRoleHandler").ShouldBe("CRH");
      JumpIndex.InitialsOf("HTTPRequest").ShouldBe("HR");
      JumpIndex.InitialsOf("GetTodo.Query").ShouldBe("GTQ");
      JumpIndex.InitialsOf("timewarp-dev-tools").ShouldBe("TDT");
      JumpIndex.InitialsOf("Base64Encoder").ShouldBe("BE");

      await Task.CompletedTask;
    }

    public static async Task Search_Should_CountEveryKindWhateverTheScopesAndCapTheHits()
    {
      JumpIndex jumpIndex = JumpIndex.Of(HandMap.New());

      JumpResult scopedJumpResult = jumpIndex.Search("order", ImmutableHashSet.Create(JumpKind.Route, JumpKind.Slice));

      scopedJumpResult.Hits.Select(jumpHit => jumpHit.JumpEntry.JumpKind).ShouldBe([JumpKind.Slice, JumpKind.Slice, JumpKind.Route]);
      scopedJumpResult.Total.ShouldBe(3);
      scopedJumpResult.CountOf(JumpKind.Type).ShouldBe(7);
      scopedJumpResult.CountOf(JumpKind.Route).ShouldBe(1);
      scopedJumpResult.CountOf(JumpKind.Slice).ShouldBe(2);
      scopedJumpResult.CountOf(JumpKind.Project).ShouldBe(0);

      JumpResult cappedJumpResult = jumpIndex.Search("order", null, 3);
      cappedJumpResult.Hits.Length.ShouldBe(3);
      cappedJumpResult.Total.ShouldBe(10);

      JumpResult emptyJumpResult = jumpIndex.Search("   ");
      emptyJumpResult.Hits.ShouldBeEmpty();
      emptyJumpResult.Total.ShouldBe(0);
      emptyJumpResult.CountOf(JumpKind.Type).ShouldBe(9);
      emptyJumpResult.CountOf(JumpKind.Route).ShouldBe(1);
      emptyJumpResult.CountOf(JumpKind.Slice).ShouldBe(4);
      emptyJumpResult.CountOf(JumpKind.Project).ShouldBe(2);

      await Task.CompletedTask;
    }

    public static async Task JumpBox_Should_RankScopePreviewAndOpenTheHighlightedHit()
    {
      await using BunitContext bunitContext = JumpHost.NewContext(RepositoryRoot);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);
      NavigationManager navigationManager = bunitContext.Services.GetRequiredService<NavigationManager>();
      renderedComponent.FindAll("[data-qa=repo-explorer-jump]").ShouldBeEmpty();
      renderedComponent.Find("[data-qa=repo-explorer-jump-open]").GetAttribute("aria-keyshortcuts").ShouldBe("Control+K Meta+K");

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-jump-open]").ClickAsync(new()));
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-jump]").GetAttribute("aria-modal").ShouldBe("true"), Wait);
      ScopeCount(renderedComponent, "type").ShouldBe("9");
      ScopeCount(renderedComponent, "slice").ShouldBe("6");
      ScopeCount(renderedComponent, "project").ShouldBe("2");
      renderedComponent.Find("[data-qa=repo-explorer-jump-total]").TextContent.Trim().ShouldBe("Type to search the map.");

      await QueryAsync(renderedComponent, "order");

      renderedComponent.WaitForAssertion(() => ResultNames(renderedComponent).ShouldBe(["Order", "OrderLine", "Orders", "Orders", "OrdersPage", "ReorderPolicy", "OpenRecordDraftEditRequest"]), Wait);
      renderedComponent.FindAll("[data-qa=repo-explorer-jump-result]").Select(element => element.GetAttribute("data-match"))
        .ShouldBe(["exact", "prefix", "prefix", "prefix", "prefix", "substring", "initials"]);
      ScopeCount(renderedComponent, "type").ShouldBe("5");
      ScopeCount(renderedComponent, "route").ShouldBe("0");
      ScopeCount(renderedComponent, "slice").ShouldBe("2");
      ScopeCount(renderedComponent, "project").ShouldBe("0");
      renderedComponent.Find("[data-qa=repo-explorer-jump-total]").TextContent.Trim().ShouldBe("7 matches");
      renderedComponent.Find("[data-qa=repo-explorer-jump-preview]").GetAttribute("data-key").ShouldBe("type:type-app-features-orders-order");
      renderedComponent.Find("[data-qa=repo-explorer-jump-preview-kind]").TextContent.ShouldBe("type");
      renderedComponent.Find("[data-qa=repo-explorer-jump-preview-where]").TextContent.ShouldBe("app-domain › Orders");
      renderedComponent.Find("[data-qa=repo-explorer-jump-preview-location]").TextContent.ShouldBe("source/app-domain/orders.cs:3");
      renderedComponent.FindAll("[data-qa=repo-explorer-jump-preview-location] wbr").Count.ShouldBe(3);
      renderedComponent.Find("[data-qa=repo-explorer-jump-preview-title]").TextContent.ShouldNotBeNullOrWhiteSpace();
      renderedComponent.FindAll("[data-qa=repo-explorer-jump-preview-title] wbr").Count
        .ShouldBe(renderedComponent.Find("[data-qa=repo-explorer-jump-preview-title]").TextContent.Count(character => character is '.' or '/'));
      renderedComponent.Find("[data-qa=repo-explorer-jump-input]").GetAttribute("aria-activedescendant").ShouldBe("repo-explorer-jump-option-0");

      await renderedComponent.InvokeAsync(() => Scope(renderedComponent, "type").ClickAsync(new()));

      renderedComponent.WaitForAssertion(() => ResultNames(renderedComponent).ShouldBe(["Orders", "Orders"]), Wait);
      Scope(renderedComponent, "type").GetAttribute("aria-pressed").ShouldBe("false");
      ScopeCount(renderedComponent, "type").ShouldBe("5");
      renderedComponent.Find("[data-qa=repo-explorer-jump-total]").GetAttribute("data-total").ShouldBe("2");

      await renderedComponent.InvokeAsync(() => Scope(renderedComponent, "type").ClickAsync(new()));
      renderedComponent.WaitForAssertion(() => ResultNames(renderedComponent).Length.ShouldBe(7), Wait);

      await KeyAsync(renderedComponent, "ArrowDown");
      await KeyAsync(renderedComponent, "ArrowDown");
      await KeyAsync(renderedComponent, "ArrowDown");
      await KeyAsync(renderedComponent, "ArrowUp");

      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-jump-preview]").GetAttribute("data-key").ShouldBe("project:source/app-domain/app-domain.csproj|slice:Product:Orders"), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-jump-result][aria-selected=true]").GetAttribute("data-name").ShouldBe("Orders");
      renderedComponent.Find("[data-qa=repo-explorer-jump-preview-kind]").TextContent.ShouldBe("slice");

      await KeyAsync(renderedComponent, "Enter");

      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=repo-explorer-jump]").ShouldBeEmpty(), Wait);
      new Uri(navigationManager.Uri).AbsolutePath.ShouldBe("/repo-explorer/projects/app-domain/slices/orders");
    }

    public static async Task JumpBox_Should_OpenFromTheShortcutAndCloseOnEscape()
    {
      await using BunitContext bunitContext = JumpHost.NewContext(RepositoryRoot);
      IRenderedComponent<RepoExplorerPage> renderedComponent = Render(bunitContext);
      NavigationManager navigationManager = bunitContext.Services.GetRequiredService<NavigationManager>();
      string startUri = navigationManager.Uri;
      IRenderedComponent<RepoExplorerJumpBox> jumpBoxRenderedComponent = renderedComponent.FindComponent<RepoExplorerJumpBox>();

      await renderedComponent.InvokeAsync(() => jumpBoxRenderedComponent.Instance.OpenFromShortcut());
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-jump]").ShouldNotBeNull(), Wait);

      await QueryAsync(renderedComponent, "CRH");
      renderedComponent.WaitForAssertion(() => ResultNames(renderedComponent).ShouldBe(["CreateRoleHandler"]), Wait);
      renderedComponent.Find("[data-qa=repo-explorer-jump-preview-match]").TextContent.ShouldBe("initials match");

      await QueryAsync(renderedComponent, "zzz");
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-jump-total]").TextContent.Trim().ShouldBe("No matches."), Wait);
      await KeyAsync(renderedComponent, "Enter");
      renderedComponent.Find("[data-qa=repo-explorer-jump]").ShouldNotBeNull();

      await renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-jump]").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" }));

      renderedComponent.WaitForAssertion(() => renderedComponent.FindAll("[data-qa=repo-explorer-jump]").ShouldBeEmpty(), Wait);
      navigationManager.Uri.ShouldBe(startUri, "Escape or an Enter with no hit moved the URL.");
    }

    private static IRenderedComponent<RepoExplorerPage> Render(BunitContext bunitContext)
    {
      IRenderedComponent<RepoExplorerPage> renderedComponent = bunitContext.Render<RepoExplorerPage>();
      renderedComponent.WaitForAssertion(() => renderedComponent.Find("[data-qa=repo-explorer-jump-open]").ShouldNotBeNull(), Wait);
      return renderedComponent;
    }

    private static Task QueryAsync(IRenderedComponent<RepoExplorerPage> renderedComponent, string query) =>
      renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-jump-input]").InputAsync(new ChangeEventArgs { Value = query }));

    private static Task KeyAsync(IRenderedComponent<RepoExplorerPage> renderedComponent, string key) =>
      renderedComponent.InvokeAsync(() => renderedComponent.Find("[data-qa=repo-explorer-jump-input]").KeyDownAsync(new KeyboardEventArgs { Key = key }));

    private static IElement Scope(IRenderedComponent<RepoExplorerPage> renderedComponent, string kind) =>
      renderedComponent.Find($"[data-qa=repo-explorer-jump-scope][data-kind={kind}]");

    private static string? ScopeCount(IRenderedComponent<RepoExplorerPage> renderedComponent, string kind) =>
      Scope(renderedComponent, kind).GetAttribute("data-count");

    private static string[] ResultNames(IRenderedComponent<RepoExplorerPage> renderedComponent) =>
      [.. renderedComponent.FindAll("[data-qa=repo-explorer-jump-result]").Select(element => element.GetAttribute("data-name") ?? "")];
  }

  file static class HandMap
  {
    public static RepositoryMap New()
    {
      TypeMap orderTypeMap = Type("App.Features.Orders.Order", "Order", "source/app-domain/orders.cs:3");
      TypeMap orderLineTypeMap = Type("App.Features.Orders.OrderLine", "OrderLine", "source/app-domain/orders.cs:4");
      TypeMap reorderPolicyTypeMap = Type("App.Features.Orders.ReorderPolicy", "ReorderPolicy", "source/app-domain/orders.cs:5");
      TypeMap openRecordDraftEditRequestTypeMap = Type("App.Features.Orders.OpenRecordDraftEditRequest", "OpenRecordDraftEditRequest", "source/app-domain/orders.cs:6");
      TypeMap createRoleHandlerTypeMap = Type("App.Features.Roles.CreateRoleHandler", "CreateRoleHandler", "source/app-domain/roles.cs:3");
      TypeMap webOrderTypeMap = Type("App.Features.Orders.Pages.Order", "Order", "source/app-web/order.cs:3");
      TypeMap ordersPageTypeMap = Type("App.Features.Orders.Pages.OrdersPage", "OrdersPage", "source/app-web/orders-page.cs:3");
      TypeMap getOrderQueryTypeMap = Type("App.Features.Orders.GetOrder.Query", "GetOrder.Query", "source/app-web/get-order.cs:3");
      TypeMap webHostTypeMap = Type("App.Web.WebHost", "WebHost", "source/app-web/program.cs:3");
      ProjectMap appDomainProjectMap = new
      (
        "app-domain", "source/app-domain/app-domain.csproj", "App.Features", true,
        [new SliceMap("Orders", SliceTier.Product, [orderTypeMap, orderLineTypeMap, reorderPolicyTypeMap, openRecordDraftEditRequestTypeMap]), new SliceMap("Roles", SliceTier.Product, [createRoleHandlerTypeMap])],
        [],
        new TestProjectVerdict([], false)
      );
      ProjectMap appWebProjectMap = new
      (
        "app-web", "source/app-web/app-web.csproj", "App.Features", true,
        [new SliceMap("Orders", SliceTier.Product, [webOrderTypeMap, ordersPageTypeMap, getOrderQueryTypeMap]), new SliceMap("", SliceTier.Outside, [webHostTypeMap])],
        [new RouteMap("GET", "api/orders/{id}", getOrderQueryTypeMap, null)],
        new TestProjectVerdict([], false)
      );
      return new RepositoryMap("/repo", "repo.slnx", TimeSpan.Zero, [appDomainProjectMap, appWebProjectMap], []);
    }

    private static TypeMap Type(string fullName, string name, string location)
    {
      int colon = location.LastIndexOf(':');
      TypeDeclaration typeDeclaration = new(location[..colon], int.Parse(location[(colon + 1)..], System.Globalization.CultureInfo.InvariantCulture), Generated: false);
      return new(fullName, name, "class", [typeDeclaration], "type-" + NodeRoute.Slug(fullName));
    }
  }

  file static class JumpHost
  {
    public static BunitContext NewContext(string repositoryRoot)
    {
      HostApplicationBuilder hostApplicationBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
      hostApplicationBuilder.Services.AddSingleton<IRepositoryLoader>(new JumpRepositoryLoader());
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

  file sealed class JumpRepositoryLoader : IRepositoryLoader
  {
    public Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
    {
      AdhocWorkspace adhocWorkspace = new();
      AddProject
      (
        adhocWorkspace, repositoryRoot, "source/app-domain", "app-domain",
        ("orders.cs", "namespace App.Features.Orders;\n\npublic class Order;\npublic record OrderLine;\npublic class ReorderPolicy;\npublic class OpenRecordDraftEditRequest;\n"),
        ("roles.cs", "namespace App.Features.Roles;\n\npublic class CreateRoleHandler;\n"),
        ("outside.cs", "namespace App.Hosting;\n\npublic class DomainHost;\n")
      );
      AddProject
      (
        adhocWorkspace, repositoryRoot, "source/app-web", "app-web",
        ("orders-page.cs", "namespace App.Features.Orders.Pages;\n\npublic class OrdersPage;\n"),
        ("billing.cs", "namespace App.Features.Billing;\n\npublic class Invoice;\n"),
        ("program.cs", "namespace App.Web;\n\npublic class WebHost;\n")
      );
      return Task.FromResult(RepositoryLoad.FromSolution(adhocWorkspace.CurrentSolution, Path.Combine(repositoryRoot, "jump-repository.slnx"), ImmutableArray<string>.Empty, adhocWorkspace));
    }

    private static void AddProject(AdhocWorkspace adhocWorkspace, string repositoryRoot, string folder, string name, params (string FileName, string Text)[] documents)
    {
      string projectFolder = Path.Combine(repositoryRoot, folder);
      ProjectInfo projectInfo = ProjectInfo.Create(ProjectId.CreateNewId(), VersionStamp.Default, name, name, LanguageNames.CSharp, filePath: Path.Combine(projectFolder, name + ".csproj"))
        .WithDefaultNamespace("App");
      Project project = adhocWorkspace.AddProject(projectInfo);
      foreach ((string fileName, string text) in documents)
      {
        adhocWorkspace.AddDocument(DocumentInfo.Create(DocumentId.CreateNewId(project.Id), fileName, filePath: Path.Combine(projectFolder, fileName), loader: TextLoader.From(TextAndVersion.Create(SourceText.From(text), VersionStamp.Default))));
      }
    }
  }
}

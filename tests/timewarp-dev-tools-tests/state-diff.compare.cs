#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:property PublishAot=false

#region Purpose
// Proves StateDiff reports add, remove, change, nested, and array edits, and the no-snapshot cases.
// Ported from timewarp-state timewarp-state-devtools-tests.
#endregion

#region Design
// Compares JSON strings. Truncated and unparsed payloads stay unparsed so the UI can show raw text.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace StateDiff_
{
  using TimeWarp.DevTools.State.Features.Inspector;

  [TestTag("State")]
  public class Compare_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Compare_Given_>();

    public static async Task SelectedSpanWithoutSnapshot_Should_ReportNoSnapshot()
    {
      StateDiff.Result result = StateDiff.Compare("{}", beforeTruncated: false, afterJson: null, afterTruncated: false, rootName: "CounterState");
      result.Status.ShouldBe(StateDiff.Status.NoSnapshot);
      result.Nodes.ShouldBeEmpty();
      result.Initial.ShouldBeFalse();
      await Task.CompletedTask;
    }

    public static async Task TruncatedSnapshot_Should_KeepTruncationAndSkipTheTree()
    {
      const string after = """{"count":1}""";
      StateDiff.Result result = StateDiff.Compare("{}", beforeTruncated: false, after, afterTruncated: true, rootName: "CounterState");
      result.Status.ShouldBe(StateDiff.Status.Truncated);
      result.Raw.ShouldBe(after);
      result.Nodes.ShouldBeEmpty();

      StateDiff.Compare(after, beforeTruncated: true, """{"count":2}""", afterTruncated: false, rootName: "CounterState")
        .Status.ShouldBe(StateDiff.Status.Truncated);
      await Task.CompletedTask;
    }

    public static async Task UnparsedJsonOnEitherSide_Should_ReportUnparsed()
    {
      StateDiff.Compare("{}", false, "{", false, "CounterState").Status.ShouldBe(StateDiff.Status.Unparsed);
      StateDiff.Compare("{", false, "{}", false, "CounterState").Status.ShouldBe(StateDiff.Status.Unparsed);
      await Task.CompletedTask;
    }

    public static async Task MissingPreviousSnapshot_Should_ReportAnAddedTree()
    {
      StateDiff.Result result = StateDiff.Compare
      (
        beforeJson: null,
        beforeTruncated: false,
        afterJson: """{"count":1}""",
        afterTruncated: false,
        rootName: "CounterState"
      );

      result.Status.ShouldBe(StateDiff.Status.Changes);
      result.Initial.ShouldBeTrue();
      StateDiff.Node node = result.Nodes.ShouldHaveSingleItem();
      node.Kind.ShouldBe(StateDiff.ChangeKind.Added);
      StateDiff.Node countNode = node.Children.ShouldHaveSingleItem();
      countNode.Name.ShouldBe("count");
      countNode.Kind.ShouldBe(StateDiff.ChangeKind.Added);
      countNode.AfterText.ShouldBe("1");
      countNode.Path.ShouldBe("CounterState.count");
      await Task.CompletedTask;
    }

    public static async Task EqualObjectsInAnyKeyOrder_Should_ReportNoChange()
    {
      StateDiff.Result result = StateDiff.Compare
      (
        """{"b":1,"a":2}""",
        false,
        """{"a":2,"b":1}""",
        false,
        "CounterState"
      );
      result.Status.ShouldBe(StateDiff.Status.NoChange);
      result.Nodes.ShouldBeEmpty();
      await Task.CompletedTask;
    }

    public static async Task AddedRemovedChangedNestedAndArrayEdits_Should_ReportEachEdit()
    {
      string before = """{"keep":1,"gone":2,"nested":{"x":1,"y":2},"list":[1,2]}""";
      string after = """{"keep":1,"added":3,"nested":{"x":9,"y":2},"list":[1,4,5]}""";
      StateDiff.Result result = StateDiff.Compare(before, false, after, false, "CounterState");

      result.Status.ShouldBe(StateDiff.Status.Changes);
      result.Initial.ShouldBeFalse();
      StateDiff.Node node = result.Nodes.ShouldHaveSingleItem();
      node.Kind.ShouldBe(StateDiff.ChangeKind.Nested);
      node.Children.Select(childNode => childNode.Name).ShouldBe(["added", "gone", "list", "nested"]);

      node.Children[0].Kind.ShouldBe(StateDiff.ChangeKind.Added);
      node.Children[0].AfterText.ShouldBe("3");
      node.Children[1].Kind.ShouldBe(StateDiff.ChangeKind.Removed);
      node.Children[1].BeforeText.ShouldBe("2");

      StateDiff.Node listNode = node.Children[2];
      listNode.Kind.ShouldBe(StateDiff.ChangeKind.Nested);
      listNode.Children.Select(childNode => childNode.Name).ShouldBe(["1", "2"]);
      listNode.Children[0].Kind.ShouldBe(StateDiff.ChangeKind.Changed);
      listNode.Children[0].BeforeText.ShouldBe("2");
      listNode.Children[0].AfterText.ShouldBe("4");
      listNode.Children[0].Path.ShouldBe("CounterState.list[1]");
      listNode.Children[1].Kind.ShouldBe(StateDiff.ChangeKind.Added);
      listNode.Children[1].AfterText.ShouldBe("5");
      listNode.Children[1].Path.ShouldBe("CounterState.list[2]");

      StateDiff.Node nestedNode = node.Children[3];
      nestedNode.Kind.ShouldBe(StateDiff.ChangeKind.Nested);
      StateDiff.Node changedNode = nestedNode.Children.ShouldHaveSingleItem();
      changedNode.Name.ShouldBe("x");
      changedNode.Kind.ShouldBe(StateDiff.ChangeKind.Changed);
      changedNode.BeforeText.ShouldBe("1");
      changedNode.AfterText.ShouldBe("9");
      changedNode.Path.ShouldBe("CounterState.nested.x");
      await Task.CompletedTask;
    }
  }
}

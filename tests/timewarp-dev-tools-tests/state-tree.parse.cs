#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:property PublishAot=false

#region Purpose
// Proves StateTree turns snapshot JSON into a stable collapsible model and refuses truncated text.
// Ported from timewarp-state timewarp-state-devtools-tests.
#endregion

#region Design
// Calls StateTree.Parse directly. No component host is needed.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace StateTree_
{
  using TimeWarp.DevTools.State.Features.Inspector;

  [TestTag("State")]
  public class Parse_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Parse_Given_>();

    public static async Task ObjectJson_Should_BuildOrderedKeysTypedScalarsAndArrayPaths()
    {
      StateTree.Document document = StateTree.Parse
      (
        """{"z":1,"a":"hi","b":true,"c":null,"items":[2]}""",
        truncated: false,
        rootName: "CounterState"
      );

      document.Parsed.ShouldBeTrue();
      document.Truncated.ShouldBeFalse();
      StateTree.Branch branch = document.RootNode.ShouldBeOfType<StateTree.Branch>();
      branch.Path.ShouldBe("CounterState");
      branch.Array.ShouldBeFalse();
      branch.Children.Select(childNode => childNode.Name).ShouldBe(["a", "b", "c", "items", "z"]);

      StateTree.Scalar scalar = branch.Children[0].ShouldBeOfType<StateTree.Scalar>();
      scalar.Text.ShouldBe("hi");
      scalar.Kind.ShouldBe(StateTree.ValueKind.String);
      scalar.Path.ShouldBe("CounterState.a");

      branch.Children[1].ShouldBeOfType<StateTree.Scalar>().Kind.ShouldBe(StateTree.ValueKind.Boolean);
      branch.Children[2].ShouldBeOfType<StateTree.Scalar>().Kind.ShouldBe(StateTree.ValueKind.Null);
      branch.Children[4].ShouldBeOfType<StateTree.Scalar>().Kind.ShouldBe(StateTree.ValueKind.Number);

      StateTree.Branch itemsBranch = branch.Children[3].ShouldBeOfType<StateTree.Branch>();
      itemsBranch.Array.ShouldBeTrue();
      itemsBranch.Path.ShouldBe("CounterState.items");
      StateTree.Scalar itemScalar = itemsBranch.Children.ShouldHaveSingleItem().ShouldBeOfType<StateTree.Scalar>();
      itemScalar.Path.ShouldBe("CounterState.items[0]");
      itemScalar.Text.ShouldBe("2");
      await Task.CompletedTask;
    }

    public static async Task JsonNullRoot_Should_ParseAsANullScalar()
    {
      StateTree.Document document = StateTree.Parse("null", truncated: false, rootName: "CounterState");
      document.Parsed.ShouldBeTrue();
      StateTree.Scalar scalar = document.RootNode.ShouldBeOfType<StateTree.Scalar>();
      scalar.Kind.ShouldBe(StateTree.ValueKind.Null);
      scalar.Text.ShouldBe("null");
      await Task.CompletedTask;
    }

    public static async Task TruncatedJson_Should_KeepTheFlagAndRefuseToParse()
    {
      const string json = """{"count":1}""";
      StateTree.Document document = StateTree.Parse(json, truncated: true, rootName: "CounterState");
      document.Parsed.ShouldBeFalse();
      document.Truncated.ShouldBeTrue();
      document.RootNode.ShouldBeNull();
      document.Raw.ShouldBe(json);
      await Task.CompletedTask;
    }

    public static async Task EmptyOrInvalidJson_Should_Refuse()
    {
      StateTree.Parse(null, truncated: false, rootName: "CounterState").Parsed.ShouldBeFalse();
      StateTree.Parse("", truncated: false, rootName: "CounterState").Parsed.ShouldBeFalse();
      StateTree.Document document = StateTree.Parse("{", truncated: false, rootName: "CounterState");
      document.Parsed.ShouldBeFalse();
      document.Truncated.ShouldBeFalse();
      document.Raw.ShouldBe("{");
      await Task.CompletedTask;
    }
  }
}

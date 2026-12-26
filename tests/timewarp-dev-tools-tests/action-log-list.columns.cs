#!/usr/bin/env -S dotnet --
#:sdk Microsoft.NET.Sdk.Web
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-state/timewarp-dev-tools-state.csproj
#:project $(TestsDirectory)timewarp-dev-tools-test-support/timewarp-dev-tools-test-support.csproj
#:property PublishAot=false

#region Purpose
// Checks the shared grid and minimum width for the seven action log columns.
// Ported from timewarp-state timewarp-state-devtools-tests/action-log-columns-tests.cs.
#endregion

#region Design
// The render test checks the cells. Here --log-min-width is the border-box floor of the track minimums, the gaps,
// and the horizontal padding.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace ActionLogList_
{
  using static TimeWarp.DevTools.TestSupport.TestRepository;

  [TestTag("State")]
  public class Columns_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<Columns_Given_>();

    public static async Task Grid_Should_FitSevenColumns()
    {
      const int columnCount = 7;
      string css = ReadComponent("ActionLogList.razor.css");
      string template = CustomProperty(css, "--log-columns");
      CountTracks(template).ShouldBe(columnCount);
      decimal minWidth = SumTrackFloors(template) + ((columnCount - 1) * 0.6m) + 1.4m;
      CustomProperty(css, "--log-min-width").ShouldBe(minWidth.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "rem");
      css.ShouldContain("min-width: var(--log-min-width)");
      css.ShouldContain("column-gap: 0.6rem");
      css.ShouldContain("padding: 0.4rem 0.7rem");
      css.ShouldContain("padding: 0.55rem 0.7rem");
      css.Split("--log-columns:", StringSplitOptions.None).Length.ShouldBe(2);
      css.ShouldContain(".log-head,\n.row");
      css.ShouldContain("grid-template-columns: var(--log-columns)");
      css.ShouldContain("position: sticky");
      css.ShouldContain("text-overflow: ellipsis");
      css.ShouldContain("width: fit-content");
      css.ShouldNotContain("grid-template-columns: 1fr 1fr");
      css.ShouldNotContain("#");

      await Task.CompletedTask;
    }

    private static string ReadComponent(string fileName) =>
      NormalizeNewlines(File.ReadAllText(Path.Combine(RepoRoot(), "source", "timewarp-dev-tools-state", "components", "inspector", fileName)));

    private static string CustomProperty(string css, string name)
    {
      string marker = name + ":";
      int start = css.IndexOf(marker, StringComparison.Ordinal);
      start.ShouldBeGreaterThanOrEqualTo(0);
      string rest = css[(start + marker.Length)..];
      int end = rest.IndexOf(';', StringComparison.Ordinal);
      end.ShouldBeGreaterThan(0);
      return rest[..end].Trim();
    }

    private static int CountTracks(string template)
    {
      int count = 0;
      int depth = 0;
      bool inTrack = false;
      foreach (char character in template)
      {
        if (character == '(')
        {
          depth++;
        }
        else if (character == ')')
        {
          depth--;
        }

        if (depth == 0 && char.IsWhiteSpace(character))
        {
          inTrack = false;
          continue;
        }

        if (!inTrack)
        {
          count++;
          inTrack = true;
        }
      }

      return count;
    }

    private static string NormalizeNewlines(string text) =>
      text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal);

    private static decimal SumTrackFloors(string template)
    {
      decimal sum = 0;
      foreach (string track in SplitTracks(template))
      {
        sum += FloorOf(track);
      }

      return sum;
    }

    private static List<string> SplitTracks(string template)
    {
      List<string> tracks = [];
      int depth = 0;
      int start = 0;
      for (int index = 0; index < template.Length; index++)
      {
        char character = template[index];
        if (character == '(')
        {
          depth++;
        }
        else if (character == ')')
        {
          depth--;
        }

        if (depth == 0 && char.IsWhiteSpace(character))
        {
          if (index > start)
          {
            tracks.Add(template[start..index]);
          }

          start = index + 1;
        }
      }

      if (start < template.Length)
      {
        string tail = template[start..].Trim();
        if (tail.Length > 0)
        {
          tracks.Add(tail);
        }
      }

      return tracks;
    }

    private static decimal FloorOf(string track)
    {
      int rem = track.IndexOf("rem", StringComparison.Ordinal);
      rem.ShouldBeGreaterThan(0);
      int start = rem;
      while (start > 0 && (char.IsDigit(track[start - 1]) || track[start - 1] == '.'))
      {
        start--;
      }

      return decimal.Parse(track[start..rem], System.Globalization.CultureInfo.InvariantCulture);
    }
  }
}

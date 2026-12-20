#region Purpose
// The part of a generated document the type pane shows: the lines around one declaration.
#endregion

#region Design
// Task 030. A generated document can be megabytes (timewarp-architecture's largest is 4.5 MB of
// Mediator pipeline code), and the pane renders over the circuit, so it shows at most Radius lines
// either side of the declaration's line, the declaration's line included, and says which lines of
// how many it shows. A short file shows whole. Lines split on \n; a \r before it stays with its line
// and the browser's <pre> ignores it. A line number outside the file clamps to its first or last line.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public sealed record SourceExcerpt(int FirstLine, int LastLine, int LineCount, string Text)
{
  public const int Radius = 200;

  public bool Whole => FirstLine == 1 && LastLine == LineCount;

  public static SourceExcerpt Of(string text, int line, int radius = Radius)
  {
    ArgumentNullException.ThrowIfNull(text);
    ArgumentOutOfRangeException.ThrowIfNegative(radius);
    string[] lines = text.Split('\n');
    int lineCount = lines.Length;
    int center = Math.Clamp(line, 1, lineCount);
    int firstLine = Math.Max(1, center - radius);
    int lastLine = Math.Min(lineCount, center + radius);
    return new SourceExcerpt(firstLine, lastLine, lineCount, string.Join('\n', lines[(firstLine - 1)..lastLine]));
  }
}

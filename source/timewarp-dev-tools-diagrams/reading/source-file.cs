#region Purpose
// One C# file as a reader sees it: its path, its path relative to the repository, its text and tree.
#endregion

#region Design
// The catalog supplies a project Compilation containing this exact SyntaxTree. An edit replaces
// the workspace tree using its original parse options. Standalone files use preview syntax only.
// LineOf turns a node's position into the 1-based line the source pane and references use.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading;

public sealed class SourceFile
{
  private static readonly CSharpParseOptions PreviewCSharpParseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);

  public SourceFile(string filePath, string relativePath, string text)
  {
    FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
    RelativePath = relativePath ?? throw new ArgumentNullException(nameof(relativePath));
    Text = text ?? throw new ArgumentNullException(nameof(text));
    SyntaxTree = CSharpSyntaxTree.ParseText(text, PreviewCSharpParseOptions, filePath);
  }

  internal SourceFile(string relativePath, string text, SyntaxTree syntaxTree, Compilation compilation)
  {
    FilePath = syntaxTree.FilePath;
    RelativePath = relativePath;
    Text = text;
    SyntaxTree = syntaxTree;
    Compilation = compilation;
  }

  public Compilation? Compilation { get; }

  public string FilePath { get; }

  public string RelativePath { get; }

  public string Text { get; }

  public SyntaxTree SyntaxTree { get; }

  public static int LineOf(SyntaxNode syntaxNode)
  {
    ArgumentNullException.ThrowIfNull(syntaxNode);
    return syntaxNode.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
  }

  public static int LineOf(SyntaxToken syntaxToken) => syntaxToken.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

  public ImmutableArray<DiagramDiagnostic> SyntaxErrors(SyntaxNode syntaxNode)
  {
    ArgumentNullException.ThrowIfNull(syntaxNode);
    return
    [
      .. syntaxNode.GetDiagnostics()
        .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
        .Select(diagnostic => DiagramDiagnostic.Error
        (
          $"{diagnostic.Id}: {diagnostic.GetMessage(CultureInfo.InvariantCulture)}",
          RelativePath,
          diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1
        ))
    ];
  }
}

#region Purpose
// The repository node a related-link contributor is asked about: a type, by its full name and the
// file that declares it, or a set of folders.
#endregion

#region Design
// Task 029. Domain-neutral: it names a node by plain strings, so the contract references no plugin
// and no Roslyn type. RepositoryRoot is the full path of the repository the asking view shows, so a
// contributor that reads another repository can answer with nothing. Paths are relative to that
// root with forward slashes; a folder at the root is "". A type's DeclaringFile is the file of its
// first declaration (a handwritten one when it has any), or null. Folders is a slice's folders, in
// ordinal order without repeats: a slice is a namespace, and its types may sit in more than one
// folder. Key names the request (kind, root and node) so a view can tell an answer for the node it
// shows from an answer for one it has left.
// The closed set lets the compiler check that contributors handle every request kind.
#endregion

namespace TimeWarp.DevTools;

public closed class RelatedLinkRequest
{
  private RelatedLinkRequest(string repositoryRoot) => RepositoryRoot = repositoryRoot;

  public string RepositoryRoot { get; }

  public abstract string Key { get; }

  public sealed class TypeRequest : RelatedLinkRequest
  {
    internal TypeRequest(string repositoryRoot, string typeFullName, string? declaringFile) : base(repositoryRoot)
    {
      TypeFullName = typeFullName;
      DeclaringFile = declaringFile;
    }

    public string TypeFullName { get; }

    public string? DeclaringFile { get; }

    public override string Key => "type|" + RepositoryRoot + "|" + TypeFullName + "|" + DeclaringFile;
  }

  public sealed class FoldersRequest : RelatedLinkRequest
  {
    internal FoldersRequest(string repositoryRoot, IReadOnlyList<string> folders) : base(repositoryRoot) => Folders = folders;

    public IReadOnlyList<string> Folders { get; }

    public override string Key => "folder|" + RepositoryRoot + "|" + string.Join("|", Folders);
  }

  public static TypeRequest ForType(string repositoryRoot, string typeFullName, string? declaringFile)
  {
    ArgumentNullException.ThrowIfNull(repositoryRoot);
    ArgumentException.ThrowIfNullOrWhiteSpace(typeFullName);
    string? normalized = declaringFile is null ? null : Normalize(declaringFile);
    return new TypeRequest(repositoryRoot, typeFullName, normalized);
  }

  public static FoldersRequest ForFolders(string repositoryRoot, IEnumerable<string> folders)
  {
    ArgumentNullException.ThrowIfNull(repositoryRoot);
    ArgumentNullException.ThrowIfNull(folders);
    string[] normalized = [.. folders.Select(Normalize).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
    return new FoldersRequest(repositoryRoot, normalized);
  }

  private static string Normalize(string path) => path.Replace('\\', '/').Trim('/');
}

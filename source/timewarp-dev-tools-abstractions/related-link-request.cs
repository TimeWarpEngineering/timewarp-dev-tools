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
#endregion

namespace TimeWarp.DevTools;

public enum RelatedNodeKind
{
  Type,
  Folder,
}

public sealed class RelatedLinkRequest
{
  private RelatedLinkRequest(string repositoryRoot, RelatedNodeKind relatedNodeKind, string? typeFullName, string? declaringFile, IReadOnlyList<string> folders)
  {
    RepositoryRoot = repositoryRoot;
    RelatedNodeKind = relatedNodeKind;
    TypeFullName = typeFullName;
    DeclaringFile = declaringFile;
    Folders = folders;
  }

  public string RepositoryRoot { get; }

  public RelatedNodeKind RelatedNodeKind { get; }

  public string? TypeFullName { get; }

  public string? DeclaringFile { get; }

  public IReadOnlyList<string> Folders { get; }

  public string Key => RelatedNodeKind == RelatedNodeKind.Type
    ? "type|" + RepositoryRoot + "|" + TypeFullName + "|" + DeclaringFile
    : "folder|" + RepositoryRoot + "|" + string.Join("|", Folders);

  public static RelatedLinkRequest ForType(string repositoryRoot, string typeFullName, string? declaringFile)
  {
    ArgumentNullException.ThrowIfNull(repositoryRoot);
    ArgumentException.ThrowIfNullOrWhiteSpace(typeFullName);
    string? normalized = declaringFile is null ? null : Normalize(declaringFile);
    return new RelatedLinkRequest(repositoryRoot, RelatedNodeKind.Type, typeFullName, normalized, []);
  }

  public static RelatedLinkRequest ForFolders(string repositoryRoot, IEnumerable<string> folders)
  {
    ArgumentNullException.ThrowIfNull(repositoryRoot);
    ArgumentNullException.ThrowIfNull(folders);
    string[] normalized = [.. folders.Select(Normalize).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
    return new RelatedLinkRequest(repositoryRoot, RelatedNodeKind.Folder, null, null, normalized);
  }

  private static string Normalize(string path) => path.Replace('\\', '/').Trim('/');
}

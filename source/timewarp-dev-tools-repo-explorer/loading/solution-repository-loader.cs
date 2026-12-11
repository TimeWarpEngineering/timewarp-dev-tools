#region Purpose
// Slice 1 loader: open the .slnx at the repository root with Roslyn's MSBuild msBuildWorkspace.
#endregion

#region Design
// Only the root folder is searched, never subfolders: the repository root is the unit and its
// solution sits there. With more than one .slnx the first by ordinal name is used and the page
// names it. MSBuildWorkspace runs its design-time builds in an out-of-process BuildHost that ships
// in the package's contentFiles. It does not restore packages and writes nothing for this plugin.
// Workspace failures are collected as diagnosticsBuilder so one bad project does not hide the others.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Loading;

public sealed class SolutionRepositoryLoader : IRepositoryLoader
{
  public const string SolutionPattern = "*.slnx";

  public async Task<RepositoryLoad> LoadAsync(string repositoryRoot, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(repositoryRoot);

    string[] solutionPaths = Directory.GetFiles(repositoryRoot, SolutionPattern, SearchOption.TopDirectoryOnly);
    Array.Sort(solutionPaths, StringComparer.Ordinal);
    if (solutionPaths.Length == 0)
    {
      return RepositoryLoad.FromMessage
      (
        $"No .slnx file at the repository root {repositoryRoot}. This slice maps a repository through the solution at its root."
      );
    }

    string solutionPath = solutionPaths[0];
    ImmutableArray<string>.Builder diagnosticsBuilder = ImmutableArray.CreateBuilder<string>();
    MSBuildWorkspace msBuildWorkspace = MSBuildWorkspace.Create();
    try
    {
      using IDisposable failedHandlerDisposable = msBuildWorkspace.RegisterWorkspaceFailedHandler
      (
        workspaceDiagnosticEventArgs =>
        {
          lock (diagnosticsBuilder)
          {
            diagnosticsBuilder.Add(workspaceDiagnosticEventArgs.Diagnostic.Message);
          }
        }
      );

      Solution solution = await msBuildWorkspace.OpenSolutionAsync(solutionPath, cancellationToken: cancellationToken).ConfigureAwait(false);
      ImmutableArray<string> collected;
      lock (diagnosticsBuilder)
      {
        collected = diagnosticsBuilder.ToImmutable();
      }

      return RepositoryLoad.FromSolution(solution, solutionPath, collected, msBuildWorkspace);
    }
    catch
    {
      msBuildWorkspace.Dispose();
      throw;
    }
  }
}

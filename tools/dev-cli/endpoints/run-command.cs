#region Purpose
// Starts the standalone DevTools host.
#endregion
#region Design
// `dev run` runs `dotnet run --project source/timewarp-dev-tools-host` from the repository root
// through TimeWarp.Amuru and streams that process to the terminal. Git.FindRoot() resolves the
// root, so the command works from any directory inside the repo. The host's launch profile pins
// http://localhost:5290; the command prints that URL before the build starts.
// An optional path names the repository the Repo Explorer maps. A relative path resolves against
// the directory the command was run from; no path maps this repository (Git.FindRoot()). The path
// reaches the host as the environment variable RepoExplorer__RepositoryRoot, which ASP.NET Core
// configuration reads as RepoExplorer:RepositoryRoot. No settings file is written. A path that is
// not a directory fails before the build starts.
// Ctrl+C cancels the command token; Amuru then stops the child. A cancel, or an exit from that
// signal (130, 143), is a stop, not a failure. Same shape as timewarp-ramani's run command.
#endregion

namespace DevCli.Commands;

[NuruRoute("run", Description = "Build and run the standalone DevTools host (http://localhost:5290); the Repo Explorer maps the given repository, or this one")]
[NuruRouteExample("run", Description = "Map this repository")]
[NuruRouteExample("run ../timewarp-nuru", Description = "Map another repository")]
public sealed class RunCommand : ICommand<Unit>
{
  internal const string HostUrl = "http://localhost:5290";

  internal const string RepositoryRootVariable = "RepoExplorer__RepositoryRoot";

  [Parameter(Description = "Repository root the Repo Explorer maps (absolute, or relative to the current directory). Default: this repository")]
  public string? Path { get; set; }

  internal sealed class Handler : IRequestHandler<RunCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public async ValueTask<Unit> Handle(RunCommand command, CancellationToken cancellationToken)
    {
      string? root = Git.FindRoot();
      if (root is null)
      {
        Terminal.WriteErrorLine("Error: could not find repository root.");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      string project = System.IO.Path.Combine("source", "timewarp-dev-tools-host");
      if (!Directory.Exists(System.IO.Path.Combine(root, project)))
      {
        Terminal.WriteErrorLine($"Error: host project not found: {System.IO.Path.Combine(root, project)}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      string repository = string.IsNullOrWhiteSpace(command.Path)
        ? root
        : System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(command.Path));
      if (!Directory.Exists(repository))
      {
        Terminal.WriteErrorLine($"Error: repository path not found: {repository}");
        Environment.ExitCode = 1;
        return Unit.Value;
      }

      Terminal.WriteLine($"Running the standalone DevTools host from {root}...");
      Terminal.WriteLine($"DevTools: {HostUrl} (plugins: {HostUrl}/_devtools/plugins). Press Ctrl+C to stop.".Green());
      Terminal.WriteLine($"Repo Explorer: {repository}".Green());

      CommandResult hostCommandResult = DotNet.Run()
        .WithTarget(RunTarget.Project(project))
        .WithWorkingDirectory(root)
        .WithEnvironmentVariable(RepositoryRootVariable, repository)
        .WithNoValidation()
        .Build();

      try
      {
        int exitCode = await hostCommandResult.RunAsync(cancellationToken);
        if (exitCode is 0 or 130 or 143)
        {
          Terminal.WriteLine("DevTools host stopped.");
          return Unit.Value;
        }

        Terminal.WriteErrorLine($"DevTools host exited with code {exitCode}.".Red());
        Environment.ExitCode = exitCode;
        return Unit.Value;
      }
      catch (OperationCanceledException)
      {
        Terminal.WriteLine("DevTools host stopped.");
        return Unit.Value;
      }
    }
  }
}

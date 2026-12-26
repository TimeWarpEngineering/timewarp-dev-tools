#!/usr/bin/env -S dotnet --
#:package TimeWarp.Jaribu
#:package Shouldly
#:project $(SourceDirectory)timewarp-dev-tools-repo-explorer/timewarp-dev-tools-repo-explorer.csproj
#:property PublishAot=false

#region Purpose
// The Repo Explorer's browse control lists folders only, marks the ones with a .slnx at their root,
// and turns a folder it cannot list into a message.
#endregion

#region Design
// Reads the fixture folders under tests/fixtures/repo-explorer: sample-repository has a .slnx,
// browse/without-solution has none, browse/.hidden-folder is hidden, and browse/readme.md is a file.
// The Unix permission test probes for actual denial because privileged users may still list the folder.
#endregion

#if !JARIBU_MULTI
return await RunAllTests();
#endif

namespace FolderBrowser_
{
  using TimeWarp.DevTools.RepoExplorer.Browsing;

  [TestTag("RepoExplorer")]
  public class List_Given_
  {
    [ModuleInitializer]
    internal static void Register() => RegisterTests<List_Given_>();

    public static async Task FixturesFolder_Should_ListFoldersAndMarkTheSolution()
    {
      string fixturesRoot = FixturesRoot();

      FolderListing folderListing = FolderBrowser.List(fixturesRoot);

      folderListing.Message.ShouldBeNull();
      folderListing.FolderPath.ShouldBe(fixturesRoot);
      folderListing.ParentPath.ShouldBe(Path.GetDirectoryName(fixturesRoot));
      folderListing.HasSolution.ShouldBeFalse();
      folderListing.Folders.Select(folderEntry => folderEntry.Name).ShouldBe(["browse", "sample-repository"]);
      folderListing.Folders.Single(folderEntry => folderEntry.Name == "sample-repository").HasSolution.ShouldBeTrue();
      folderListing.Folders.Single(folderEntry => folderEntry.Name == "browse").HasSolution.ShouldBeFalse();
      folderListing.Folders.Single(folderEntry => folderEntry.Name == "browse").FullPath.ShouldBe(Path.Combine(fixturesRoot, "browse"));
      await Task.CompletedTask;
    }

    public static async Task BrowseFolder_Should_SkipFilesAndHiddenFolders()
    {
      FolderListing folderListing = FolderBrowser.List(Path.Combine(FixturesRoot(), "browse"));

      folderListing.Message.ShouldBeNull();
      folderListing.Folders.Select(folderEntry => folderEntry.Name).ShouldBe(["without-solution"]);
      await Task.CompletedTask;
    }

    public static async Task SolutionFolder_Should_BeMarkedWhenListed()
    {
      FolderListing folderListing = FolderBrowser.List(Path.Combine(FixturesRoot(), "sample-repository") + Path.DirectorySeparatorChar);

      folderListing.FolderPath.ShouldBe(Path.Combine(FixturesRoot(), "sample-repository"));
      folderListing.HasSolution.ShouldBeTrue();
      folderListing.Folders.Select(folderEntry => folderEntry.Name).ShouldContain("source");
      await Task.CompletedTask;
    }

    public static async Task UnreadableFolder_Should_BeAMessage()
    {
      if (OperatingSystem.IsWindows()) return;

      DirectoryInfo directoryInfo = Directory.CreateTempSubdirectory();
      try
      {
        File.SetUnixFileMode(directoryInfo.FullName, UnixFileMode.UserExecute);
        try
        {
          Directory.GetDirectories(directoryInfo.FullName);
          return;
        }
        catch (UnauthorizedAccessException)
        {
          FolderListing folderListing = FolderBrowser.List(directoryInfo.FullName);

          folderListing.Message.ShouldNotBeNull();
          folderListing.Message.ShouldContain("cannot be read");
          folderListing.Folders.ShouldBeEmpty();
          folderListing.ParentPath.ShouldBe(directoryInfo.Parent?.FullName);
        }
      }
      finally
      {
        directoryInfo.Delete();
      }

      await Task.CompletedTask;
    }

    public static async Task MissingFolder_Should_BeAMessage()
    {
      string missing = Path.Combine(Path.GetTempPath(), "folder-browser-missing-" + Guid.NewGuid().ToString("N"));

      FolderListing folderListing = FolderBrowser.List(missing);

      folderListing.Message.ShouldNotBeNull();
      folderListing.Message.ShouldContain("does not exist");
      folderListing.Folders.ShouldBeEmpty();
      folderListing.ParentPath.ShouldBe(Path.TrimEndingDirectorySeparator(Path.GetTempPath()));
      await Task.CompletedTask;
    }

    public static async Task StartFolder_Should_BeTheNearestExistingFolder()
    {
      string fixturesRoot = FixturesRoot();

      FolderBrowser.StartFolder(fixturesRoot).ShouldBe(fixturesRoot);
      FolderBrowser.StartFolder(Path.Combine(fixturesRoot, "no-such-folder", "deeper")).ShouldBe(fixturesRoot);
      FolderBrowser.StartFolder(null).ShouldBe(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
      FolderBrowser.StartFolder("~").ShouldBe(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
      await Task.CompletedTask;
    }

    private static string FixturesRoot([CallerFilePath] string callerPath = "")
    {
      DirectoryInfo? directoryInfo = new FileInfo(callerPath).Directory;
      while (directoryInfo is not null && !File.Exists(Path.Combine(directoryInfo.FullName, "timewarp-dev-tools.slnx")))
      {
        directoryInfo = directoryInfo.Parent;
      }

      string root = directoryInfo?.FullName ?? throw new InvalidOperationException($"No timewarp-dev-tools.slnx above {callerPath}.");
      return Path.Combine(root, "tests", "fixtures", "repo-explorer");
    }
  }
}

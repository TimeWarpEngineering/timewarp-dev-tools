#region Purpose
// Decides which projects are test projects (task 018, decision D4), so the page can hide them.
#endregion

#region Design
// Two halves. The reference half: the project's evaluated references include a test framework
// package (Microsoft.NET.Test.Sdk, TimeWarp.Jaribu, xunit, NUnit or MSTest). The path half: the
// project file sits under a tests folder (the relative path starts with tests/ or holds /tests/, the
// Diagrams page's test-model rule) or the project name ends with -tests. A project is a test project
// when the reference half says so; when it references none of those packages, the path half decides.
// So IsTestProject is either half, and Disagrees marks a project the halves classify differently,
// which is how D4 gets measured.
// Roslyn's Project has no package references, only the metadata references the design-time build
// resolved. A package reference resolves to files in the NuGet packages folder, laid out
// {id}/{version}/lib|ref/{tfm}/{file}, so the folder two above lib or ref is the package id.
// ScanProjectAsync reads those references from the project selected for the map.
// Microsoft.NET.Test.Sdk ships no assembly of its own: a project
// that references it compiles against Microsoft.TestPlatform.TestHost, so that package folder
// stands for it. A package whose id is a framework id or starts with it plus a dot belongs to that
// framework (xunit.core, MSTest.TestFramework, TimeWarp.Jaribu.TestingPlatform).
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Map;

public static class TestProjectRule
{
  public const string TestSdk = "Microsoft.NET.Test.Sdk";

  public const string TestHostPackageId = "microsoft.testplatform.testhost";

  public static ImmutableArray<string> Frameworks { get; } = [TestSdk, "TimeWarp.Jaribu", "xunit", "NUnit", "MSTest"];

  public static ImmutableArray<string> FrameworksOf(IEnumerable<string> referencePaths)
  {
    ArgumentNullException.ThrowIfNull(referencePaths);
    HashSet<string> found = new(StringComparer.Ordinal);
    foreach (string referencePath in referencePaths)
    {
      if (PackageIdOf(referencePath) is string packageId && FrameworkOf(packageId) is string framework)
      {
        found.Add(framework);
      }
    }

    return [.. Frameworks.Where(found.Contains)];
  }

  public static string? PackageIdOf(string referencePath)
  {
    ArgumentNullException.ThrowIfNull(referencePath);
    string[] segments = referencePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
    for (int index = segments.Length - 2; index >= 2; index--)
    {
      if (segments[index] is "lib" or "ref")
      {
        return segments[index - 2];
      }
    }

    return null;
  }

  public static string? FrameworkOf(string packageId)
  {
    ArgumentNullException.ThrowIfNull(packageId);
    if (string.Equals(packageId, TestHostPackageId, StringComparison.OrdinalIgnoreCase))
    {
      return TestSdk;
    }

    return Frameworks.FirstOrDefault
    (
      framework => string.Equals(packageId, framework, StringComparison.OrdinalIgnoreCase)
        || packageId.StartsWith(framework + ".", StringComparison.OrdinalIgnoreCase)
    );
  }

  public static bool IsTestPath(string relativePath, string projectName)
  {
    ArgumentNullException.ThrowIfNull(relativePath);
    ArgumentNullException.ThrowIfNull(projectName);
    return IsInTestsFolder(relativePath) || projectName.EndsWith("-tests", StringComparison.OrdinalIgnoreCase);
  }

  public static bool IsInTestsFolder(string? relativePath)
  {
    string path = (relativePath ?? "").Replace('\\', '/');
    return path.StartsWith("tests/", StringComparison.OrdinalIgnoreCase)
      || path.Contains("/tests/", StringComparison.OrdinalIgnoreCase);
  }

  public static TestProjectVerdict Classify(string relativePath, string projectName, ImmutableArray<string> frameworks) =>
    new(frameworks, IsTestPath(relativePath, projectName));
}

public sealed record TestProjectVerdict(ImmutableArray<string> Frameworks, bool ByPath)
{
  public bool ByReference => !Frameworks.IsDefaultOrEmpty;

  public bool IsTestProject => ByReference || ByPath;

  public bool Disagrees => ByReference != ByPath;

  public string Reason =>
    ByReference ? "references " + string.Join(", ", Frameworks)
    : ByPath ? "path or name rule (no test framework reference)"
    : "not a test project";
}

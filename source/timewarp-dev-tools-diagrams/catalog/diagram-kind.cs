#region Purpose
// The kinds of diagram the sidebar groups by, in the order it shows them.
#endregion

#region Design
// ObservedPackage comes from Muundo for any .slnx. The rest are Ramani UML models read from C#.
// StateMachine and ClassModel have readers today. UseCase, Interaction, ObjectModel and
// DeclaredPackage are listed so a reader for each (Ramani task 048) plugs in with no catalog or page
// change: a kind with no entries is simply not shown. Title is the sidebar heading.
#endregion

namespace TimeWarp.DevTools.Diagrams.Catalog;

public enum DiagramKind
{
  ObservedPackage,
  StateMachine,
  ClassModel,
  UseCase,
  Interaction,
  ObjectModel,
  DeclaredPackage,
}

public static class DiagramKinds
{
  public static string Title(DiagramKind diagramKind) => diagramKind switch
  {
    DiagramKind.ObservedPackage => "Observed Package Diagram",
    DiagramKind.StateMachine => "State Machines",
    DiagramKind.ClassModel => "Class Models",
    DiagramKind.UseCase => "Use Cases",
    DiagramKind.Interaction => "Interactions",
    DiagramKind.ObjectModel => "Object Models",
    DiagramKind.DeclaredPackage => "Declared Packages",
    _ => diagramKind.ToString(),
  };

  public static string Slug(DiagramKind diagramKind) => diagramKind switch
  {
    DiagramKind.ObservedPackage => "observed-package",
    DiagramKind.StateMachine => "state-machine",
    DiagramKind.ClassModel => "class-model",
    DiagramKind.UseCase => "use-case",
    DiagramKind.Interaction => "interaction",
    DiagramKind.ObjectModel => "object-model",
    DiagramKind.DeclaredPackage => "declared-package",
    _ => diagramKind.ToString().ToLowerInvariant(),
  };

  public static bool IsRamani(DiagramKind diagramKind) => diagramKind != DiagramKind.ObservedPackage;
}

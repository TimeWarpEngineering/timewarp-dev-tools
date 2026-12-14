#region Purpose
// A Ramani state machine as read from syntax: states, pseudostates and transitions, with lines.
#endregion

#region Design
// Names, not types: a state is its enum member name, a trigger is its signal type's short name, and
// a guard or behavior is its source text. That is all a drawing needs and it never runs the code.
// A composite state owns its Children and its own Initial. Compartment holds the lines drawn in a
// state (entry, exit, do, refusals, deferrals, internal transitions, invariants).
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading.StateMachines;

public sealed class StateMachineModel(string name, int line)
{
  public string Name { get; } = name;

  public int Line { get; } = line;

  public string? Initial { get; set; }

  public int InitialLine { get; set; }

  public List<MachineState> States { get; } = [];

  public List<MachinePseudostate> Pseudostates { get; } = [];

  public List<MachineTransition> Transitions { get; } = [];

  public List<string> Notes { get; } = [];

  public IEnumerable<MachineState> AllStates() => States.SelectMany(machineState => machineState.SelfAndDescendants());
}

public sealed class MachineState(string name, int line, MachineState? parentMachineState)
{
  public string Name { get; } = name;

  public int Line { get; } = line;

  public MachineState? ParentMachineState { get; } = parentMachineState;

  public List<MachineState> Children { get; } = [];

  public string? Initial { get; set; }

  public int InitialLine { get; set; }

  public bool IsFinal { get; set; }

  public List<string> Compartment { get; } = [];

  public IEnumerable<MachineState> SelfAndDescendants() => [this, .. Children.SelectMany(child => child.SelfAndDescendants())];
}

public sealed class MachinePseudostate(string name, string pseudostateKind, int line)
{
  public string Name { get; } = name;

  public string PseudostateKind { get; } = pseudostateKind;

  public int Line { get; } = line;

  public List<MachineTransition> Branches { get; } = [];
}

public sealed class MachineTransition(string source, string trigger, int line)
{
  public string Source { get; } = source;

  public string Trigger { get; } = trigger;

  public int Line { get; } = line;

  public string? Target { get; set; }

  public string? Guard { get; set; }

  public string? Effect { get; set; }

  public bool IsInternal { get; set; }

  public bool IsHistory { get; set; }

  public string Label()
  {
    StringBuilder labelStringBuilder = new(Trigger);
    if (Guard is not null)
    {
      labelStringBuilder.Append(labelStringBuilder.Length > 0 ? " " : "").Append('[').Append(Guard).Append(']');
    }

    if (Effect is not null)
    {
      labelStringBuilder.Append(" / ").Append(Effect);
    }

    return labelStringBuilder.ToString().Trim();
  }
}

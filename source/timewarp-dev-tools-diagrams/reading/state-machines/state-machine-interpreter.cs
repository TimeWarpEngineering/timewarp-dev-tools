#region Purpose
// Interprets one `Machine.Named<S, C>(name)...Build()` chain into a StateMachineModel.
#endregion

#region Design
// A walk over the flattened chain with one method per builder (machine, state, transition,
// pseudostate), mirroring Ramani's fluent API: a fluent `.State(x)` runs until its `.Done()`, a
// `.On<T>()` until its `.Done()`, and a configure lambda (`State(x, s => ...)`) is the chains of its
// body. A call the reader does not know is a warning and is skipped, so a newer Ramani call never
// stops the drawing. After the walk Validate reports what Ramani would refuse at Build: no
// initial state, a duplicate state, and a transition or initial whose target is not declared.
// Those are errors, so the catalog keeps the last good drawing.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading.StateMachines;

public sealed class StateMachineInterpreter
{
  private readonly SourceFile SourceFile;
  private readonly List<DiagramDiagnostic> Diagnostics = [];
  private readonly StateMachineModel StateMachineModel;

  private StateMachineInterpreter(SourceFile sourceFile, StateMachineModel stateMachineModel)
  {
    SourceFile = sourceFile;
    StateMachineModel = stateMachineModel;
  }

  public static (StateMachineModel? StateMachineModel, ImmutableArray<DiagramDiagnostic> Diagnostics) Interpret(SourceFile sourceFile, ImmutableArray<ChainCall> chainCalls)
  {
    ArgumentNullException.ThrowIfNull(sourceFile);
    ChainCall namedChainCall = chainCalls[0];
    string? name = ChainSyntax.ConstantString(namedChainCall.Argument(0, "name"));
    if (name is null)
    {
      return (null, [DiagramDiagnostic.Error("The machine name is not a constant string, so it cannot be read without running the code.", sourceFile.RelativePath, namedChainCall.Line)]);
    }

    StateMachineInterpreter stateMachineInterpreter = new(sourceFile, new StateMachineModel(name, namedChainCall.Line));
    int index = 1;
    stateMachineInterpreter.MachineLevel(chainCalls, ref index);
    stateMachineInterpreter.Validate();
    return (stateMachineInterpreter.StateMachineModel, [.. stateMachineInterpreter.Diagnostics]);
  }

  private void MachineLevel(ImmutableArray<ChainCall> chainCalls, ref int index)
  {
    while (index < chainCalls.Length)
    {
      ChainCall chainCall = chainCalls[index++];
      switch (chainCall.Name)
      {
        case "Initial":
          StateMachineModel.Initial = StateId(chainCall, 0);
          StateMachineModel.InitialLine = chainCall.Line;
          break;
        case "State":
        case "Submachine":
          MachineState? machineState = AddState(chainCall, null, StateMachineModel.States);
          if (machineState is not null && chainCall.Name == "Submachine")
          {
            machineState.Compartment.Add($"«submachine» {chainCall.TypeArgumentText(0)}");
          }

          if (ChainSyntax.Lambda(chainCall.Argument(1, "configure")) is LambdaExpressionSyntax lambdaExpressionSyntax)
          {
            StateLambda(lambdaExpressionSyntax, machineState);
          }
          else
          {
            StateLevel(chainCalls, ref index, machineState, fluent: true);
          }

          break;
        case "Final":
          if (AddState(chainCall, null, StateMachineModel.States) is MachineState finalMachineState)
          {
            finalMachineState.IsFinal = true;
          }

          break;
        case "Choice":
        case "Junction":
          string pseudostateName = ChainSyntax.ConstantString(chainCall.Argument(0, "name")) ?? NotConstant(chainCall, "pseudostate name");
          MachinePseudostate machinePseudostate = new(pseudostateName, chainCall.Name == "Choice" ? "choice" : "junction", chainCall.Line);
          StateMachineModel.Pseudostates.Add(machinePseudostate);
          PseudostateLevel(chainCalls, ref index, machinePseudostate);
          break;
        case "EntryPoint":
          string entryName = ChainSyntax.ConstantString(chainCall.Argument(0, "name")) ?? NotConstant(chainCall, "entry point name");
          MachinePseudostate entryMachinePseudostate = new(entryName, "entryPoint", chainCall.Line);
          entryMachinePseudostate.Branches.Add(new MachineTransition(entryName, "", chainCall.Line) { Target = StateId(chainCall, 1, "to") });
          StateMachineModel.Pseudostates.Add(entryMachinePseudostate);
          break;
        case "ExitPoint":
          string exitName = ChainSyntax.ConstantString(chainCall.Argument(0, "name")) ?? NotConstant(chainCall, "exit point name");
          StateMachineModel.Pseudostates.Add(new MachinePseudostate(exitName, "exitPoint", chainCall.Line));
          break;
        case "RefuseOthers":
          StateMachineModel.Notes.Add("«machine» others / refuse");
          break;
        case "Exhaustive":
        case "Signals":
          break;
        case "Build":
          return;
        default:
          Unknown(chainCall);
          break;
      }
    }
  }

  private void StateLambda(LambdaExpressionSyntax lambdaExpressionSyntax, MachineState? machineState)
  {
    foreach (ImmutableArray<ChainCall> chainCalls in ChainSyntax.LambdaChains(lambdaExpressionSyntax))
    {
      int index = 0;
      StateLevel(chainCalls, ref index, machineState, fluent: false);
    }
  }

  private void StateLevel(ImmutableArray<ChainCall> chainCalls, ref int index, MachineState? machineState, bool fluent)
  {
    string source = machineState?.Name ?? "?";
    while (index < chainCalls.Length)
    {
      ChainCall chainCall = chainCalls[index++];
      switch (chainCall.Name)
      {
        case "Done":
          if (fluent)
          {
            return;
          }

          break;
        case "On":
        case "OnFault":
        case "OnViolation":
        case "OnCompletion":
          string trigger = chainCall.Name switch
          {
            "On" => chainCall.TypeArgumentText(0),
            "OnFault" => chainCall.TypeArguments.Length > 0 ? $"fault {chainCall.TypeArgumentText(0)}" : "fault",
            "OnViolation" => "violation",
            _ => "",
          };
          MachineTransition machineTransition = new(source, trigger, chainCall.Line);
          TransitionLevel(chainCalls, ref index, machineTransition);
          if (machineTransition.IsInternal)
          {
            machineState?.Compartment.Add(machineTransition.Label());
          }
          else
          {
            StateMachineModel.Transitions.Add(machineTransition);
          }

          break;
        case "Entry":
        case "Exit":
          machineState?.Compartment.Add($"{chainCall.Name.ToLowerInvariant()} / {ChainSyntax.Describe(chainCall.Argument(0, "behavior"))}");
          break;
        case "Do":
          machineState?.Compartment.Add($"do / {ChainSyntax.Describe(chainCall.Argument(0, "activity"))}");
          break;
        case "Refuse":
          machineState?.Compartment.Add($"{chainCall.TypeArgumentText(0)} / refuse");
          break;
        case "RefuseOthers":
          machineState?.Compartment.Add("others / refuse");
          break;
        case "Defer":
          machineState?.Compartment.Add($"{chainCall.TypeArgumentText(0)} / defer");
          break;
        case "Invariant":
          machineState?.Compartment.Add($"inv {ChainSyntax.ConstantString(chainCall.Argument(1, "name")) ?? ChainSyntax.Describe(chainCall.Argument(0, "condition"))}");
          break;
        case "History":
          machineState?.Compartment.Add(ChainSyntax.Describe(chainCall.Argument(0, "historyKind")).Contains("Deep", StringComparison.Ordinal) ? "H*" : "H");
          break;
        case "Initial":
          if (machineState is not null)
          {
            machineState.Initial = StateId(chainCall, 0);
            machineState.InitialLine = chainCall.Line;
          }

          break;
        case "State":
        case "Submachine":
          MachineState? childMachineState = machineState is null ? null : AddState(chainCall, machineState, machineState.Children);
          if (ChainSyntax.Lambda(chainCall.Argument(1, "configure")) is LambdaExpressionSyntax lambdaExpressionSyntax)
          {
            StateLambda(lambdaExpressionSyntax, childMachineState);
          }

          break;
        case "Final":
          if (machineState is not null && AddState(chainCall, machineState, machineState.Children) is MachineState finalMachineState)
          {
            finalMachineState.IsFinal = true;
          }

          break;
        case "Region":
          if (ChainSyntax.Lambda(chainCall.Argument(1, "configure")) is LambdaExpressionSyntax regionLambdaExpressionSyntax)
          {
            StateLambda(regionLambdaExpressionSyntax, machineState);
          }

          break;
        case "ViaEntry":
        case "ViaExit":
          break;
        default:
          Unknown(chainCall);
          break;
      }
    }
  }

  private void TransitionLevel(ImmutableArray<ChainCall> chainCalls, ref int index, MachineTransition machineTransition)
  {
    while (index < chainCalls.Length)
    {
      ChainCall chainCall = chainCalls[index++];
      switch (chainCall.Name)
      {
        case "GoTo":
        case "GoToLocal":
          machineTransition.Target = StateId(chainCall, 0);
          break;
        case "GoToHistory":
          machineTransition.Target = StateId(chainCall, 0);
          machineTransition.IsHistory = true;
          break;
        case "GoToChoice":
        case "GoToJunction":
        case "ExitVia":
          machineTransition.Target = ChainSyntax.ConstantString(chainCall.Argument(0)) ?? NotConstant(chainCall, "pseudostate name");
          break;
        case "Internal":
          machineTransition.IsInternal = true;
          break;
        case "When":
          machineTransition.Guard = ChainSyntax.Describe(chainCall.Argument(0, "guard"));
          break;
        case "Else":
          machineTransition.Guard = "else";
          break;
        case "Effect":
          machineTransition.Effect = ChainSyntax.Describe(chainCall.Argument(0, "behavior"));
          break;
        case "Done":
          return;
        default:
          Unknown(chainCall);
          break;
      }
    }
  }

  private void PseudostateLevel(ImmutableArray<ChainCall> chainCalls, ref int index, MachinePseudostate machinePseudostate)
  {
    while (index < chainCalls.Length)
    {
      ChainCall chainCall = chainCalls[index++];
      switch (chainCall.Name)
      {
        case "When":
          machinePseudostate.Branches.Add(new MachineTransition(machinePseudostate.Name, "", chainCall.Line)
          {
            Guard = ChainSyntax.Describe(chainCall.Argument(0, "guard")),
            Target = StateId(chainCall, 1, "target"),
          });
          break;
        case "Else":
          machinePseudostate.Branches.Add(new MachineTransition(machinePseudostate.Name, "", chainCall.Line)
          {
            Guard = "else",
            Target = StateId(chainCall, 0, "target"),
          });
          break;
        case "Done":
          return;
        default:
          Unknown(chainCall);
          break;
      }
    }
  }

  private MachineState? AddState(ChainCall chainCall, MachineState? parentMachineState, List<MachineState> siblings)
  {
    string? id = StateId(chainCall, 0, "id");
    if (id is null)
    {
      return null;
    }

    MachineState machineState = new(id, chainCall.Line, parentMachineState);
    siblings.Add(machineState);
    return machineState;
  }

  private string? StateId(ChainCall chainCall, int position, params string[] names)
  {
    string? id = ChainSyntax.MemberName(chainCall.Argument(position, names.Length == 0 ? ["target", "id"] : names));
    if (id is null)
    {
      Diagnostics.Add(DiagramDiagnostic.Error($"{chainCall.Name}: the state is not an enum member or a constant, so it cannot be read without running the code.", SourceFile.RelativePath, chainCall.Line));
    }

    return id;
  }

  private string NotConstant(ChainCall chainCall, string what)
  {
    Diagnostics.Add(DiagramDiagnostic.Error($"{chainCall.Name}: the {what} is not a constant string.", SourceFile.RelativePath, chainCall.Line));
    return "?";
  }

  private void Unknown(ChainCall chainCall) =>
    Diagnostics.Add(DiagramDiagnostic.Warning($"{chainCall.Name}(...) is not read by the diagram reader and is not drawn.", SourceFile.RelativePath, chainCall.Line));

  private void Validate()
  {
    string relativePath = SourceFile.RelativePath;
    MachineState[] allMachineStates = [.. StateMachineModel.AllStates()];
    HashSet<string> declared = new(StringComparer.Ordinal);
    foreach (MachineState machineState in allMachineStates)
    {
      if (!declared.Add(machineState.Name))
      {
        Diagnostics.Add(DiagramDiagnostic.Error($"State {machineState.Name} is declared more than once.", relativePath, machineState.Line));
      }
    }

    HashSet<string> targets = new(declared, StringComparer.Ordinal);
    foreach (MachinePseudostate machinePseudostate in StateMachineModel.Pseudostates)
    {
      targets.Add(machinePseudostate.Name);
    }

    if (StateMachineModel.Initial is null)
    {
      Diagnostics.Add(DiagramDiagnostic.Error($"Machine {StateMachineModel.Name} has no Initial(...) state.", relativePath, StateMachineModel.Line));
    }
    else if (!declared.Contains(StateMachineModel.Initial))
    {
      Diagnostics.Add(DiagramDiagnostic.Error($"Initial({StateMachineModel.Initial}) names a state the machine does not declare.", relativePath, StateMachineModel.InitialLine));
    }

    foreach (MachineState machineState in allMachineStates)
    {
      if (machineState.Initial is string initial && !machineState.Children.Any(child => child.Name == initial))
      {
        Diagnostics.Add(DiagramDiagnostic.Error($"Initial({initial}) in {machineState.Name} names a state {machineState.Name} does not contain.", relativePath, machineState.InitialLine));
      }
    }

    IEnumerable<MachineTransition> edges = StateMachineModel.Transitions.Concat(StateMachineModel.Pseudostates.SelectMany(machinePseudostate => machinePseudostate.Branches));
    foreach (MachineTransition machineTransition in edges)
    {
      if (machineTransition.Target is null)
      {
        if (!machineTransition.IsInternal)
        {
          Diagnostics.Add(DiagramDiagnostic.Error($"The transition from {machineTransition.Source} on {DisplayTrigger(machineTransition)} has no target.", relativePath, machineTransition.Line));
        }
      }
      else if (!targets.Contains(machineTransition.Target))
      {
        Diagnostics.Add(DiagramDiagnostic.Error($"The transition from {machineTransition.Source} on {DisplayTrigger(machineTransition)} goes to {machineTransition.Target}, which the machine does not declare.", relativePath, machineTransition.Line));
      }
    }
  }

  private static string DisplayTrigger(MachineTransition machineTransition) => machineTransition.Trigger.Length == 0 ? "completion" : machineTransition.Trigger;
}

#region Purpose
// Turns a StateMachineModel into Pele state statements and into Mermaid stateDiagram-v2 text.
#endregion

#region Design
// The statements have the shape TimeWarp.Ramani.Pele's StatementWriter emits for a built machine
// (`[*] --> initial`, a declared state per vertex, compartment lines, composite docs, then the
// edges with `Trigger [guard] / effect` labels), so a statically read machine looks like the one
// Ramani draws at run time. RamaniStateDiagram.ToStateDb needs a built StateMachineDefinition,
// which needs the target's enum types loaded, so this writer fills the StateDb itself.
// Ids are the state names when they are plain identifiers and not Mermaid keywords; any other name
// (and every pseudostate) gets a sanitized fresh id. The Pele data-id of a drawn state is its id, so
// Elements maps each id to the state's click-to-copy reference.
// Text uses Ramani's entity encoding for labels. Mermaid escapes nothing beyond `:` in labels,
// which is enough for a copy that pastes into a Mermaid block.
#endregion

namespace TimeWarp.DevTools.Diagrams.Reading.StateMachines;

public sealed class StateMachineDrawing
{
  private static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
  {
    "accDescr", "accTitle", "as", "call", "callback", "choice", "class", "classDef", "click", "concurrent", "default",
    "direction", "end", "fork", "hide", "hide_empty", "href", "join", "left", "link", "note", "of", "over", "right",
    "root", "scale", "state", "style",
  };

  private readonly StateMachineModel StateMachineModel;
  private readonly Dictionary<string, string> Ids = new(StringComparer.Ordinal);
  private readonly HashSet<string> Used = new(StringComparer.Ordinal);

  public StateMachineDrawing(StateMachineModel stateMachineModel)
  {
    StateMachineModel = stateMachineModel ?? throw new ArgumentNullException(nameof(stateMachineModel));
    foreach (MachineState machineState in stateMachineModel.AllStates())
    {
      if (IsSafe(machineState.Name) && Used.Add(machineState.Name))
      {
        Ids[machineState.Name] = machineState.Name;
      }
    }

    foreach (MachineState machineState in stateMachineModel.AllStates())
    {
      if (!Ids.ContainsKey(machineState.Name))
      {
        Ids[machineState.Name] = Fresh(machineState.Name);
      }
    }

    foreach (MachinePseudostate machinePseudostate in stateMachineModel.Pseudostates)
    {
      Ids.TryAdd(machinePseudostate.Name, Fresh(machinePseudostate.Name));
    }
  }

  public string IdOf(string name) => Ids.TryGetValue(name, out string? id) ? id : name;

  public RenderResult Render()
  {
    StateDb stateDb = new();
    stateDb.SetRootDoc(Statements());
    stateDb.Title = Text(StateMachineModel.Name);
    return PeleRenderer.RenderState(stateDb, new RenderOptions { FontFamily = TimeWarp.Ramani.Pele.RamaniStateDiagram.FontFamily });
  }

  public List<Stmt> Statements()
  {
    List<Stmt> doc = [];
    if (StateMachineModel.Initial is string initial)
    {
      doc.Add(Relation("[*]", IdOf(initial), null));
    }

    foreach (MachineState machineState in StateMachineModel.States)
    {
      WriteState(doc, machineState);
    }

    if (StateMachineModel.Notes.Count > 0 && StateMachineModel.Initial is string noteTarget)
    {
      doc.Add(new StateStmt(IdOf(noteTarget)) { StateNote = new StateNote(Text(string.Join("\n", StateMachineModel.Notes)), "left of") });
    }

    foreach (MachinePseudostate machinePseudostate in StateMachineModel.Pseudostates)
    {
      string id = IdOf(machinePseudostate.Name);
      if (machinePseudostate.PseudostateKind == "choice")
      {
        doc.Add(new StateStmt(id) { Type = "choice" });
      }
      else
      {
        doc.Add(Declared(id, machinePseudostate.Name));
        doc.Add(Line(id, $"«{machinePseudostate.PseudostateKind}»"));
      }
    }

    foreach (MachineTransition machineTransition in StateMachineModel.Transitions)
    {
      if (machineTransition.Target is string target)
      {
        doc.Add(Relation(IdOf(machineTransition.Source), IdOf(target), Text(machineTransition.Label())));
      }
    }

    foreach (MachinePseudostate machinePseudostate in StateMachineModel.Pseudostates)
    {
      foreach (MachineTransition branchMachineTransition in machinePseudostate.Branches)
      {
        if (branchMachineTransition.Target is string target)
        {
          doc.Add(Relation(IdOf(machinePseudostate.Name), IdOf(target), branchMachineTransition.Guard is null ? null : Text($"[{branchMachineTransition.Guard}]")));
        }
      }
    }

    foreach (MachineState machineState in StateMachineModel.AllStates().Where(machineState => machineState.IsFinal))
    {
      doc.Add(Relation(IdOf(machineState.Name), "[*]", null));
    }

    return doc;
  }

  public string Mermaid()
  {
    StringBuilder mermaidStringBuilder = new();
    mermaidStringBuilder.Append("---\ntitle: ").Append(StateMachineModel.Name).Append("\n---\nstateDiagram-v2\n");
    if (StateMachineModel.Initial is string initial)
    {
      mermaidStringBuilder.Append("  [*] --> ").Append(IdOf(initial)).Append('\n');
    }

    foreach (MachineState machineState in StateMachineModel.States)
    {
      WriteMermaidState(mermaidStringBuilder, machineState, "  ");
    }

    foreach (MachinePseudostate machinePseudostate in StateMachineModel.Pseudostates)
    {
      string kind = machinePseudostate.PseudostateKind == "choice" ? "choice" : machinePseudostate.PseudostateKind == "junction" ? "choice" : "fork";
      mermaidStringBuilder.Append("  state ").Append(IdOf(machinePseudostate.Name)).Append(" <<").Append(kind).Append(">>\n");
    }

    foreach (MachineTransition machineTransition in StateMachineModel.Transitions)
    {
      if (machineTransition.Target is string target)
      {
        AppendMermaidEdge(mermaidStringBuilder, IdOf(machineTransition.Source), IdOf(target), machineTransition.Label());
      }
    }

    foreach (MachinePseudostate machinePseudostate in StateMachineModel.Pseudostates)
    {
      foreach (MachineTransition branchMachineTransition in machinePseudostate.Branches)
      {
        if (branchMachineTransition.Target is string target)
        {
          AppendMermaidEdge(mermaidStringBuilder, IdOf(machinePseudostate.Name), IdOf(target), branchMachineTransition.Guard is null ? "" : $"[{branchMachineTransition.Guard}]");
        }
      }
    }

    foreach (MachineState machineState in StateMachineModel.AllStates().Where(machineState => machineState.IsFinal))
    {
      mermaidStringBuilder.Append("  ").Append(IdOf(machineState.Name)).Append(" --> [*]\n");
    }

    return mermaidStringBuilder.ToString();
  }

  public static string Text(string text)
  {
    ArgumentNullException.ThrowIfNull(text);
    StringBuilder escapedStringBuilder = new(text.Length);
    foreach (char c in text.Trim())
    {
      escapedStringBuilder.Append
      (
        c switch
        {
          '&' => "&amp;",
          '<' => "&lt;",
          '>' => "&gt;",
          '\\' => "&#92;",
          '*' => "&#42;",
          '_' => "&#95;",
          '$' => "&#36;",
          ':' => "&#58;",
          '\n' => "\n",
          _ when char.IsControl(c) => " ",
          _ => c.ToString(),
        }
      );
    }

    return escapedStringBuilder.ToString().Trim();
  }

  private void WriteState(List<Stmt> doc, MachineState machineState)
  {
    string id = IdOf(machineState.Name);
    if (machineState.Children.Count == 0)
    {
      doc.Add(Declared(id, machineState.Name));
      foreach (string line in machineState.Compartment)
      {
        doc.Add(Line(id, Text(line)));
      }

      return;
    }

    StateStmt compositeStateStmt = Declared(id, machineState.Name);
    compositeStateStmt.Doc = [];
    if (machineState.Initial is string initial)
    {
      compositeStateStmt.Doc.Add(Relation("[*]", IdOf(initial), null));
    }

    foreach (MachineState childMachineState in machineState.Children)
    {
      WriteState(compositeStateStmt.Doc, childMachineState);
    }

    doc.Add(compositeStateStmt);
    if (machineState.Compartment.Count > 0)
    {
      doc.Add(new StateStmt(id) { StateNote = new StateNote(Text(string.Join("\n", machineState.Compartment)), "right of") });
    }
  }

  private void WriteMermaidState(StringBuilder mermaidStringBuilder, MachineState machineState, string indent)
  {
    string id = IdOf(machineState.Name);
    if (machineState.Children.Count == 0)
    {
      mermaidStringBuilder.Append(indent).Append("state \"").Append(machineState.Name.Replace("\"", "'", StringComparison.Ordinal)).Append("\" as ").Append(id).Append('\n');
      foreach (string line in machineState.Compartment)
      {
        mermaidStringBuilder.Append(indent).Append(id).Append(" : ").Append(MermaidText(line)).Append('\n');
      }

      return;
    }

    mermaidStringBuilder.Append(indent).Append("state ").Append(id).Append(" {\n");
    if (machineState.Initial is string initial)
    {
      mermaidStringBuilder.Append(indent).Append("  [*] --> ").Append(IdOf(initial)).Append('\n');
    }

    foreach (MachineState childMachineState in machineState.Children)
    {
      WriteMermaidState(mermaidStringBuilder, childMachineState, indent + "  ");
    }

    mermaidStringBuilder.Append(indent).Append("}\n");
    if (machineState.Compartment.Count > 0)
    {
      mermaidStringBuilder.Append(indent).Append("note right of ").Append(id).Append('\n');
      foreach (string line in machineState.Compartment)
      {
        mermaidStringBuilder.Append(indent).Append("  ").Append(line).Append('\n');
      }

      mermaidStringBuilder.Append(indent).Append("end note\n");
    }
  }

  private static void AppendMermaidEdge(StringBuilder mermaidStringBuilder, string from, string to, string label)
  {
    mermaidStringBuilder.Append("  ").Append(from).Append(" --> ").Append(to);
    if (label.Length > 0)
    {
      mermaidStringBuilder.Append(" : ").Append(MermaidText(label));
    }

    mermaidStringBuilder.Append('\n');
  }

  private static string MermaidText(string text) => text.Replace(":", "#58;", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);

  private static StateStmt Declared(string id, string name) => new(id) { Type = "default", StateDescription = Text(name) };

  private static StateStmt Line(string id, string line) => new(id) { Type = "default", StateDescription = line };

  private static RelationStmt Relation(string from, string to, string? label) =>
    new(Named(from), Named(to), string.IsNullOrEmpty(label) ? null : label);

  private static StateStmt Named(string id) => new(id) { Type = "default", StateDescription = "" };

  private string Fresh(string name)
  {
    StringBuilder sanitizedStringBuilder = new();
    foreach (char c in name)
    {
      sanitizedStringBuilder.Append(c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_' ? c : '_');
    }

    string root = sanitizedStringBuilder.Length == 0 || char.IsDigit(sanitizedStringBuilder[0]) ? "v_" + sanitizedStringBuilder : sanitizedStringBuilder.ToString();
    string candidate = root;
    for (int suffix = 2; !IsSafe(candidate) || Used.Contains(candidate); suffix++)
    {
      candidate = $"{root}_{suffix.ToString(CultureInfo.InvariantCulture)}";
    }

    Used.Add(candidate);
    return candidate;
  }

  private static bool IsSafe(string id) =>
    id.Length > 0
    && (char.IsAsciiLetter(id[0]) || id[0] == '_')
    && id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')
    && !Keywords.Contains(id)
    && id is not ("_start" or "_end");
}

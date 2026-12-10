#region Purpose
// Joins the State plugin assembly to the host's ClientPipeline mediator graph.
#endregion

#region Design
// The plugin is a library: it does not reference TimeWarp.Mediator.Generators. The host does, and
// its generated AddGeneratedMediator<ClientPipeline>() registers InspectorState's handlers because
// this assembly opts in with MediatorAssembly. MediatorScope puts those handlers on ClientPipeline.
// This assembly does not reference TimeWarp.State.Telemetry, so inspector actions are not activities.
#endregion

[assembly: MediatorAssembly]
[assembly: MediatorScope(typeof(ClientPipeline))]

namespace TimeWarp.DevTools.State;

public sealed class AssemblyMarker;

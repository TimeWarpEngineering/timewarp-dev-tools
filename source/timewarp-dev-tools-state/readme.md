# TimeWarp.DevTools.State

State inspector plugin for [TimeWarp DevTools](https://github.com/TimeWarpEngineering/timewarp-dev-tools).
It renders the action log, the current state, the diff, and the state manifest, and it accepts
`POST /ingest/spans` and `POST /ingest/manifest`.

The document types and span tag names come from `TimeWarp.State.DevTools.Export`. This package
does not declare a second copy. A missing `SchemaVersion`, and the value 0, mean version 1.
The plugin accepts the Export package's current version and, once that version is greater than 1,
the previous integer. Any other version is HTTP 400. Unknown JSON fields are ignored.

```csharp
webApplicationBuilder.AddTimeWarpDevTools(devtools => devtools.AddState());
```

The host references `TimeWarp.DevTools.Shell`, this package, `TimeWarp.Mediator`, and
`TimeWarp.Mediator.Generators`, and calls `AddGeneratedMediator<ClientPipeline>()`.
Development only. No authentication.

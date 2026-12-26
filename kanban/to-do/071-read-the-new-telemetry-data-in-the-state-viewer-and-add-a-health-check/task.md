# Read the new telemetry data in the State viewer, and add a health check

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- TimeWarpEngineering/timewarp-state#205

This waits for the next release of `TimeWarp.State` with the tasks above in it. Steven decides about releases.

## Checklist

- [ ] **RR-channel-04:** The one-time manifest post can be sent before the inspector is listening, and is then lost.
- [ ] **RR-channel-08:** Constructed: a state is identified on the wire by its short name only.
- [ ] **RR-inspector-06:** The page tells the user to turn on an option that may already be on.
- [ ] **RR-x-01:** Asking the store for a removed state creates it again, and three callers do that by accident.

## What to do

Show the full name, one message per reason, and removed states. Task 045 there covers part of the "no change" message. Add `WithHttpHealthCheck` where the viewer resource is created. That part needs nothing from here and can go first.

## Findings

### RR-channel-04

- **Where:** `hosting/add-timewarp-state-dev-tools.cs:177-190,254`; `export/dev-tools-manifest-publisher.cs:57-89`
- **Final wording:** The manifest is posted once, and is lost if the viewer is running but not yet listening. The race was not observed. The host that does this is `timewarp-architecture`. Fix: An HTTP health check on the viewer resource that host uses, and a short background retry. The two-second limit is intended.

### RR-channel-08

- **Where:** `telemetry/telemetry-behavior.cs:55,115`; `telemetry/initialized-state-snapshot-handler.cs:85,126`;
  `export/inspector-capture.cs:70-85`
- **Final wording:** The wire tag is the short name and the cache uses the full name. Fix: send the full name in its own tag, in one contract step with the viewer in `timewarp-dev-tools`.
- **Fix:** send the full name in its own tag, and delete the filter, `InspectorStateTypeName` and `InspectorTagName`. That changes the wire contract, so the viewer in `timewarp-dev-tools` changes with
  it.

### RR-inspector-06

- **Where:** `components/inspector/DiffPanel.razor:18-21`; `components/inspector/StatePanel.razor:27-30`; `source/timewarp-state-telemetry/state-snapshot-recorder.cs:59-73,108-131`
- **Final wording:** A reset in `timewarp-architecture` sends no snapshot although the option is on. Fix: send the reason with the span. It becomes more common after RR-channel-01.
- **Fix:** send the reason as a span tag and show it. That adds to the wire contract. Make this change together with RR-channel-01.

### RR-x-01

- **Where:** `core/store/store.cs:125-181,210-230`; `core/features/pipeline/state-transaction-behavior.cs:132,141`;
  `telemetry/state-snapshot-recorder.cs:122`; `plus/features/persistence/pipeline/persistent-state-post-processor.cs:84`
- **Final wording:** `GetState` always creates, and `IStore` has no read that does not. Both store operations in the fix match the code. The persistence case was read, not run.
- **Fix:** add two store operations. One finds a state and returns null when there is none. The other replaces the live instance only if it is still the expected one, under the per-type lock. Rollback uses the second. Telemetry and persistence use the first; telemetry
  records a removal, and persistence skips the save.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 3f8af2846.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T19 of the repository review in TimeWarpEngineering/timewarp-state#186. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

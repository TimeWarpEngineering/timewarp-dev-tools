# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 423378f65a609a1118241e2895e3e28e84e63530..910c2226bc13565fb14f3920535232403f7928bc
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings

No findings on this axis.

## Reviewer notes

Reviewed the four version pins, the three migrated call sites (browser-host.cs, run-command.cs, workflow-release-steps.cs), the task spec against the implementer's restatement, and the recorded results. The pins match the task exactly, no stale pins remain, and the package version is unchanged. The source edits are the hand fixes the task allows for CS1061 and CS1503, which had no code fix.

Decompiled Amuru beta.18 and beta.19 to look for behaviour changes that would still compile. RunTarget.Project emits --project, program arguments still follow the -- separator, and Download(long) formats the run ID with the invariant culture, as the old call did. The build, restore, test, pack, NuGet push and gh builder diffs I read showed no change that affects this repo's call chains.

One suspected bug was tested and refuted. Beta.19 can return CommandOutput.NotFound for a missing program instead of throwing, which would have made the GhUnavailable catch at workflow-release-steps.cs:132 unreachable. Command: a temp-folder runfile calling Gh.Run().List() with WithNoValidation and CaptureAsync, run with gh off the PATH on both versions. Both threw Win32Exception with NativeErrorCode 203 and inner code 2, so the catch still works.

The recorded validation covers the change: self-install, build, 40 browser tests that start hosts through the migrated run target, and the audit. The release download path is honestly recorded as compiled only. Conclusion: no findings.

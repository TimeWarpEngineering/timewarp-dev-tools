# Give diagram readers the solution's compilation

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-static-readers-01:** DevTools cannot draw a machine that names a static method from another file, and both org product machines do.

## What to do

- **Change:** a diagram reader gets one file today. Let it also get the real compilation of the project, which DevTools already loads.
- **Why here:** `IDiagramModelReader` belongs to that repository. This is option (c) of open task 051.

## Findings

### RR-static-readers-01

- **Where:** `DT/ramani-source-compilation.cs:105-130` compiles one file and adds empty stand-ins for missing types. `GEN/interpreter/machine-interpreter.arguments.cs:225-247` needs the real method.
- **Fix:** give the readers a real compilation of the project. Open task 051 has the same preferred fix.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot b4d8a17c8.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T4 of the repository review in TimeWarpEngineering/timewarp-ramani#057. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-26

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
```

2026-12-27

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
```

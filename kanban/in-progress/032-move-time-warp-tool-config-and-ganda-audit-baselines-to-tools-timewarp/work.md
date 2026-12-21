# Task 032 work

## Goal (implementer restatement)

- Move this repository's TimeWarp tool config and Ganda audit baselines from `.timewarp/` to `.tools/timewarp/`, following the TimeWarp tooling path migration specification, revision 2.
- Follow its Procedure in the claimed worktree: save `tools-timewarp-path-migration.sh` outside the checkout, run pre-checks P1 to P9, `ttp plan`, `ttp apply`, `ttp refs` and `ttp triggers` with only the edits its Allowed updates table permits, one commit, then post-checks Q1 to Q9; record Q10 (host) and Q11 (after merge) by kind.
- Move only the six mapped files, with unchanged bytes and mode. Change no key, value, or baseline entry.
- Leave Git hooks, `core.hooksPath`, every other `.timewarp/` file, the flat pilot paths, and every path ADR-0015 keeps where they are.
- On a `divergent`, `unreadable`, or `flat-pilot` row, a stopping `paths-ignore` filter, a failed pre-check, or a stopping match under Allowed updates, change nothing and end Blocked.
- When every row is `missing` or `migrated`, record `No product change: already current under repo change spec tools-timewarp-paths`.
- No package bump and no release.
- Under `## Results`, write a `### Migration evidence` section: the plan lines, then one line per check id with its kind and result.
- Done when `.timewarp/dev.jsonc`, `.timewarp/ganda.jsonc`, `.timewarp/suppression-baseline.json`, `.timewarp/line-cap-baseline.json`, `.timewarp/source-comments-baseline.json`, `.timewarp/region-annotations-baseline.json` are all missing on the merged default branch.

## Results

Moved this repository's two tracked TimeWarp files from the legacy `.timewarp/` directory to their ADR-0015 canonical paths under `.tools/timewarp/`, following the tools-timewarp-paths migration spec revision 2: `.timewarp/ganda.jsonc` → `.tools/timewarp/ganda/ganda.jsonc` and `.timewarp/suppression-baseline.json` → `.tools/timewarp/ganda/audit/suppression-baseline.json`. Both are 100% renames in one commit (e5631cc), bytes and mode unchanged; no key, value or baseline entry changed. The other four mapped paths were already missing. No workflow filter needed widening (the push `paths:` filter skips both namespaces before and after; pull requests have no filter), and no reference needed an edit (the one `.timewarp/dev.jsonc` comment names a file this repo does not track, so it was not moved). No package bump, no release.

### How to validate

Smoke:
- `git ls-tree -r HEAD -- .timewarp .tools`
- `ganda config repo check-version` from the root and from `source/`
- `ganda repo audit --verbose`

Expect:
- Only `.tools/timewarp/ganda/ganda.jsonc` (blob b9718227) and `.tools/timewarp/ganda/audit/suppression-baseline.json` (blob 7f7330ac) are listed; nothing under `.timewarp/`.
- `Config file:` names `.tools/timewarp/ganda/ganda.jsonc` both times, strategy unset (git-tag default), no packages, no conflict warning.
- Audit passes; `analyzer-suppressions` reports 38 suppressions, none above the baseline.

Gates (run once on this tree):
- `./bin/dev build`: exit 0, 0 warnings, 0 errors.
- Test files: none added or edited; no production code edited (file moves only), so no covering test file to run.
- `ganda repo audit --fix`: exit 0, 47 passed, 0 failed, 0 warnings; it changed no tracked file (it wrote the gitignored `.vscode/settings.json`, clearing the vscode-window-icon warning).

### Migration evidence

```text
Spec: tools-timewarp-paths revision 2, sha256 1f9d7f453f3db99d3a0913feef6f1dd1ca35f7bbe73192802b8f5ae5082f5161
Procedure: tools-timewarp-path-migration.sh blob 0e503cd45e4fc1e161820052f57c73676cb2a9af, saved to /tmp/ttp-timewarp-dev-tools.sh
Plan:
plan .timewarp/dev.jsonc -> .tools/timewarp/dev-cli/dev.jsonc: missing => none
plan .timewarp/ganda.jsonc -> .tools/timewarp/ganda/ganda.jsonc: legacy-only => move
plan .timewarp/suppression-baseline.json -> .tools/timewarp/ganda/audit/suppression-baseline.json: legacy-only => move
plan .timewarp/line-cap-baseline.json -> .tools/timewarp/ganda/audit/line-cap-baseline.json: missing => none
plan .timewarp/source-comments-baseline.json -> .tools/timewarp/ganda/audit/source-comments-baseline.json: missing => none
plan .timewarp/region-annotations-baseline.json -> .tools/timewarp/ganda/audit/region-annotations-baseline.json: missing => none
Apply: result: moved 2, removed 0 identical legacy copies (exit 0)
Checks:
- P1 ran: ganda 1.0.0-beta.40+22ec1a3cceac32d267826486346bf9ffc28bad68; merge-base --is-ancestor 23859d8d exit 0
- P2 n/a: .timewarp/dev.jsonc is not tracked (Directory.Packages.props pins TimeWarp.Nuru.DevCli 4.0.0-beta.26 regardless)
- P3 ran: origin/HEAD d625a06 tracks .timewarp/ganda.jsonc 100644 b97182270e3d8e5525ced80e87797aa2619e4608 and .timewarp/suppression-baseline.json 100644 7f7330ac4b91e20fb87a8a75c67c61e8fe324fe1; nothing under .tools
- P4 ran: Config file: .timewarp/ganda.jsonc from root and source/ (legacy-only state); strategy not set (git-tag default), packages not set; no conflict warning
- P5 n/a: dev.jsonc is not tracked
- P6 ran: ganda repo audit --verbose passes (45 passed, 1 warning vscode-window-icon, 4 skipped); analyzer-suppressions 38, none above the baseline; source-file-line-cap PASS (no baseline); source-comments SKIP (off, no include); region-annotations PASS
- P7 ran: ttp refs: one match, tools/dev-cli/endpoints/workflow-command.cs:22 comment naming .timewarp/dev.jsonc
- P8 ran: ttp triggers exit 0; workflow.yml pull_request runs for every legacy path (no-filter); workflow.yml push skips every legacy path (paths filter); no => needs or => stop line
- P9 source review: workflow-command.cs:22 comment names .timewarp/dev.jsonc, which this commit does not move (no edit); no => needs .tools/** line; ganda.jsonc declares no worktree.onCreate
- Q1 ran: ttp check: both canonical files keep mode 100644 and their origin/HEAD blobs; check: pass
- Q2 ran: git show -M --stat e5631cc: two renames at 100%, no other change (origin/HEAD...HEAD also shows only this task's kanban files)
- Q3 ran: Config file: .tools/timewarp/ganda/ganda.jsonc from root and source/; same strategy and packages as P4; no conflict warning
- Q4 n/a: dev.jsonc is not tracked
- Q5 ran: Q3 in the claimed linked worktree (root and source/) and in a git clone --no-local of the branch (root and source/), clone removed: Config file .tools/timewarp/ganda/ganda.jsonc each time
- Q6 ran: ganda repo audit --verbose passes (46 passed, 1 warning vscode-window-icon, 3 skipped; dev-audit now runs instead of skipping because a build path changed); analyzer-suppressions 38, line-cap, source-comments and region-annotations results equal P6
- Q6 ran (ratchet probe): appended #pragma warning disable CA1822 to source/timewarp-dev-tools-abstractions/dev-tools-plugin-context.cs; analyzer-suppressions FAIL naming .tools/timewarp/ganda/audit/suppression-baseline.json; reverted, git status clean. Line-cap probe n/a: no line-cap baseline
- Q7 ran: ttp classify in a scratch detached worktree, DEV=claim bin/dev: HEAD~1..e5631cc pull_request root and source/ "Build path changed: .timewarp/ganda.jsonc. Full build." decision: build; as push root and source/ decision: build; e5631cc..probe (one-line change to .tools/timewarp/ganda/audit/suppression-baseline.json) pull_request root and source/ "Build path changed: .tools/timewarp/ganda/audit/suppression-baseline.json" decision: build; scratch worktree removed
- Q8 ran: ttp triggers exit 0; workflow.yml pull_request runs for every canonical path (no-filter); push decisions equal P8 (legacy skips, canonical skips)
- Q9 n/a: ganda.jsonc declares no worktree.onCreate
- Q10 host: see the walk's audit and the pull request checks
- Q11 after merge: Flow 273
```

Note: the empty `.timewarp/` directory is left on disk (untracked, git does not track empty directories).

### Review disposition

Round 1 (general, effort 1) accepted-exceptions. No bugs or suggestions, one wontfix nit (M1), zero open findings. Both moves preserve the original blobs and modes. The recorded checks cover discovery, baseline enforcement and workflow classification. Q10 belongs to the host and Q11 follows merge.

### Disposition notes

M1 splits Q6 into two lines of the same kind. Both results are explicit and independently readable, so the formatting difference needs no fix pass. See `review/review-framework.md`, `review/round-1/merged.md` and `review/round-1/verdict.json`.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session c51af93f-027f-472d-8fbf-7c675199ee63, max-turns 500, Done — 2026-12-21T08:27:52Z
- Round 1 review by Codex (general, effort 1, turn cap 80) with read-only reference search by search (gpt-6-luna).
- Review oracle: review by reviewer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 80), artifacts verdict.json, disposition.md — 2026-12-21T08:29:26Z

## Review

- Round 1: Done

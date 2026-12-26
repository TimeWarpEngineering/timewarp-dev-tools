# Open plugin links whose last segment contains a dot

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [x] **RR-shell-01:** The shell refuses deep links ending in a dotted segment that the contract's `Link` builds.

## What to do

First remove `:nonfile` in a test host and request `_framework/blazor.web.js`, one `_content` file, and `/probe/a.b`. If a
  missing asset then reaches the page, keep the constraint and have `Link` refuse the path. The four texts that describe
  `:nonfile` are listed under RR-shell-01 in `synthesis.md`.

## Findings

### RR-shell-01

- **Where:** `P-shell/components/DevToolsPage.razor:4`;
  `P-abstractions/dev-tools-plugin-context.cs:21-25`; `P-shell/components/Routes.razor:3-7`
- **Fix:** remove `:nonfile`. The comment at `DevToolsPage.razor:6-8` keeps it so framework and
  library assets keep their routes. Hypothesis: literal asset endpoints from `MapStaticAssets`
  already outrank a catch-all page route, so served assets are unaffected. A missing asset would
  then return the not-found panel instead of a 404. The measurement that settles it is one
  test-host run that requests `_framework/blazor.web.js`, a `_content` file, and `/probe/a.b`. If
  the constraint has to stay, `Link` should reject a path the shell will not serve.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T5 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

## Resume note

2026-12-26

```text
If the pull request has merge conflicts with master: other tasks of the same set merged first. Merge origin/master into this branch, resolve the conflicts so that both sides keep their intent, run the build and the tests, and commit. Do not rebase. If it stopped for another reason, read the reason in work.md and continue from there.
```

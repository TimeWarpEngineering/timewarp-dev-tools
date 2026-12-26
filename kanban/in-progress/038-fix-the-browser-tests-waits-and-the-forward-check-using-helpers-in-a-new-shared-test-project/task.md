# Fix the browser tests' waits and the Forward check, using helpers in a new shared test project

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-tests-01:** Browser tests wait for a page load after in-page navigation, a known intermittent CI failure.
- [ ] **RR-tests-02:** The Diagrams Forward check passes even when Forward does not restore the selection.

## What to do

`repo-explorer-jump.browser.cs` already has the right wait. The new project holds only the browser helpers at first, and
  task 068 adds the rest.

## Findings

### RR-tests-01

- **Where:** default `GoBackAsync()` and `GoForwardAsync()`, 14 calls in four files: `diagrams-deep-links.browser.cs:200,205,234,286`;
  `repo-explorer-deep-links.browser.cs:204,207,210,252`; `repo-explorer-matrix.browser.cs:147,153,185,193`;
  `repo-explorer-related-links.browser.cs:182,186`. `WaitForURLAsync`, which also waits for a load by default, is used in
  those four files and in `repo-explorer-large-tree.browser.cs:208`.
- **Fix:** use the `jump` file's two patterns everywhere: `WaitUntil = WaitUntilState.Commit` for Back and Forward
  (`:201,206`), and a poll of `location.pathname` (`:244-250`). Task 023 said that this deserved its own task, and none
  was found on the board. The `jump` file got the fix; the other files did not.

### RR-tests-02

- **Where:** `diagrams-deep-links.browser.cs:306-307`, used at `:198`, `:207`, and `:298`; the same helper at
  `repo-explorer-related-links.browser.cs:259-260`, used at `:217`
- **Fix:** Share one exact `ToHaveTextAsync(name)` check between both browser tests. Keep the timeout, the visibility check, and the overlapping names.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T2 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

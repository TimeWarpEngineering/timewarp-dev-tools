# RR-tests-02 by gpt-6.3-astra (reviewer-codex)

RR-tests-02 Revise

**Corrected claim.** Violation. The Diagrams browser test can pass after Forward restores the URL while the displayed selection remains `door-parts` instead of `door`.

**Evidence.** `diagrams-deep-links.browser.cs:194–207` establishes the overlapping fixture names. The helper at lines 306–307 uses substring matching, so the stale heading satisfies the wait for `door`. The initial click at line 198 has the same weakness. `DiagramsPage.razor:408` renders the selected name directly.

**Counterexamples.** Back independently checks the active sidebar entry at line 203. The related-links test at `repo-explorer-related-links.browser.cs:217` starts from Repo Explorer, so it lacks the demonstrated stale-selection trigger. The exact bUnit comparison is at `diagrams-deep-links.render.cs:306–307`, correcting the original citation.

**Remedy.** Share an exact `ToHaveTextAsync(name)` assertion across both browser tests, preserve the existing timeout and visibility requirement, and retain the overlapping fixture names.

ORACLE_RESULT: Done

Status: complete

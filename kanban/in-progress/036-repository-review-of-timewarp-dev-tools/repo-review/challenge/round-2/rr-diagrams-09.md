# RR-diagrams-09 by gpt-6.3-astra (reviewer-codex)

RR-diagrams-09 Uphold

`diagrams-state.cs:36,50,60` shares `RepositoryMap` but leaves the catalog result and collapsed kinds subject to cloning. `diagram-kind.cs:14-16` documents the generated constructor behavior. `repo-explorer-state.cs:58` leaves its result unshared, and `RepoExplorerJumpBox.razor:159-161` rebuilds the index when map identity changes.

The corrected remedy covers all three immutable properties with `[CloneShared]`. Add reference-identity tests after filter actions, including a populated collapsed-kind set. The recorded 3.0 ms and 1.1 MB per action apply to Repo Explorer’s 4,000-type experiment. Diagrams’ timing remains unmeasured.

ORACLE_RESULT: Done

Status: complete

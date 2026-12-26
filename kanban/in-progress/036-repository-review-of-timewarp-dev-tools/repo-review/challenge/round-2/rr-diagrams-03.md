# RR-diagrams-03 by gpt-6.3-astra (reviewer-codex)

RR-diagrams-03 Revise

The stale-tab defect is supported by `diagram-workspace.cs:149-179,353`, `diagrams-state.refresh-catalog.cs:23-29` and `repo-explorer-state.refresh-load-status.cs:28-33`. However, `tests/timewarp-dev-tools-tests/repository-explorer.open.cs:48-76` explicitly requires unsuccessful opens to remain chosen for subsequent Get and Reload calls. The proposed success-only commitment contradicts that enforced contract. Diagrams also stops its previous watcher before attempting the new load.

**Corrected claim.** Idle tabs fail to reflect the singleton’s current repository choice and load outcome. Publish generation-checked completion events within each plugin, including failures, and synchronize idle pages with the current result or explicitly identify their retained view as stale. Preserve Repo Explorer’s tested retry behavior. Test successful and unsuccessful opens across two circuits.


Status: complete

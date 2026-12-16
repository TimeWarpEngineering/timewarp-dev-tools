# Work: 018 Brainstorm UX designs for the Repo Explorer

## Goal (implementer restatement)

Work out what the Repo Explorer page should become before anyone builds the next slice. This is
design work only: nothing changes outside `kanban/`. That means no product code, tests, version
bump or release.

Acceptance, in my words:

- Read the plugin code (page, state, loader, map model) and open the live page on this repository
  and on one large repository. Record what the page shows today, what each part is for, and what
  stops it being useful, briefly, in `design/options.md`.
- Write three or four distinct options in `design/options.md`. Each one has a name, an intent
  paragraph, what it optimizes, what it costs, answers to all nine questions (why open the page,
  navigation, finding, route to handler, scale, repository choice, deep links, shell fit, scope),
  and how it behaves at 7 projects and at 20+ projects with 500+ types.
- Build one self-contained HTML + CSS mockup per option under `design/mockups/`. No framework, no
  build step, no network. Fill each with the real map from the live page. Its counts must match
  the live page for the same repository.
- Take Playwright screenshots of every mockup in dark and light, at about 1886 x 1030 and about
  1280 wide. Put them in `design/evidence/` and list them in `design/evidence/readme.md`.
- In `design/recommendation.md`, name the preferred option, say why the others lost and what it
  defers, list the decisions only Steven can make, and propose follow-up implementation tasks
  (title plus one-line scope, each small enough for one walk).

## Notes

- Steven's own host (from `master`) holds port 5290, and I left it alone. To read the live map I
  ran this worktree's Release host twice: on 5391 against this repository, and on 5392 against
  `timewarp-architecture/master` (`ASPNETCORE_URLS` plus `RepoExplorer__RepositoryRoot`, the same
  variable `dev run` sets). Both hosts were stopped at the end.
- `playwright-cli` refuses `file:` URLs, so the mockups were screenshotted from a loopback static
  server (`python3 -I -m http.server 5393 --bind 127.0.0.1`). The mockups still open straight from
  disk.
- Each mockup source keeps its CSS, markup and JS in one `.html` partial (`<!-- section: … -->`
  markers), so this change carries no `.css` or `.js` file that could read as product UI.
- The data files had `/home/<user>` rewritten to `~`, so they name no local account.

## Results

I wrote four Repo Explorer UX options with mockups and recommend one. **A Outline** is a filtered
project → slice → type tree with a detail pane (task 015's pattern). **B Jump** is search-first.
**C Endpoint atlas** is route-first and adds a features-by-projects matrix. **D Slice board** shows
the repository's shape first. Every option answers the nine questions in `design/options.md`. Each
mockup is one self-contained HTML file holding the real maps read from the live page, for this
repository (10 projects, 277 types, 0 routes, 13,696 ms) and for `timewarp-architecture` (55
projects, 3,843 types, 92 routes, 2 diagnostics, 63,097 ms). Today's page is 7,530 px tall for this
repository and 100,033 px for `timewarp-architecture`. `design/recommendation.md` prefers A, with
B's ranked search and C's route chain and matrix folded in later. It lists six decisions for Steven
(D1–D6) and nine follow-up tasks (T1–T9). Nothing outside `kanban/` changed.

No product change: this is a design task; every file is under `kanban/in-progress/018-…/` (options, mockups, data, screenshots, and the stdlib scripts that built them).

Deliverables:

- [design/options.md](design/options.md): today's page and its limits, the four options, and a
  side-by-side table
- [design/recommendation.md](design/recommendation.md): the preferred option, why the others
  lost, what it defers, decisions D1–D6, and follow-ups T1–T9
- [design/mockups/](design/mockups/): `outline.html`, `jump.html`, `endpoint-atlas.html`,
  `slice-board.html`
- [design/evidence/readme.md](design/evidence/readme.md): 28 screenshots. That is 4 per option on
  `timewarp-architecture` (dark and light at 1886 x 1030 and 1280 x 800), 1 per option on this
  repository, 5 extra states, and 3 of today's page.
- `design/data/*.json` came from the live page by `design/tools/extract-map.py`, which asserts the
  counts against the page's own summary line. `design/tools/build-mockups.py` builds the mockups,
  and `design/tools/take-screenshots.sh` takes the screenshots.

### How to validate

Gates (this tree):

- `./bin/dev build`: passed (Build succeeded, 0 warnings, 0 errors). It ran once, before the hosts
  were started.
- Test files: none. The change adds or edits no test file and no production code, so no test
  file covers it.
- `./bin/dev deps check`: not run, because no package reference changed.

Smoke:

1. Open `kanban/in-progress/018-brainstorm-ux-designs-for-the-repo-explorer/design/mockups/outline.html?repo=timewarp-architecture`
   in a browser straight from disk. Expect the shell frame, the repository bar
   (`timewarp-architecture`, 55 projects · 3,843 types · 92 routes · loaded in 63,097 ms, and
   **2 diagnostics**), the collapsed tree (Routes 92, Projects 33 of 55), and the overview cards.
2. Type `CreateRole` in the filter. Expect Routes 1 of 92 and Projects 3 · 9 types. Click
   `CreateRole.Handler`. Expect the chain POST `api/admin/roles` → `CreateRole.Command`
   (web-contracts) → `CreateRole.Handler` (web-application), and the hash
   `#/types/timewarp-architecture-features-admin-roles-application-createrole-handler`.
3. Press **Theme** in the header. Expect the dark tokens. Use **Change repository…** to pick
   `timewarp-dev-tools`. Expect 10 projects · 277 types · 0 routes · 13,696 ms. That matches
   `./bin/dev run` on this repository, except that load time is per run.
4. Open `jump.html?repo=timewarp-architecture&q=CreateRole`,
   `endpoint-atlas.html?repo=timewarp-architecture#/routes/post/api/admin/roles` and
   `slice-board.html?repo=timewarp-architecture`. Expect what `design/evidence/readme.md`
   describes for each.
5. Expect `git diff --stat origin/master...HEAD` to list only paths under `kanban/`.

## Checklist additions

None.

## Refactor proposal

None. The follow-up tasks are in `design/recommendation.md` (T1–T9) and are for Steven to file
after D1.

## Spec corrections

None.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session c26bb268-cf0e-421b-868b-1ef6af9497d7, max-turns 500, Done — 2026-12-16T03:45:38Z

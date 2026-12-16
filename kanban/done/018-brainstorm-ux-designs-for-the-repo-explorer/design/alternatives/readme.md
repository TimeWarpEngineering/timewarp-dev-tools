# Alternative ideas: the Repo Lab

A second, separate exploratory session ran on 2026-12-16 after this task's first pass, to look for
ideas that are not variations of the four options in [options.md](../options.md). Steven asked for
its output to be kept with this task. It is five deliberately unusual prototypes in one file, not
five candidate pages.

- [index.html](index.html) is self-contained: no framework, no build step, no network. Open it
  straight from disk. The switcher at the top moves between the five prototypes; keys `1`–`5`
  select one and `H` hides the switcher.
- [shots/](shots/) holds one screenshot per prototype, 1440 x 900, taken by that session.

**The data is not the live map.** The lab filled the prototypes by hand from this repository: 5
projects, 11 routes, and a sample of types per slice. That is enough to judge an idea; it is not
enough to compare counts. The real maps are in [../data/](../data/), and the mockups in
[../mockups/](../mockups/) carry them.

## What each prototype bets on

| # | Prototype | The bet | What is worth taking | Which question it speaks to |
|---|-----------|---------|----------------------|-----------------------------|
| 01 | **Metro** | Geography over lists. Projects are lines, slices are stations, routes are interchange stops. Drag to pan, scroll to zoom, press a station for a ticket. | A route as a stop that belongs to two lines (its request's slice and its handler's slice). The ticket is a compact detail card, and "select a route chip to trace it across lines" is a real answer to route → handler. | D1. It shows a large repository's shape without a tree, but the map holds no edges between slices, so the lines are an invented geography. At 55 projects the layout is a hairball without a filter. |
| 02 | **Herbarium** | Radial taxonomy. Projects ring the wheel, slices are petals, types are leaves; routes are threads (chords) that tie two leaves together. Drag to turn the wheel. | Chords as "ties": one route drawn as a line between its request type and its handler, with a ties list beside it. That is the route → handler fact as a picture rather than a chain card. The specimen card is a quiet detail pane. | D1. Beautiful at 5 projects; at 55 the ring must be filterable or it is unreadable. It also assumes a slice belongs to exactly one project, which is true in the map today. |
| 03 | **Call River** | Flow over structure. Every route is a ribbon: HTTP surface → request → handler → slice → project. Press a node to dam the rest, and the detail shows the chain as pills. | The strongest version of T3's chain. It makes the route the primary object and keeps the whole call on one ribbon, with filters over verb and area. | D1. Excellent for a route-first repository and empty for one with no routes (this one has none). It is also the closest of the five to C's route pane, which is why C's chain card survives in the recommendation. |
| 04 | **Pinboard** | Evidence wall. Route cards and handler cards pinned to a board, strings between them; drag, shuffle, select, and the strings dim with the selection. | The string is the most literal answer to "which handler does this route reach". A board also lets a person arrange a working set instead of reading a fixed order. | D1, and D3 by extension: a canvas a person arranges needs state that outlives the page, which today's no-cache rule does not give it. |
| 05 | **Repo Shell** | Language over chrome. The repository as an addressable text surface: `help`, `routes`, `projects`, `slices`, `types`, `show`, `find`, `ls`, `tree`, Tab completion, history, and clickable ink. | Commands as deep links (`show <type>`, `find <name>`) and the rule that every view has a text address. That is T2's slugs and T7's jump seen from the other side. | D1 and D6. A terminal is a second UI to build and maintain; it complements A's filter rather than replacing the page, and it is one answer to keeping the old flat list reachable. |

## What this changes

Nothing in the recommendation's order. The four options in [options.md](../options.md) still stand,
and A is still the frame. Two lab ideas are worth folding in whichever direction D1 goes:

1. **The route chain as a ribbon or a thread, not a table row.** Metro's route stop, Herbarium's
   chord and Call River's ribbon all make the same fact visible. T3's chain card is the cheap
   version of that idea, and the mockups already draw it.
2. **The filter box as an address.** Repo Shell's commands are T7's jump box with a different skin.
   One input that accepts a name, a route template or a command is a smaller build than two
   surfaces.

The rest are lenses. They make the cost of a non-list navigation model concrete: a generated
geography (Metro, Herbarium) needs edges the map does not have, and a canvas a person arranges
(Pinboard) needs persistence the plugin is not allowed. That is evidence for D1, not a new option.

## How to open it

```bash
xdg-open kanban/in-progress/018-brainstorm-ux-designs-for-the-repo-explorer/design/alternatives/index.html
```

Or open the file in a browser. The prototypes need no server; the screenshots in `shots/` are there
for the record.

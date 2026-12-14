# RFC: where DevTools viewers and cross-repo adapters live

## Description

On 2026-12-14 `ganda task wave --reposet architecture --dry-run` refused with a package graph
cycle across timewarp-ramani, timewarp-dev-tools, and timewarp-taratibu. Each repo consumes a
package the next one produces:

- timewarp-taratibu `timewarp-taratibu-dev-tools` consumes `TimeWarp.DevTools.Abstractions`.
- timewarp-dev-tools `timewarp-dev-tools-diagrams` consumes `TimeWarp.Ramani`, `.Pele`,
  `.Classes`, `.Classes.Pele` (and Muundo).
- timewarp-ramani `timewarp-ramani-taratibu` consumes `TimeWarp.Taratibu`.

Steven asked for the correct long-term placement, not the quickest unblock, and not one that
assumes the current placement is right (2026-12-14). This task decides the placement rule by
RFC ballot (`rfc/rfc.md`), then folds the accepted resolutions in on this same task id.

## Checklist

- [x] RFC written with evidence and numbered decisions (`rfc/rfc.md`)
- [x] Ballots from Gemini 4 Neon (agy), Claude Fable 5.1, and Grok 4.7 (adversarial)
- [x] Falsifiable claims in ballots re-checked against the repos
- [ ] Tally table filled; Steven resolves any dissent, with reasoning recorded in the RFC
- [ ] Fold-in: rewrite the placement rule in `documentation/writing-a-plugin.md` and `readme.md`
- [ ] Fold-in: apply the accepted placement in this repo (Diagrams, standalone host)
- [ ] Fold-in: file the tasks the resolutions need in the other repos (ramani, muundo, taratibu, ganda), by id, here
- [ ] `ganda task wave --reposet architecture --dry-run` builds tiers with no cycle

## Session

- Created: 1ab1fcb4-9795-413e-951a-ca11090144ed (2026-12-14)

## Notes

- Working material: `rfc/rfc.md`. It is not a rule until folded in.
- Research behind the evidence table was read from the master checkouts on 2026-12-14.

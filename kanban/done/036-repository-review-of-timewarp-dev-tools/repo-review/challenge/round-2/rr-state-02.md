# RR-state-02 by gpt-6.3-astra (reviewer-codex)

RR-state-02 Uphold

`inspector-log.cs:298–347,403–413` recomputes each store’s earliest sequence from retained entries and snapshots. With alternating interactive stores A and B, span 500 leaves first sequences A=1, B=2. Span 501 leaves A=3, B=2. The default therefore flips at 501 and on every subsequent span, yielding 500 changes through span 1,000 after reaching capacity.

An older retained snapshot can prevent the flip. Preserve each store’s first sequence across trimming, including resumed entries, and reset it on Clear. The collector rewrite remains optional.


Status: complete

# RR-state-07 by gpt-6.3-astra (reviewer-codex)

RR-state-07 Uphold

`TabStrip.razor:18` binds `aria-selected` to a Boolean. Blazor’s Boolean attribute handling produces an empty attribute or omits it, losing the explicit selected state. Both `Inspector.razor:79` and `StatePanel.razor:16` use this component.

Render explicit `"true"` and `"false"` strings and test both states after changing tabs. Keyboard navigation and tab-panel relationships are separate concerns.


Status: complete

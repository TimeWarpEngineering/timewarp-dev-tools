# Round 3 — general
**Date:** 2026-12-16
**Scope reviewed:** the delta since round 2 (`f7b84e6`), `RoutedPage.FollowAsync` and `WaitForNode` in `tests/timewarp-dev-tools-tests/repo-explorer-routes.render.cs`, the `FollowRoute` page path that harness reaches, the CI-fix record in `## Results`, and `evidence/repo-explorer-type-dark-1886.png`. Rubric: `tw-review-standards` Evidence policy and Review rubric. Effort 1.

## Summary

Round 1 and round 2 raised nothing. The only behavior change since round 2 is in the bUnit routes harness. `FollowAsync` used to read `NavigationManager.Uri` on the test thread, then queue a render. bUnit 2.15.2 `BunitNavigationManager.NavigateToCore` sets `Uri` inside a work item it queues on the renderer dispatcher, so that read could still see the previous URL and hand the page the old sub-path. CI run 49801680827 failed `HandlerTypeLink_Should_ListItsRouteAsTheHandler` and `TestProjectLink_Should_ShowTestProjectsSoItsRowShows` that way. The read now happens inside `RenderedComponent.InvokeAsync`, which is queued after `NavigateTo`.

A targeted decompile checked whether that queue order is enough. Command: `ilspycmd` on bUnit 2.15.2 `Bunit.TestDoubles.BunitNavigationManager` and on `Microsoft.AspNetCore.Components.NavigationManager` (net11 shared framework 11.0.1). Reason: `NavigateToCore` assigns `Uri` only after `await NotifyLocationChangingAsync`, so a later dispatcher item might still observe the old URL if that await yields. With no location-changing handlers the method returns before any await, and this repository registers none, so the queued navigate sets `Uri` before it yields. `FollowAsync` then reads the new URL. The suspected remaining race is not present on this host.

`WaitForNode` waits on the pane's `data-node-key`, which is `NodePath.Key`. The handler-link test steps from one type pane to another, so the pane kind stays `type` and a kind wait can pass on the previous node. The new wait names the destination node. That tightens the assertion. `TestProjectLink` still waits on pane kind, which changes from `overview` to `type` once the follow carries `types/app-tests-ordertests`. No assertion, input range, or expected value was loosened. No product file changed, so the type pane screenshot is unchanged and still matches the selected handler.

The recorded `./bin/dev build` (green) and six consecutive passes of `repo-explorer-routes.render.cs` cover this edit. This review did not re-run them. The goal restatement's slug notes under `## Learnings` are unchanged. No new misread. No issues.

## Issues

No issues raised.

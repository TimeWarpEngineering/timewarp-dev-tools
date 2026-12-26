# Clear a plugin's error panel on navigation, and tidy the shell and its contract

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-shell-02:** A plugin's error panel stays after navigation within that plugin.
- [ ] **RR-shell-03:** An unknown plugin icon name is replaced silently.
- [ ] **RR-shell-04:** `RelatedLinkRequest` holds two shapes behind an enum and nullable members.
- [ ] **RR-shell-05:** `DevToolsShell` cascades itself and nothing receives it.
- [ ] **RR-shell-06:** Two identical `_Imports.razor` files in the shell.
- [ ] **RR-shell-07:** Documentation drift: the builder's Design region names `AddStatePlugin`, which does not exist.

## What to do

Two contract changes break callers on purpose: an unknown icon name throws at registration, and `RelatedLinkRequest`
  becomes a closed set of types. timewarp-ganda uses the icon name `Inbox`, which does not exist, so it must change that name
  when it takes the new version.

## Findings

### RR-shell-02

- **Where:** `P-shell/components/PluginHost.razor:13-16,21`;
  `P-shell/components/DevToolsPage.razor:37`
- **Fix:** in `PluginHost.OnParametersSet`, call `Boundary?.Recover()` when `SubPath` differs from
  the previous value. Do not key by sub path: that would rebuild the page on every deep link.

### RR-shell-03

- **Where:** `P-shell/dev-tools-builder.cs:34-58`; `P-shell/components/PluginIcon.razor:12-24`;
  `P-abstractions/dev-tools-plugin.cs:10-11,25`
- **Fix:** resolve the icon in `DevToolsBuilder.Validate` and throw with the unknown name.
  `DefaultIcon` still covers a plugin that sets none. The fallback branch in `PluginIcon.Resolve` can
  then be deleted. ganda changes `Inbox` to a name that exists when it takes the new version.

### RR-shell-04

- **Where:** `P-abstractions/related-link-request.cs:19-48`
- **Fix:** a closed hierarchy with a shared `RepositoryRoot` and `Key`: a type request with a
  non-null `TypeFullName`, and a folders request with `Folders`. Delete `RelatedNodeKind` and the
  null check. No sibling repository uses these types yet, so the break stays in this repository.

### RR-shell-05

- **Where:** `P-shell/components/DevToolsShell.razor:25,36`
- **Fix:** delete the `CascadingValue` element and keep its content.

### RR-shell-06

- **Where:** `P-shell/components/_Imports.razor:1-10`; `P-shell/plugins/about/_Imports.razor:1-10`
- **Fix:** move one copy to the project root, where it covers both folders, and delete the other.

### RR-shell-07

- **Where:** `P-abstractions/i-dev-tools-builder.cs:7`
- **Fix:** change the example to `AddState()`.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T6 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

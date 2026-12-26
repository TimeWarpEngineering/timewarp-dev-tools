## Session

- Resumed on 2026-12-27 to verify the shared template fix for RR-delivery-01.
- Implementation on 2026-12-27 in the task 037 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-26T17:50:11Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-26T22:44:23Z

## Goal (implementer restatement)

Run CI for every merge except `kanban/`, and use the released .NET 11 SDK.

- RR-delivery-01: CI still builds, tests, and packs with a .NET 11 release candidate.
- Delete the `dotnet-quality` line and its comment, and delete `SuppressNETCoreSdkPreviewMessage` in `source/Directory.Build.props` and `tests/Directory.Build.props`.
- Correct the preview line in ganda's baseline template as well, or an audit can bring it back.
- RR-delivery-02: A merge that changes only an unlisted path starts no CI run, and the next release is refused.
- Replace the allow list with `paths-ignore: ['kanban/**']`.
- Check that each place still looks as described before changing it.
- Change only what this card names. Stop before a release.

## Notes

The shared template is in [timewarp-ganda](https://github.com/TimeWarpEngineering/timewarp-ganda/blob/master/source/timewarp-ganda/templates/repo-baseline/github/workflows/workflow.yml.template). Verified on the default branch that [Ganda task 944](https://github.com/TimeWarpEngineering/timewarp-ganda/commit/14a2a8e56eadbb164408b692a993ddbece9a93d7) removed the preview override and RC comment and excluded only `kanban/**` from pushes. The template now reads the SDK from global.json. This repo’s global.json only selects a test runner, so the workflow keeps `11.0.x` as specified. The initial change in `tools/dev-cli/Directory.Build.props` matches Ganda’s current template byte for byte. HEAD matched its previous net11 template. The audit removed the two corresponding suppression entries.

## Results

Pushes to master and main now run CI for any change outside `kanban/`, so a documentation-only merge can produce the artifact needed for release. CI selects the released 11.0.x SDK and both project trees show SDK preview warnings again. Pull request and release triggers are unchanged.

### How to validate

- Smoke — Compare the parsed workflow to `630a276^` and parse both props files with Python (PyYAML and ElementTree). Passed. Only the push filter and SDK quality changed in YAML. Neither props file suppresses the preview message.
- Expect — A docs-only or mixed push runs CI, and a kanban-only push skips it. All three local path checks passed.
- `./bin/dev build` passed on SDK 11.0.101 with zero warnings and zero errors.
- No production source or test files changed, so no targeted runfiles apply.
- `ganda repo audit --fix` passed with 48 checks, zero failures and three warnings (build-code-style, pull-request-id-token and written-paths). The workflow retained the new filter and SDK settings.

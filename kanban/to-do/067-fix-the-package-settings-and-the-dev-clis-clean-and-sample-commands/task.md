# Fix the package settings and the dev CLI's clean and sample commands

## Description

The repository review found the problems below. This task fixes them together.

## Checklist

- [ ] **RR-delivery-03:** `dev build --clean` cleans the Debug output and then builds Release.
- [ ] **RR-delivery-04:** `verify-samples` reports success without checking anything.
- [ ] **RR-delivery-06:** `tools/dev-cli/source/Directory.Build.props` does nothing and holds a second version number.
- [ ] **RR-delivery-09:** The published packages carry no debug symbols.
- [ ] **RR-delivery-11:** One project's package reference is hidden in the central version file.

## What to do

`ganda repo audit` requires a `verify-samples` command. Until the audit makes an exception for repositories without
  samples, print "No samples in this repository" instead of deleting it. Confirm on one pack that source links work.

## Findings

### RR-delivery-03

- **Where:** `tools/dev-cli/endpoints/build-command.cs:65-68,76-80`
- **Fix:** delete the private clean step and call `CleanCommand.Handler`, as `workflow-command.cs:124` does. It removes
  the `bin` and `obj` folders. Or delete the option, since `dev clean` exists.

### RR-delivery-04

- **Where:** `tools/dev-cli/endpoints/verify-samples-command.cs:22-28`
- **Fix:** delete the command, and have the audit require it only where `samples/` exists. Until then, print
  "No samples in this repository".

### RR-delivery-06

- **Where:** `tools/dev-cli/source/Directory.Build.props:1-20`
- **Fix:** delete the file.

### RR-delivery-09

- **Where:** `source/Directory.Build.props:23-32`
- **Fix:** add `<DebugType>embedded</DebugType>`. The SDK then adds source links by default; confirm that on one pack.

### RR-delivery-11

- **Where:** `Directory.Packages.props:27-30`
- **Fix:** add a `PackageVersion` for 18.1.2 here and a plain `PackageReference` in the Hosting project, with the
  advisory comment. Delete both when Aspire ships a fixed version.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T31 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

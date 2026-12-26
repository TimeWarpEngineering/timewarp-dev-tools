# Let a diagram reader name the files it depends on, and contain a reader that throws

## Description

The repository review found the problems below. This task fixes them together.

## Depends on

- 054

## Checklist

- [ ] **RR-diagrams-07:** A reader cannot name the other files its drawing depends on.
- [ ] **RR-diagrams-11:** One reader that throws takes down the whole load.

## What to do

Cancellation must pass through the new error handling.

## Findings

### RR-diagrams-07

- **Where:** `P-diagrams/reading/i-diagram-model-reader.cs:18-25`; `P-diagrams/reading/model-reading.cs:13-22`
- **Fix:** add a list of dependency paths to `ModelReading`. When one of them changes, re-read the model files
  that name it.

### RR-diagrams-11

- **Where:** `P-diagrams/catalog/diagram-catalog-builder.cs:177,240`;
  `P-diagrams/catalog/diagram-workspace.cs:311-339`
- **Fix:** catch the exception around each `Read` call and turn it into an error diagnostic on that file. The
  rule "must not throw" can then leave the contract and each provider.

## Constraints

- Check that each place still looks as described before changing it. The review read snapshot 6fb4871b2.
- Change only what this card names. Stop before a release.

## Session

- Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-26), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Notes

Steven asked on 2026-12-26 to file the recommendations of the finished repository reviews, with the suggested answers, and to start them. This card is recommendation T23 of the repository review in task 036. The evidence is in `repo-review/boundaries/` there, and the final wording in `repo-review/disposition.md`.

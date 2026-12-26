# RR-delivery-05 by gpt-6.3-astra (reviewer-codex)

RR-delivery-05 Revise

The duplication and maintenance cost are real. Commit `55ff456` repaired a compilation failure caused by renamed shared members. The current checkout survey finds thirteen repositories defining `CheckTagPinAsync` under `tools/dev-cli`. Nuru already owns a shared implementation in `source/timewarp-nuru-devcli/content/any/release/release-pipeline.gates.cs:43`. Its own `tools/dev-cli/endpoints/workflow-command.cs:102,149` constructs and invokes that pipeline. The fourteen implementations therefore include the shared owner, and their signatures and responsibilities differ.

Corrected claim: Dev Tools retains an untested local release pipeline despite an existing shared implementation in Nuru master. Adopt a DevCli version containing `ReleasePipeline`, verify its attestation and publishing behavior against this repository, and replace the local release orchestration and steps with the shared call. Keep repository-specific pull-request handling and add integration coverage for the shared invocation.

ORACLE_RESULT: Done

Status: complete

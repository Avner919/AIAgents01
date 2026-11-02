---
phase: 01-authenticated-default-launch
verified: 2026-11-02
status: passed
score: 5/5 roadmap success criteria verified
covered_files: [".gitignore",".planning/phases/01-authenticated-default-launch/01-01-PLAN.md",".planning/phases/01-authenticated-default-launch/01-01-SUMMARY.md",".planning/phases/01-authenticated-default-launch/01-02-PLAN.md",".planning/phases/01-authenticated-default-launch/01-02-SUMMARY.md",".planning/phases/01-authenticated-default-launch/01-03-PLAN.md",".planning/phases/01-authenticated-default-launch/01-03-SUMMARY.md",".planning/phases/01-authenticated-default-launch/01-REVIEW.md",".planning/phases/01-authenticated-default-launch/01-SECURITY.md",".planning/phases/01-authenticated-default-launch/01-UAT.md",".planning/phases/01-authenticated-default-launch/01-UI-REVIEW.md","AIPractice1.slnx","Exchange.Api/ApiApplication.cs","Exchange.Api/ApiProblem.cs","Exchange.Api/Authentication/ApiKeyAuthenticationHandler.cs","Exchange.Api/Contracts/LaunchRequest.cs","Exchange.Api/Contracts/LaunchResponse.cs","Exchange.Api/Controllers/ExchangeController.cs","Exchange.Api/Exchange.Api.csproj","Exchange.Api/Options/ApiOptions.cs","Exchange.Api/Program.cs","Exchange.Api/Properties/launchSettings.json","Exchange.Api/Services/IUtilityProcessLauncher.cs","Exchange.Api/Services/UtilityLaunchException.cs","Exchange.Api/Services/UtilityLaunchPreparation.cs","Exchange.Api/Services/UtilityProcessLauncher.cs","Exchange.Api/appsettings.example.json","Exchange/Configuration/ExchangeConfigurationLoader.cs","Exchange/ExchangeProcess.cs","Exchange/Program.cs","Exchange/ResolvedExchangeSettings.cs","Tests/DeploymentContractTests.cs","Tests/Exchange.Tests.csproj","Tests/ExchangeApiAuthenticationTests.cs","Tests/ExchangeApiDefaultsTests.cs","Tests/ExchangeApiFailureTests.cs","Tests/ExchangeApiOverlapTests.cs","Tests/ExchangeApiTests.cs","Tests/ExchangeClientStartInfoTests.cs","Tests/ExchangeConfigurationTests.cs","Tests/Fixtures/ApiHostFixture.cs","Tests/Fixtures/HarmlessUtility/HarmlessUtility.csproj","Tests/Fixtures/HarmlessUtility/Program.cs","Tests/Fixtures/OwnedChildFixture.cs","Tests/Fixtures/UtilityDeploymentFixture.cs","Tests/README.md","Tests/SwaggerTests.cs","Tests/UtilityProcessLauncherTests.cs","docs/exchange-api.md"]
covered_digest: "v3:sha256:c0eea8f9ecf82058b7471d0b2f3b56b005062de0d3e35099941b46eef19bc5e0"
behavior_unverified: 0
overrides_applied: 0
---

# Phase 01: Authenticated Default Launch — Verification

**Phase goal:** As a system operator, I want to start the separate exchange utility through the authenticated admin API using existing defaults and receive its PID and non-secret effective settings or a useful launch error, so that I can submit another request while the first utility is running.

**Status:** passed. Initial canonical verification, performed inline through the execute-phase verification owner after user-approved UAT. All three plans have summaries; their must-haves and ten requirement IDs were cross-checked against implementation and executable regression evidence.

## User Flow Coverage

The roadmap's existing capability statement was normalized to the required MVP user-story grammar without changing approved authentication, defaults, PID/error or overlap scope. The canonical user-story validator passes. User-flow evidence is isolated end-to-end HTTP/process behavior plus the operator's acceptance of the automated results; this is not represented as a successful production exchange walkthrough. The verify-work section manifest excluded the additional MVP conversational framing.

| Operator action | Expected outcome | Code and behavioral evidence | Status |
| --- | --- | --- | --- |
| Start the API with deployment configuration | Invalid or missing key/deployment refuses startup; valid JSON key or environment override works | ApiApplication.Build, ApiOptions.ValidateKey, UtilityLaunchPreparation.Prepare; owned API process tests | verified |
| Authenticate and submit a default launch | Missing/invalid keys cause no launch; every blank input uses shared defaults | Authorize + ApiKeyAuthenticationHandler before binding; ExchangeApiAuthenticationTests and ExchangeApiDefaultsTests | verified |
| Read the acknowledgement | Positive PID and exactly six non-secret defaults describe this child; response arrives before release | ExchangeController DTO projection and direct launcher; real owned-child tracer and mutation/allowlist tests | verified |
| Submit another request while the first runs | Each accepted request creates a separate child; both responses return while both children are alive | ExchangeApiOverlapTests sequential identical calls and concurrent snapshot/PID correlation | verified |
| Handle a rejected or failed launch | Stable sanitized error, no successful PID or credential disclosure | ApiProblem and category-only exception boundary; full failure matrix including Development | verified |

## Goal Achievement

### Observable Truths

| # | Roadmap success criterion | Status | Evidence |
| --- | --- | --- | --- |
| 1 | Separate authenticated ASP.NET Core app creates the configured utility process and has usable configuration/default-launch instructions | VERIFIED | Web SDK project, controller route, fixed operator UtilityPath, UseShellExecute=false and utility cwd; real harmless child launcher/HTTP tests; docs/exchange-api.md |
| 2 | Invalid caller keys cause zero launches; blank server key never permits anonymous access | VERIFIED | Real handler and Authorize policy; identical-denial/malformed-body/duplicate-header/live-child cases; eager blank-key refusal in owned API processes |
| 3 | Every approved blank request resolves existing class-owned defaults through shared utility configuration | VERIFIED | ExchangeProcess constants and ResolveDefaults; shared loader used by console/API/helper; seven blank/unknown-field variants and explicit unsupported override rejection |
| 4 | PID and six safe defaults match execution and can return while the child remains alive | VERIFIED | Explicit LaunchResponse/LaunchDefaults; child observation comparisons; valid-file mutation and credential-match boolean; integer milliseconds and separate client/utility cwd assertions |
| 5 | Overlapping launches are admitted without queue/single-flight; applicable path/start failures are safe | VERIFIED | Fresh snapshot/start-info per request, no admission registry/gate; both live-child overlap tests; utility/client/configuration/start failure regressions |

**Score:** 5/5 roadmap success criteria. All plan truth families are accounted for through the default-launch, authentication/deployment, blank/provider/snapshot, overlap and publish matrices. No scoped truth is classified merely present with behavior untested.

### Required Artifacts

| Artifact group | Expected contract | Result |
| --- | --- | --- |
| Exchange.Api application/controller/auth/options/contracts | Separate authenticated POST, fail-closed startup, explicit safe response and problem codes | present, substantive, wired |
| Shared loader/ExchangeProcess/ResolvedExchangeSettings | Utility-owned precedence and defaults, four ordered arguments, immutable pinned leaves | present, substantive, wired |
| Preparation/launcher/error boundary | Fixed full target, required JSON/NLog asset presence, pure JSON/default resolution, client validation, immediate PID and sanitized errors | present, substantive, wired |
| Owned test hosts/helpers/fixtures and new test classes | Independent loopback HTTP, harmless children, bounded owned cleanup, declared matrices | present, executed |
| Publish metadata/operator guide | Separate utility/API outputs; no utility config collision; accurate authentication/default/error/overlap instructions | present, publish smoke passed |

### Key Link and Data-Flow Verification

| Link | Evidence |
| --- | --- |
| Caller to authenticated controller | Registered handler/policy and middleware precede authorized controller action; malformed anonymous body still receives generic denial |
| Blank request to shared settings | Controller calls preparation once; preparation captures environment once and calls shared loader then ExchangeProcess.ResolveDefaults |
| Utility files/environment to immutable snapshot | Required embeddedsettings.json then appsettings.json then normalized captured environment; CreateChildEnvironment removes colliding aliases and pins all consumed leaves; defensive ReadOnlyDictionary copy |
| Snapshot to OS process and acknowledgement | New ProcessStartInfo uses only configured utility target/cwd and captured child environment; Start returns process.Id without waiting for exit; controller projects the same snapshot |
| Console to client invocation | Console Program uses the same loader/resolver; StartClient consumes BuildClientStartInfo and four ordered ArgumentList entries |
| Concurrent requests to distinct identities | Per-request captures and separate process handles; response PID/defaults correlate with independent pipe observations without assuming arrival order |

### Requirement Coverage

| ID | Verification evidence | Status |
| --- | --- | --- |
| API-01 | Separate web project, controller route, real Kestrel requests, published API assets | satisfied |
| AUTH-01 | Handler/policy, malformed/duplicate/blank/wrong key matrix with zero unauthorized side effects | satisfied |
| AUTH-02 | ValidateKey, startup refusal and owned process JSON/environment precedence tests | satisfied |
| EXEC-01 | Fixed full target/cwd, real production launcher exercised against harmless executable | satisfied |
| EXEC-03 | No body/null/object/omitted/null/empty/whitespace executable property matrix | satisfied |
| EXEC-04 | PID returned before helper release; immediate child exit remains acknowledgement | satisfied |
| EXEC-05 | Identical and concurrent calls return distinct live-child PIDs without serialization/queue | satisfied |
| DEF-01 | Constants remain solely in ExchangeProcess; shared loader/resolver and provider/alias/path tests | satisfied |
| DEF-02 | Exact six-field allowlist, child agreement, mutation pinning, private credential/boolean checks | satisfied |
| ERR-01 | Categorized utility/client/configuration/start errors; no success PID/sentinels; unexpected Development failures sanitized | satisfied for Phase 1 default-launch scope |

Explicit client selection and matching lifecycle compatibility remain approved Phase 2 scope, not missing Phase 1 deliverables.

## Verification Evidence and Reviews

- Final implementation command: dotnet test AIPractice1.slnx --logger "console;verbosity=normal" --logger "trx;LogFileName=final.trx" --results-directory .planning/tmp/01-03.
- Actual recorded result: **77 passed, 0 failed, 0 skipped**, runner 5.02 seconds; publish smoke 4.18 seconds. TRX counters were re-read during UAT verification. No production or test code changed after that run; subsequent changes are review/UAT/roadmap metadata only.
- UAT: **11 passed, zero issues/skips/blocked/pending**, including ten classified automated entries and the user's explicit "pass" confirmation.
- Security: 17 unique declared threats closed at ASVS L1, threats_open: 0; pre-existing medium concurrency risk explicitly accepted by D-12/D-13. See 01-SECURITY.md.
- Standard inline code review: zero actionable findings. Evaluation scope was the disclosed 39-path phase-range fallback; no independent reviewer lane or second reviewer is claimed. See 01-REVIEW.md. Zero findings means no disposition rows are required.
- UI hook: not applicable to authored visual design; no UI-SPEC/custom frontend. Swagger functional behavior passed; no visual score or screenshot verification is claimed.
- API coverage preflight passes after shortening an overlong no-external-integration rationale without changing that decision.
- Execute init excludes the extra regression-gate/gap-closure sections; this is not a gap-closure phase. TDD mode is false and no active execute:post gate requires escalation. Existing RED evidence and commit records remain available.
- Covered-file list and digest are copied verbatim from the verification.fingerprint owner CLI; it automatically includes all three PLAN/SUMMARY pairs. Report excludes deployment secrets, protected environment files and generated build outputs.

## Scope, Assumptions and Limits

No real exchange or installed-client cleanup was executed. Helpers exercise actual HTTP/auth/process creation and shared settings without external lifecycle calls. Windows host identity, ACL/runtime installation, external-client correctness and successful concurrent exchanges are not certified. The utility's fixed named events and broad cleanup remain unchanged; these limits are explicit user-approved scope.

Required deployment files must stay present and parseable while the child starts. A PID acknowledges creation, not readiness, completion or eventual exchange success. Unclassified raw edge-report probes and descriptor-less governance flags are retained as planning assumptions, not falsely reclassified as exhaustive machine proof; every explicit scoped behavior has executable evidence.

User test-project edits and local test settings remain uncommitted and untouched. No protected environment file was read or changed, no credentials were reproduced, and no push or rename was performed.


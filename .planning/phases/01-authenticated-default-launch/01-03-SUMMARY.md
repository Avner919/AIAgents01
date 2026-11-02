---
phase: 01-authenticated-default-launch
plan: "03"
subsystem: api
tags: [defaults, configuration, snapshots, concurrency, publish, xunit]
requires:
  - phase: 01-02
    provides: Safe authenticated host, categorized errors and owned fixtures
provides:
  - Blank-input and valid-file-mutation agreement with real harmless child settings
  - Provider, path and immutable normalized environment coverage
  - Independent overlapping launch and response ownership coverage
  - Bounded production publish asset validation and API configuration isolation
affects: [phase-1-verification, explicit-client-selection]
tech-stack:
  added: []
  patterns: [owned-child-correlation, publish-filename-contract, deployment-content-isolation]
key-files:
  created:
    - Tests/ExchangeApiDefaultsTests.cs
    - Tests/ExchangeApiOverlapTests.cs
    - Tests/DeploymentContractTests.cs
  modified:
    - Tests/ExchangeConfigurationTests.cs
    - Tests/Fixtures/HarmlessUtility/Program.cs
    - Exchange.Api/Exchange.Api.csproj
    - docs/exchange-api.md
key-decisions:
  - Retain existing default resolution and direct launch behavior; new matrix proves it without introducing admission gates.
  - Exclude only utility deployment configuration source paths from API publish; preserve API configuration and shared assemblies.
  - Helper reports a credential-match boolean, never credential values.
requirements-completed: [API-01, EXEC-03, EXEC-04, EXEC-05, DEF-01, DEF-02, ERR-01]
plan_head_before: a8f2fd5b7b43f51cb4f72336cb5bfd90c23c5543
actuals:
  tokens: 8326
  tasks: 2
  commits: 3
coverage:
  - id: blank-and-mutation-agreement
    description: Every approved blank input and the valid-file-mutation tracer agree with real child observations and six safe fields.
    requirement: EXEC-03
    verification:
      - kind: integration
        ref: Tests/ExchangeApiDefaultsTests.cs#MissingProperty_WithValidFileMutation_ResponseMatchesPinnedChildAsync
        status: pass
      - kind: integration
        ref: Tests/ExchangeApiDefaultsTests.cs#BlankInput_ReturnsClassDefaultsAndOwnChildSnapshotAsync
        status: pass
    human_judgment: false
  - id: provider-and-snapshot-contract
    description: Utility provider precedence, path canonicalization and all six consumed leaves remain pinned despite source mutation and alias collisions.
    requirement: DEF-01
    verification:
      - kind: unit
        ref: Tests/ExchangeConfigurationTests.cs
        status: pass
    human_judgment: false
  - id: independent-overlap
    description: Identical and concurrent requests return distinct correlated PIDs with both owned children alive before release.
    requirement: EXEC-05
    verification:
      - kind: integration
        ref: Tests/ExchangeApiOverlapTests.cs
        status: pass
    human_judgment: false
  - id: publish-contract
    description: Both production projects publish required assets without executing outputs; utility configuration is excluded from API publish.
    requirement: API-01
    verification:
      - kind: integration
        ref: Tests/DeploymentContractTests.cs#PublishedOutputs_ContainRequiredAssetsWithoutExecutionAsync
        status: pass
    human_judgment: false
duration: 1701 min
completed: 2026-11-02
status: complete
---

# Phase 1 Plan 3: Default Snapshots, Overlap and Deployment Summary

**Blank launches report the settings their own child uses; simultaneous launches retain separate PIDs/snapshots, and utility/API publishing now keeps deployment configuration separate.**

## Performance

- First test artifact: 2026-11-01T08:34:26Z. Final test run: 2026-11-02T12:55Z.
- Approximately 1701 minutes elapsed across sessions, including overnight approval/tool waits; this is wall time, not active implementation effort.
- Two tasks, seven changed files, three task commits. Token actual is diff characters divided by four, not measured model usage.

## Accomplishments

- Added nine HTTP default cases: the first real-launcher mutation tracer, seven blank/omitted/unknown-field variants and a nonblank override rejection. Responses have exactly PID plus six safe defaults; credential agreement is a helper boolean. Startup and each authorized request capture once; unsupported input causes no preparation or launch.
- Added eight pure configuration cases for embedded/JSON/environment precedence, ignored development JSON, relative/absolute/UNC paths with spaces, and defensive snapshots that remove normalized aliases and pin all six consumed leaves, including credentials internally.
- Added two real two-child overlap cases. Sequential identical requests acknowledge before either child is released. Concurrent calls rendezvous inside a test-only launcher after independent process creation; responses are correlated to pipes/PIDs/settings without assuming arrival order. No gate or shared process registry was added to production.
- Added bounded Release publish smoke validation and fixed API publish configuration collision. Utility apphost/DLL/deps/runtimeconfig and required JSON/NLog assets exist; API apphost/DLL/deps/runtimeconfig/shared assembly exist. API output excludes utility embedded/NLog files. No settings contents or successful utility execution are used for this check. Operator documentation records commands, snapshot limits and overlap semantics.

## Task Commits

| Task | Commit | Outcome |
| --- | --- | --- |
| 1 | f667b95 | Verified blank-input, mutation, provider and snapshot regressions |
| 2 RED | 96e6713 | Two passing overlap regressions and failing publish contract |
| 2 GREEN | 05b259a | Canonical source-path filtering for API publish and updated documentation |

## Test and TDD Evidence

- First named mutation tracer ran alone before matrix expansion: one passed, runner total 1.41 seconds. Existing immutable defaults already satisfied it, so no artificial production regression was introduced.
- Defaults/configuration focused selector: **21 passed**, zero skipped. Initial normal run took 2.84 seconds runner time; final pre-task-commit matrix passed in approximately three seconds of test execution.
- Overlap tests: **two passed**, approximately 0.80 and 0.55 seconds in their first focused run. Both children were alive before disposal/release.
- Publish RED: the named test executed and failed its assertion because API publish returned **NETSDK1152** for the utility/API `appsettings.json` destinations. Two overlap cases passed in the same run. TRX-to-TAP preserved actual names, outcomes and assertion messages; GSD returned `RED_EVIDENCE_OK`. Evidence is in `.planning/tmp/01-03/publish-red-evidence.json` and `overlap-publish.trx`.
- The first exclusion used item-name matching and did not match canonical source identities; full-path metadata matching repaired it. Focused publish check passed, runner total 2.76 seconds.
- Final validation after formatting and all code changes: `dotnet test AIPractice1.slnx --logger "console;verbosity=normal" --logger "trx;LogFileName=final.trx" --results-directory .planning/tmp/01-03` — **77 passed, 0 failed, 0 skipped**, runner total **5.02 seconds**. Publish smoke measured **4.18 seconds**, safely inside the 20-second per-publish and 50-second total deadlines.
- Formatter limited to owned C# paths; CRLF and `git diff --check` passed. No tracked files were deleted. Required regressions have positive discovery.

## Deviations from Plan

1. **[Rule 3 - Blocker] API project publish metadata.** The planned smoke test exposed duplicate utility/API configuration destinations. Added `ExcludeUtilityDeploymentSettings` after publish-item computation, matching the three utility deployment source paths by canonical `FullPath`. Shared assemblies and API-owned settings remain publishable. The utility project and its assets were not changed. Verified by focused and final full publish checks; commit 05b259a.
2. **[Rule 2 - Verification support] Harmless helper credential boolean.** Extended only the harmless fixture to compare synthetic credential expectations in memory and emit a boolean. This implements the plan's allowed private-leaf observation without exposing credentials; commit f667b95.

Existing default/overlap behavior was green when first tested and needed no production service/controller changes. No new dependencies or Phase 2 capabilities were added. User changes to `Tests/Exchange.Tests.csproj`, user test settings and browser artifacts were preserved and excluded from task commits.

## Limits and Next Step

All three Phase 1 implementation plans now have summaries. Phase-level verification/UAT is the next step; this summary does not claim successful external exchange or mark the milestone complete.

Required deployment files must remain present and parseable while the child starts. PIDs acknowledge creation, not readiness or exchange success. Fixed external named events and broad client cleanup remain unchanged; API overlap admission does not prove independent concurrent exchanges. No real exchange, installed-client cleanup, global cwd/environment mutation, protected environment-file changes, renames or pushes occurred.

EXEC-03/unclassified and the remaining raw edge-report assumptions remain flagged; descriptor-less overlap prohibition is not falsely reclassified as machine-verified. Runtime identity/ACLs and real external-client behavior remain outside this isolated validation. Codebase map update skipped: only files within established modules and publish content metadata changed; no new package/directory/integration.

## Self-Check: PASSED

All three new test classes and task commit hashes exist; final positive test discovery covers all declared matrices.

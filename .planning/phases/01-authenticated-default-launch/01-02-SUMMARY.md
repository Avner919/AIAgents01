---
phase: 01-authenticated-default-launch
plan: "02"
subsystem: api
tags: [authentication, configuration, process, problem-details, xunit]
requires:
  - phase: 01-01
    provides: Authenticated default-launch tracer and owned process fixtures
provides:
  - Fail-closed HTTP authentication and real API-process configuration precedence coverage
  - Categorized startup, deployment, configuration and process-start diagnostics
  - Central sanitized HTTP problem boundary in Development and Production
affects: [01-03, explicit-client-selection]
tech-stack:
  added: []
  patterns: [safe-category-exceptions, central-problem-mapping, owned-api-subprocess]
key-files:
  created:
    - Exchange.Api/ApiProblem.cs
    - Exchange.Api/Services/UtilityLaunchException.cs
    - Tests/ExchangeApiAuthenticationTests.cs
    - Tests/ExchangeApiFailureTests.cs
  modified:
    - Exchange.Api/ApiApplication.cs
    - Exchange.Api/Program.cs
    - Exchange.Api/Options/ApiOptions.cs
    - Exchange.Api/Services/UtilityLaunchPreparation.cs
    - Exchange.Api/Services/UtilityProcessLauncher.cs
    - Tests/Fixtures/ApiHostFixture.cs
    - Tests/UtilityProcessLauncherTests.cs
    - docs/exchange-api.md
key-decisions:
  - Keep raw configuration and OS exceptions behind category-only boundaries, including Development hosting.
  - Expected startup configuration errors print a safe category and exit with code 1.
  - Run staged API binaries with test-owned content roots rather than copying loaded DLLs into disposable directories.
requirements-completed: [API-01, AUTH-01, AUTH-02, EXEC-01, ERR-01]
plan_head_before: ca368ae8e7be6e62963c21698a8e9bcdad85f3cf
actuals:
  tokens: 12094
  tasks: 2
  commits: 4
coverage:
  - id: authentication-and-startup
    description: Invalid caller keys fail before binding or launch; blank server keys refuse startup.
    requirement: AUTH-01
    verification:
      - kind: integration
        ref: dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~ExchangeApiAuthenticationTests
        status: pass
    human_judgment: false
  - id: standard-key-configuration
    description: Real owned API processes accept JSON keys and honor environment precedence.
    requirement: AUTH-02
    verification:
      - kind: e2e
        ref: Tests/ExchangeApiAuthenticationTests.cs#OwnedApi_UsesJsonKeyAndEnvironmentPrecedenceAsync
        status: pass
    human_judgment: false
  - id: safe-launch-errors
    description: Invalid deployment and immediate start failures return categorized problems without PID or sensitive diagnostics.
    requirement: ERR-01
    verification:
      - kind: integration
        ref: dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~ExchangeApiFailureTests|FullyQualifiedName~UtilityProcessLauncherTests
        status: pass
      - kind: integration
        ref: dotnet test AIPractice1.slnx
        status: pass
    human_judgment: false
duration: 115 min
completed: 2026-10-31
status: complete
---

# Phase 1 Plan 2: Authentication and Safe Launch Errors Summary

**Invalid caller keys fail before body parsing; deployment mutations and immediate process failures return safe, distinct problems without exposing credentials or raw exceptions.**

## Performance

- Started: 2026-10-31T14:21:03Z (first test artifact).
- Completed: 2026-10-31T16:16:00Z; approximately 115 minutes including tool/approval waits.
- Tasks: 2. Files changed: 15. Four implementation/test commits; token estimate is diff characters divided by four, not measured model usage.

## Accomplishments

- Added 11 authentication cases: malformed anonymous bodies, identical denials for missing/wrong/blank/duplicate keys, blank server-key startup refusal, JSON/environment precedence in real owned API processes, and an unauthorized request while a harmless child remains alive. The last case verifies exactly one total launch.
- Added 28 failure cases and four additional launcher cases covering fixed utility path validation, missing deployment assets, malformed configuration, missing client files/directories, deployment changes after startup, immediate OS errors/null start, unexpected exceptions in Development, and safe authorized input validation.
- Centralized problem creation. Runtime codes are `unauthorized`, `invalid_request`, `unsupported_client_override`, `utility_unavailable`, `client_executable_invalid`, `exchange_configuration_invalid`, `utility_start_failed`, and generic `internal_error`. Startup uses `admin_api_key_required` or `utility_deployment_invalid` with a safe property/file category.
- Kept successful process creation as the acknowledgement boundary: an immediately exiting harmless child still returns a positive PID. Updated operator error documentation.

## Task Commits

| Task | Commit | Result |
| --- | --- | --- |
| 1 RED | 728bc28 | Authentication/configuration regressions |
| 1 GREEN | d8f7912 | Safe eager server-key validation |
| 2 RED | 7eddab7 | Deployment/start failure matrix |
| 2 GREEN | f4b19cc | Safe categories, central boundary, clean startup refusal and documentation |

## Verification and TDD Evidence

- The required first tracer `UnauthorizedMalformedBody_ReturnsGeneric401WithoutLaunchAsync` passed before matrix expansion: existing 01-01 authorization already satisfied that behavior. It was retained as regression coverage rather than artificially broken.
- Task 1 RED: three executed blank-server-key cases failed the intended safe-diagnostic assertion. Task 2 RED: 24 failed, nine passed; the selected post-start client-deletion case failed because the response used the old undifferentiated code. Genuine TRX rows/messages were translated to TAP for the GSD classifier, which returned `RED_EVIDENCE_OK` for both records. No fixture/build failure was counted as RED. Evidence remains under `.planning/tmp/01-02-red/`.
- Authentication focused suite: 11 passed. Failure/launcher focused suite: 33 passed. No skipped cases.
- Final code validation: `dotnet test AIPractice1.slnx --logger "console;verbosity=normal"` — **57 passed, 0 failed, 0 skipped**, 20.55 seconds. Includes existing Swagger, default-launch and malformed-console-configuration regressions.
- Whitespace formatter applied to changed C# files; CRLF checked; `git diff --check` passed. Post-commit deletion check found no deleted tracked files.
- REFACTOR: launcher regression now calls its injectable process boundary directly instead of using the initial reflection probe. Existing protocol, defaults and console lifecycle remain intact.

## Deviations from Plan

1. **[Rule 3 - Blocker] Owned API fixture runs staged binaries directly.** Copying loaded DLLs into a disposable deployment caused Windows cleanup access errors. The fixture now runs the staged apphost with a unique temporary working/content directory and child-only environment. No authentication was replaced. Verified by owned API tests; commit d8f7912.
2. **[Rule 2 - Missing critical behavior] Clean expected startup failure exit.** A later full run timed out waiting for a process with an unhandled startup exception. Program now catches only the already sanitized startup diagnoses, writes the safe message and exits 1. This avoids the unhandled crash path and preserves the ten-second readiness deadline. Final full suite passed; commit f4b19cc.
3. **[Rule 2 - Missing critical behavior] Central problem/exception files and operator error table.** Added small shared mapping/category types and updated documentation to match the specified codes. Controller exception handling was consolidated at the API boundary, including unexpected Development exceptions. Verified by the failure matrix; commit f4b19cc.

Total: three focused deviations; no new dependencies or expanded product capabilities. The initial tracer's unexpected green reflects behavior already shipped in 01-01.

## Issues Encountered

- Sandbox access to NuGet configuration required the normal escalation flow; no dependency changes were needed.
- Malformed JSON uses `InvalidDataException`, handled explicitly at the safe configuration boundary after the failure matrix exposed it.
- A full run with one owned-startup timeout was repaired as described above; the final full run passed.

## Limits and Next Plan

No real exchange or installed-client cleanup was run. Production host identity, ACLs, runtime installation and successful external exchange remain unverified; no implementation blocker remains. The pre-existing ERR-01/unclassified planning assumption is not claimed exhaustively resolved.

Ready for **01-03-PLAN.md** (blank-input/default snapshot, overlap and publish contracts). Phase 1 is **2/3 plans complete**, not phase-verified. Shared requirements remain gated until every declaring plan has a summary. Codebase map update skipped: changes add files within existing API/test modules without new directories, packages or external integrations.

## Self-Check: PASSED

Both new test classes and production mapping types exist; all four task commit hashes were verified. Final test discovery is positive and complete.

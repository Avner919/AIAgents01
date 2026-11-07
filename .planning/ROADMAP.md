# Roadmap: AIAgents01

## Overview

The Exchange Admin API milestone delivers three usable vertical slices: an API-key-protected default launch with an immediate utility PID, effective defaults, launch errors, and overlapping request admission; simple Blazor pages for administrators to operate that default-launch flow; then explicit external-client selection and lifecycle compatibility. Each slice includes appropriate isolated verification and operator instructions. The API launches the configured `Exchange.exe`; the caller-selected executable is the external client used by that utility.

## Phases

- [x] **Phase 1: Authenticated Default Launch** - Authorized operators launch with class-owned defaults, receive an immediate PID or launch error, and can submit overlapping requests. (completed 2026-11-02)
- [x] **Phase 2: Blazor Administrator UI** - Administrators use simple Blazor pages to launch with defaults and review acknowledgements, effective settings and errors. (completed 2026-11-07)
- [ ] **Phase 3: Explicit Client Selection and Compatibility** - Operators select a full client path with consistent cleanup, preserved console behavior, and complete operator documentation.

## Phase Details

### Phase 1: Authenticated Default Launch

**Goal:** As a system operator, I want to start the separate exchange utility through the authenticated admin API using existing defaults and receive its PID and non-secret effective settings or a useful launch error, so that I can submit another request while the first utility is running.
**Mode:** mvp
**Depends on:** Nothing (first phase)
**Requirements:** API-01, AUTH-01, AUTH-02, EXEC-01, EXEC-03, EXEC-04, EXEC-05, DEF-01, DEF-02, ERR-01
**Success Criteria** (what must be TRUE):
  1. An operator with a valid API key can call an admin POST endpoint in a separate ASP.NET Core application and start the operator-configured `Exchange.exe` as a separate process; usable configuration instructions and a default-launch example accompany this slice.
  2. Missing or invalid API keys cause zero launches; missing server API-key configuration never permits anonymous launch.
  3. Omitted, null, empty, and whitespace-only executable input all use the same defaults retained in `ExchangeProcess`, with API resolution and console execution agreeing on the effective values.
  4. Successful default-launch responses contain the utility PID and effective client filename, full executable path, client working directory, input/output directories, and timeout in milliseconds, without credentials or API keys. The response can complete while the utility is still running; the PID acknowledges process creation only.
  5. Two valid overlapping default-launch requests can each receive an immediate utility PID without rejection, queueing, or serialization solely because another exchange is running. Invalid executable paths applicable to this slice and immediate process-start failures return useful errors without secrets or successful PID responses. Admission does not promise independent concurrent external exchanges.

**Plans:** 3/3 plans complete
**Wave 1**
- [x] 01-01-PLAN.md

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 01-02-PLAN.md

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 01-03-PLAN.md

**Verification:** Use isolated HTTP tests with substitute launchers to prove authentication precedes side effects, all blank variants resolve consistently, safe response fields match effective configuration, and response completion does not depend on child completion. Keep the first test launch active while submitting a second and verify both return PIDs. Cover invalid applicable paths and immediate start failures, with no success PID or secrets in errors. Verify the console/default resolution contract without invoking real exchange or installed-client cleanup. Check configuration and default-launch examples against the implemented contract. Run `dotnet test AIPractice1.slnx` after code changes, following the repository test skill.

**Discussion before planning:** Settle endpoint/header/configuration names, response and error shapes, utility deployment/configuration working directory, and shared resolution/configuration boundaries so reported defaults match execution. Review broad cleanup and fixed named events before wiring launches; record concurrency limits with this slice. Overlapping admission must be verified in Phase 1. Do not introduce single-flight rejection or queueing or claim concurrent exchange isolation.

### Phase 2: Blazor Administrator UI

**Goal:** As a system administrator, I want to use simple Blazor pages to start a default exchange and review its acknowledgement or errors, so that I can operate exchanges through a clear administrative interface.
**Mode:** mvp
**Depends on:** Phase 1
**Requirements:** UI-01, UI-02, UI-03
**Success Criteria** (what must be TRUE):
  1. An administrator can open a simple Blazor administration page and initiate the existing default-launch flow without composing a raw HTTP request or using Swagger.
  2. The page uses the existing authenticated API contract. Credential handling preserves API-key protection and does not embed secrets in published client content, URLs or logs.
  3. The UI provides clear request-in-progress, success and failure feedback. Success shows the returned PID and six non-secret effective defaults; errors are useful and sanitized. A PID is described as a launch acknowledgement, not completed exchange.
  4. An administrator can submit another launch after acknowledgement without waiting for the first utility to finish. Isolated UI/API checks cover the launch, result and error flows, and operator instructions describe how to access and configure the UI.

**Plans:** 3/3 plans complete

Plans:
**Wave 1**
- [x] 02-01-PLAN.md — End-to-end Blazor sign-in/default-launch tracer and browser-session boundaries (wave 1).

**Wave 2** *(blocked on Wave 1 completion)*
- [x] 02-02-PLAN.md — Clear launch feedback, request isolation and repeated/overlapping admission (wave 2).

**Wave 3** *(blocked on Wave 2 completion)*
- [x] 02-03-PLAN.md — Compact local UI, published assets, IDE startup and operator instructions (wave 3).

**Verification:** Test the administrator's Blazor page flow against isolated API/process substitutes. Verify authentication remains enforced, applied defaults and returned PID match the API response, request/error feedback is clear, secrets are absent from rendered content and logs, and another launch is available after acknowledgement. Preserve all Phase 1 regressions and run `dotnet test AIPractice1.slnx` after code changes. Do not run real exchange or installed-client cleanup for UI verification.

**Discussion before planning:** Decide the required pages and simple interaction design, Blazor hosting/rendering mode and placement, administrator access and API-key handling, API connection configuration and local deployment. Keep this slice focused on the delivered default-launch API; full client-path selection remains Phase 3. Do not infer a new identity provider, framework upgrade, monitoring/history API, queue or process-management endpoint from the UI request.

### Phase 3: Explicit Client Selection and Compatibility

**Goal:** As a system operator, I want to select a full external-client executable path with consistent startup and cleanup, so that I can use the selected client while preserving existing console invocation and the authenticated launch contract.
**Mode:** mvp
**Depends on:** Phase 2
**Requirements:** EXEC-02, COMP-01, TEST-01, DOC-01
**Success Criteria** (what must be TRUE):
  1. An operator can supply a full executable path, including a path containing spaces, through `ExchangeProcessFileName`; the launched `Exchange.exe` receives that selection and uses it for the external client, without changing the API's configured utility target.
  2. Explicit-path launches preserve the Phase 1 authentication, immediate-response, overlapping-admission, and safe error contracts and the Phase 2 default-launch UI; invalid selected-client paths produce useful errors before a success response.
  3. Existing default console invocation still works, and default and selected-client startup/cleanup follow a consistent lifecycle rather than continuing to assume the original hardcoded client name for overrides.
  4. Invalid executable paths and immediate process-start failures produce useful errors without secrets; launch failures never masquerade as successful PID responses.
  5. Operators can follow configuration instructions and default/explicit-path request and response examples; isolated automated checks demonstrate authentication, defaults, overrides, immediate responses, overlapping admission, cleanup compatibility, and launch failures.

**Plans:** TBD

**Verification:** Exercise the real HTTP/authentication pipeline with test-owned substitutes; assert full paths survive the chosen child transport, working directories/configuration stay coherent, overlap has no admission lock, and controlled lifecycle failures clean up the selected test client consistently. Use test-owned processes only where needed for OS launch/PID behavior; never run real exchange or terminate installed clients. Complete `dotnet test AIPractice1.slnx` under the repository test skill. Documentation must distinguish process creation from exchange success and state verified concurrency limits.

**Discussion before planning:** Determine client ownership and treatment of pre-existing clients, path validation including UNC policy, override transport, host/service identity, and deployment artifacts. Fixed named events may cause interference between admitted utilities; confirm external-client behavior before choosing a mitigation. Preserve `CloseExchng`, `OneTimeExchng`, `ExchngEnd`, `LoadEnd`, and client argument order unless separately approved. If independent concurrent exchange requires an unsupported protocol change, record the limit and request a scope decision rather than silently adding serialization or claiming isolation. Select the supported deployment runtime without expanding into an unapproved framework migration.

## Coverage

All 17 v1 requirements map to exactly one phase: 10 in Phase 1, 3 UI requirements in Phase 2, and the original 4 remaining requirements in Phase 3. No orphans or duplicates. Each slice includes isolated checks and usable instructions; `TEST-01` belongs to Phase 3 where the full default/override behavior matrix is complete. `ERR-01` is established for default launches in Phase 1 and extended to selected-client validation in Phase 3. Full operator documentation is finalized with `DOC-01` in Phase 3.

**2026-11-02 revision:** The user requested simple administrator UI using Blazor pages as the new Phase 2. The former Phase 2 is now Phase 3, with its original client-selection/compatibility scope retained. Historical Phase 1 artifacts keep their original numbering; their references to the former client-selection Phase 2 now correspond to Phase 3 in this roadmap.

## Progress

Execution order: Phase 1 → Phase 2 → Phase 3. Plans within a phase may run in parallel only where their dependencies permit.

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Authenticated Default Launch | 3/3 | Complete    | 2026-11-02 |
| 2. Blazor Administrator UI | 3/3 | Complete    | 2026-11-07 |
| 3. Explicit Client Selection and Compatibility | 0/TBD | Not started | - |

---
*Created: 2026-10-27; revised two-phase split: 2026-10-29; Blazor UI insertion and client-selection renumbering requested and applied: 2026-11-02.*

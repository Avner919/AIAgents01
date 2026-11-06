# Requirements: AIAgents01 — Exchange Admin API

**Defined:** 2026-10-27
**Core Value:** An authorized caller can start the exchange utility with an explicit client executable or clearly reported defaults and immediately receive the launched process ID.
**Approval:** The user approved the original 14 v1 requirements before this document was created. On 2026-11-02 the user added a simple Blazor administrator UI phase; UI-01 through UI-03 express that scope.

## v1 Requirements

### Admin API

- [x] **API-01**: An operator can call an admin POST endpoint hosted in a separate ASP.NET Core application.

### Authentication

- [x] **AUTH-01**: An operator must provide a valid API key; missing or invalid keys are rejected before any process is launched.
- [x] **AUTH-02**: Missing server API-key configuration prevents anonymous access to the launch endpoint.

### Execution

- [x] **EXEC-01**: An authorized operator can launch the configured `Exchange.exe` as a separate operating-system process.
- [ ] **EXEC-02**: An operator can provide an optional full external-client executable path through `ExchangeProcessFileName`.
- [x] **EXEC-03**: Omitted, null, empty, or whitespace-only executable input selects the existing defaults.
- [x] **EXEC-04**: An operator receives the launched utility process ID immediately after process start, without waiting for exchange completion.
- [x] **EXEC-05**: An operator can submit overlapping launch requests; an existing exchange process does not by itself cause a request to be rejected or queued.

### Defaults

- [x] **DEF-01**: Default definitions remain in `ExchangeProcess` and are shared with API resolution rather than copied into the API.
- [x] **DEF-02**: For blank executable input, the operator receives the effective client filename, full executable path, client working directory, input/output directories, and timeout in milliseconds, excluding credentials.

### Error Handling

- [x] **ERR-01**: An operator receives useful errors for invalid executable paths and immediate process-start failures without disclosure of secrets.

### Compatibility

- [ ] **COMP-01**: Existing default console invocation remains supported, and client launch and cleanup consistently support the selected executable.

### Verification

- [ ] **TEST-01**: Automated tests cover authentication, defaults, overrides, immediate responses, and launch failures using isolated substitutes.

### Documentation

- [ ] **DOC-01**: Operators have configuration instructions and request/response examples for default and explicit-path launches.

### Administrator UI

- [x] **UI-01**: An administrator can use simple Blazor pages to initiate the existing default exchange launch without composing HTTP requests or using Swagger.
- [x] **UI-02**: The Blazor UI uses the existing authenticated API contract while keeping API keys and credentials out of published client content, URLs and logs.
- [x] **UI-03**: The UI presents request progress, the returned PID and six non-secret effective defaults, and sanitized errors; another launch can be submitted after acknowledgement without waiting for exchange completion.

## User Stories

- As an authorized operator, I can select an external client executable and start the existing console utility through an API.
- As an operator using blank input, I can see which non-secret effective defaults were selected.
- As an operator, I receive the utility PID promptly and can submit another launch without waiting for the first exchange to finish.
- As an administrator, I can use simple Blazor pages to launch with defaults and review the returned acknowledgement or errors.

## Acceptance Criteria

- Authentication failure causes zero launches; absent server key configuration never makes the endpoint anonymous (`AUTH-01`, `AUTH-02`).
- A full client executable path reaches the console utility without changing the fixed utility launch target (`EXEC-01`, `EXEC-02`).
- All blank-input variants use the same class-owned defaults, and reported values agree with the effective execution configuration (`EXEC-03`, `DEF-01`, `DEF-02`).
- A response containing the utility PID can complete while that utility is still running (`EXEC-04`). A PID acknowledges process creation, not successful exchange.
- Overlapping valid requests are admitted without an automatic single-flight rejection or queue (`EXEC-05`). Development-plan parallelism is a separate preference.
- An immediate launch failure returns an error rather than a successful PID response (`ERR-01`). Later child failure is outside the immediate response contract.
- Default and override scenarios retain coherent launch/cleanup behavior and pass isolated regression checks (`COMP-01`, `TEST-01`).
- Administrators can use the Blazor default-launch flow with existing API protection, clear request/result/error feedback and no exposed secrets (`UI-01`, `UI-02`, `UI-03`).

## Definition of Done

- Every v1 requirement is mapped to exactly one roadmap phase and verified against observable behavior.
- Code changes follow `AGENTS.md`, `.codex/rules/unit-tests.md`, and `.agents/skills/run-and-fix-tests/SKILL.md`.
- `dotnet test AIPractice1.slnx` passes before code changes are marked complete; any blocker is reported accurately.
- Automated launch tests use substitutes and never initiate real exchange or terminate installed clients.
- Documentation includes authentication, default disclosure, override examples, launch-only PID semantics, and the approved overlapping-launch behavior.
- No credentials or API keys are committed, logged, or returned; protected environment files and existing file/directory paths remain untouched.

## v2 Requirements

No additional requirements are committed for a later release. Completion tracking, scheduling, and process-management endpoints would require separate approval.

## Out of Scope

| Feature | Reason |
|---------|--------|
| Waiting for exchange completion in the POST response | User selected immediate utility PID acknowledgement |
| Completion/status/history endpoints | Excluded from the approved v1 scope |
| Scheduling, queues, and automatic retries | Excluded from v1; overlapping requests are allowed |
| Process-management endpoints such as stop/restart | Excluded from the approved v1 scope |
| Running exchange orchestration inside the web process | User selected a separate API that launches `Exchange.exe` |
| API-owned copies of client defaults | Defaults must remain in `ExchangeProcess` |
| Exposing credentials in a defaults response | Repository guidance and approved scope require non-secret fields only |
| Unrelated cleanup or framework migration | Requires a separate scope decision |

## Planning Notes

- Executable selection is for the external client, while the API's utility target is configured by the operator.
- Existing named events and process-name cleanup can cause interference between overlapping exchanges; the implementation plan must address this against `EXEC-05` and `COMP-01` without silently replacing the approved policy with serialization.
- Route, API-key header/configuration names, override transport, path-validation details, and response status/body names are implementation decisions for phase planning.
- Client working directory is distinct from the console utility's deployment/configuration working directory.
- Existing configuration-derived values remain governed by the console configuration sources; sharing resolution does not authorize moving settings values or secrets into class constants.

## Traceability

All 17 v1 requirements are assigned to exactly one roadmap phase. Ten Phase 1 requirements are complete; three UI requirements and four client-selection/compatibility requirements remain pending.

| Requirement | Phase | Status |
|-------------|-------|--------|
| API-01 | Phase 1 | Complete |
| AUTH-01 | Phase 1 | Complete |
| AUTH-02 | Phase 1 | Complete |
| EXEC-01 | Phase 1 | Complete |
| EXEC-02 | Phase 3 | Pending |
| EXEC-03 | Phase 1 | Complete |
| EXEC-04 | Phase 1 | Complete |
| EXEC-05 | Phase 1 | Complete |
| DEF-01 | Phase 1 | Complete |
| DEF-02 | Phase 1 | Complete |
| ERR-01 | Phase 1 | Complete |
| COMP-01 | Phase 3 | Pending |
| TEST-01 | Phase 3 | Pending |
| DOC-01 | Phase 3 | Pending |
| UI-01 | Phase 2 | Complete |
| UI-02 | Phase 2 | Complete |
| UI-03 | Phase 2 | Complete |

**Coverage:**
- v1 requirements: 17 total
- Mapped to phases: 17
- Unmapped: 0
- Duplicate phase assignments: 0

---
*Requirements defined: 2026-10-27*
*Last updated: 2026-11-02 after the user requested Blazor administrator UI as Phase 2 and moved client selection to Phase 3*

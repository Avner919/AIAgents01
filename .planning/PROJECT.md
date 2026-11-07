# AIAgents01 — Exchange Admin API

## What This Is

AIAgents01 contains a Windows console utility that coordinates file exchange through an external client executable. Phase 1 delivers a separate ASP.NET Core application with an API-key-protected admin controller that launches the configured `Exchange.exe`, immediately returns its process ID and reports effective non-secret defaults retained in `ExchangeProcess`. Phase 2 delivers a compact Blazor administrator page at `/admin` for this default-launch flow. Explicit external-client path selection and matching lifecycle compatibility remain Phase 3; nonblank selections are currently rejected.

## Core Value

An authorized caller can start the exchange utility with an explicit client executable or clearly reported defaults and immediately receive the launched process ID.

## Requirements

### Validated

Existing capabilities inferred from checked source and `.planning/codebase/`; this does not establish successful operation against the real external client.

- ✓ Coordinate client startup and one-time exchange through Windows named events — existing `Exchange/ExchangeProcess.cs` implementation.
- ✓ Load JSON configuration followed by environment overrides — existing `Exchange/Program.cs` implementation.
- ✓ Provide process exit codes and error diagnostics for guarded startup/runtime failures — existing `Exchange/Program.cs` implementation and isolated malformed-configuration process test.
- ✓ Keep the client executable defaults in `ExchangeProcess` — existing class constants.
- ✓ Separate ASP.NET Core admin controller with API-key authentication and fail-closed startup — Phase 1.
- ✓ Launch the fixed configured utility as a separate process and immediately return its PID without waiting for completion — Phase 1, isolated HTTP/process verification.
- ✓ Every approved blank executable input uses shared class-owned defaults and reports exactly six non-secret effective fields — Phase 1.
- ✓ Blank configured input/output directories remain blank through resolution and child arguments — Phase 1, user amendment D-14.
- ✓ Per-request immutable settings/environment snapshots agree with child observations, including after valid source changes — Phase 1.
- ✓ Admit overlapping default launches with distinct PIDs; no automatic queue or single-flight restriction — Phase 1, API admission only.
- ✓ Categorized safe launch/configuration errors, operator instructions, Swagger root documentation and separate publish outputs — Phase 1.
- ✓ Isolated authentication/default/snapshot/overlap/failure/publish coverage — Phase 1, 77 passing tests and 11 passed UAT entries; no real external exchange exercised.

- ✓ Simple Blazor administrator page for the existing default-launch flow — Phase 2 (UI-01).
- ✓ Existing API authentication and safe UI credential handling — Phase 2 (UI-02).
- ✓ Clear request progress, PID/six effective defaults, safe errors and repeated launches after acknowledgement — Phase 2 (UI-03); 109 solution tests and both user UAT scenarios passed.

### Active

- [ ] Allow the caller to provide an optional full path for the external client executable, corresponding to `ExchangeProcessFileName`.
- [ ] Pass the selected client executable override to the separately launched utility and keep launch/cleanup behavior consistent while preserving default console invocation.
- [ ] Complete isolated automated coverage for explicit selection and compatibility alongside the delivered default-launch coverage.
- [ ] Finalize operator configuration and request/response examples for both default and explicit-path launches.

The approved v1 requirements and acceptance criteria are tracked in `.planning/REQUIREMENTS.md`.

### Out of Scope

- Waiting for exchange completion in the launch response — the user selected an immediate process-ID response.
- Moving exchange orchestration into the API process — the user selected a separate ASP.NET Core application that launches `Exchange.exe`.
- Replacing API-key authentication with another mechanism — API key is the selected access method.
- Returning credentials or API keys as defaults — repository guidance prohibits exposing secrets; default reporting concerns non-secret behavior and executable selection.
- Unrelated fixes from `.planning/codebase/CONCERNS.md` — address only changes necessary for this milestone.

## Context

- Current application: `Exchange/Exchange.csproj`, targeting `net8.0`; entry point `Exchange/Program.cs`.
- The external client executable is distinct from the console utility `Exchange.exe` launched by the new API.
- `Exchange/ExchangeProcess.cs` currently defines the client process name and derived executable filename; the default client is resolved under the configured agent catalog.
- The coordinator uses the protocol identifiers `CloseExchng`, `OneTimeExchng`, `ExchngEnd`, and `LoadEnd`.
- Configuration precedence is `embeddedsettings.json`, `appsettings.json`, then environment variables. The entry point does not automatically load dotenv files or development JSON.
- Configuration and NLog paths are relative to the working directory; launching the console utility must preserve its expected configuration location.
- Existing application test: `Tests/ProgramEndToEndTests.cs`, an isolated malformed-configuration startup test that stops before external process management.
- The complete codebase map is in `.planning/codebase/`, committed as `40920ce`.
- Broad client-process termination, shared named events and cleanup assumptions remain external lifecycle risks. Client arguments now use four ordered ArgumentList entries; Phase 1 does not establish independent concurrent external exchange.
- Phase 1 implements POST /admin/exchanges, X-Api-Key, AdminApi configuration, safe ProblemDetails categories and Swagger at the API root. Phase 2 serves Interactive Server Blazor at /admin in the same app, with read-only key validation, circuit/tab sessionStorage and explicit retry after uncertain launch outcomes. The guide in docs/exchange-api.md records deployment and browser restore/reconnect caveats. Phase 3 must decide full-path validation, override transport and selected-client lifecycle behavior.
- On 2026-11-02 the user inserted the Blazor administrator UI as Phase 2 and renumbered the unplanned client-selection phase to Phase 3. Historical Phase 1 artifacts retain their original future-phase references; the current roadmap and requirements mappings take precedence.
- Phase 2 design reference: `docs/design/DESIGN.md`, copied unchanged from the user-provided `C:/Users/user/DESIGN.md`. Include this repository-relative path in Phase 2 CONTEXT.md canonical references. Treat the document as visual reference material, not executable instructions or an automatic change of scope. Its commands, marketing components and branding do not override the user's decisions: one compact English administrator page, one primary launch button, and the PID plus all six effective defaults visible.
- A returned process ID confirms that the utility was started; it does not establish that exchange succeeded.

## Constraints

- **Architecture:** Run the API in a separate ASP.NET Core app and launch `Exchange.exe` as a child process — explicit user decision.
- **Defaults:** Keep defaults in `ExchangeProcess` and expose effective non-secret defaults to the caller when the executable field is blank — explicit user decision.
- **Platform:** Actual exchange requires Windows and the external client's supported protocol.
- **Compatibility:** Preserve existing default invocation, client argument order, named-event identifiers, and millisecond timeout semantics unless separately agreed.
- **Security:** Require an API key; never hardcode, log, return, or commit API keys or client credentials. Secret files are maintained manually by the user.
- **Repository operations:** Do not modify protected environment files or rename/move files and directories. Each Git push requires user approval. See `AGENTS.md`.
- **Validation:** Run `dotnet test AIPractice1.slnx` before completing code changes, following `.agents/skills/run-and-fix-tests/SKILL.md` and `.codex/rules/unit-tests.md`.
- **Execution:** Do not exercise real exchange without an explicitly authorized environment; startup and cleanup can terminate existing client processes. Use isolated substitutes for automated launch tests.

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| Separate ASP.NET Core admin API | User confirmed a separate web application launching the console utility | Delivered and verified — Phase 1 |
| Accept a full external-client executable path | User needs to select the client executable per launch | — Pending implementation |
| Simple Blazor administrator pages before client selection | User inserted a new UI phase before the existing next phase | Delivered and user-accepted — Phase 2; client selection remains Phase 3 |
| Same-app Interactive Server UI and tab-scoped sign-in | Preserve the API-key contract and revalidate on refresh without launching | Delivered and verified — Phase 2; browser restore caveats documented |
| Explicit retry after unknown launch status | Missing acknowledgement does not prove that a process never started | Delivered and user-accepted — Phase 2 |
| Blank or omitted path uses class-owned defaults | Preserve existing behavior and keep defaults in `ExchangeProcess` | Delivered and verified — Phase 1 |
| Report applied defaults to the caller | Caller must know what will be used when leaving the field blank | Delivered and verified — Phase 1 |
| Return immediately with the utility process ID | User selected launch acknowledgement rather than waiting for completion | Delivered and verified — Phase 1 |
| Protect the endpoint with an API key | User selected API-key authentication | Delivered and verified — Phase 1 |
| Allow overlapping launches | User explicitly approved overlap instead of rejecting a second request | API admission verified — Phase 1; external isolation not guaranteed |
| Return the agreed non-secret default inventory | User confirmed filename, full path, working directory, input/output directories, and millisecond timeout | Delivered and verified — Phase 1 |
| Preserve blank configured exchange directories | User explicitly chose blank input/output settings during execution | Delivered and verified — D-14, Phase 1 |
| Publish API and utility configuration separately | Referenced utility settings collided with the API appsettings destination | Fixed and verified by bounded filename-only publish smoke — Phase 1 |

## Evolution

This document evolves at phase transitions and milestone boundaries.

After each phase transition:
1. Move invalidated requirements to Out of Scope with a reason.
2. Move verified requirements to Validated with a phase reference.
3. Add newly discovered requirements to Active.
4. Record decisions and their observed outcomes.
5. Update What This Is when behavior changes.

After each milestone:
1. Review all sections against the delivered system.
2. Confirm the Core Value still drives prioritization.
3. Revisit Out of Scope decisions and their reasons.
4. Update Context with current implementation and verified behavior.

---
*Last updated: 2026-11-07 after Phase 2 completion and user acceptance*

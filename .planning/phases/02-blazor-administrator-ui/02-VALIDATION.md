---
phase: "02"
slug: "blazor-administrator-ui"
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-11-06"
---

# Phase 2 — Validation Strategy

Finalized planning contract for 02-01 through 02-03. Research was explicitly skipped after two stalled attempts. This remains draft, nyquist_compliant false and wave_0_complete false: implementation, test discovery and browser observations have not been executed. Plan-file schema validation is not application validation.

## Test Infrastructure

| Property | Value |
|---|---|
| Framework | Existing xUnit/net8.0 plus package-free ASP.NET Core Renderer event harness |
| Config file | Tests/Exchange.Tests.csproj |
| Quick run command | `dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~Admin` |
| Full suite command | `dotnet test AIPractice1.slnx` |
| Runtime | To be measured during execution; task tests target under 60 seconds; publish smoke retains bounded deadlines |

The first tracer creates AdminComponentRenderer and fake IJSRuntime helpers in Tests/AdminUiTracerTests.cs. It dispatches actual rendered change/submit/click event-handler IDs on the renderer Dispatcher, captures updated frames and drives OnAfterRenderAsync. The tracer uses the production AdminApiClient against ApiHostFixture and CountingLauncher, proving component interaction through real HTTP/authentication. No bUnit, browser download or new package is assumed; Tests/Exchange.Tests.csproj already references Microsoft.AspNetCore.App. Static HTTP HTML checks alone are insufficient.

## Sampling Rate

- After each task: its focused test command; zero selected tests is a failed verification.
- After each plan wave and before UAT: full solution tests.
- Before marking code changes complete: use `.agents/skills/run-and-fix-tests/SKILL.md` and run `dotnet test AIPractice1.slnx` from the root.
- No watch mode. All waits and child lifetimes must be bounded and owned by fixtures.

## Required Verification Coverage

| Requirement | Behavior | Type | Planned command |
|---|---|---|---|
| UI-01 | Sign-in has zero launches; component click reaches existing protected POST; /admin and root Swagger coexist | Interactive real-HTTP tracer and hosting | AdminUiTracerTests, AdminUiHostingTests |
| UI-02 | Session restore/clearing/races, independent request keys, fixed loopback destination, no secret disclosure | Interactive session, transport and API | AdminUiSessionTests, AdminApiClientTests |
| UI-03 | Pending disable, six fields, previous result, safe errors, unknown acknowledgement, repeat/independent overlap | Interactive feedback and isolated admission | AdminUiFeedbackTests, AdminApiClientTests |

## Per-Task Validation Map

All commands run from the repository root. A zero selected/discovered test count fails the task even when dotnet exits successfully. New test classes below are execution prerequisites, not files claimed to exist already. Create them in the owning task before expecting a passing command.

| Task ID | Plan / wave | Requirement | Type / automated command | Threat refs | Prerequisite / status |
|---|---|---|---|---|---|
| 02-01-01 | 02-01 / 1 | UI-01, UI-02, UI-03 | Real component-event → HTTP tracer: `dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~AdminUiTracerTests` | T-02-01, T-02-02 | MISSING: task creates AdminUiTracerTests and reusable renderer first; execution pending |
| 02-01-02 | 02-01 / 1 | UI-02 | Session interactions: `dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~AdminUiSessionTests` | T-02-03, T-02-04 | MISSING: task creates AdminUiSessionTests; tracer must pass first |
| 02-02-01 | 02-02 / 2 | UI-01, UI-03 | Feedback interactions: `dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~AdminUiFeedbackTests` | T-02-05, T-02-06, T-02-08 | MISSING: task creates AdminUiFeedbackTests; 02-01 complete |
| 02-02-02 | 02-02 / 2 | UI-01, UI-02, UI-03 | Transport/overlap: `dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~AdminApiClientTests` | T-02-02, T-02-03, T-02-05, T-02-07 | MISSING: task creates AdminApiClientTests; loopback listeners/owned children only |
| 02-03-01 | 02-03 / 3 | UI-01, UI-03 | Hosting/static/profile: `dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~AdminUiHostingTests` | T-02-10, T-02-11 | MISSING: task creates AdminUiHostingTests; 02-02 complete |
| 02-03-02 | 02-03 / 3 | UI-01, UI-02, UI-03 | Published API/asset smoke: `dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~DeploymentContractTests` | T-02-09, T-02-10, T-02-11 | Existing test class extended for CSS/framework HTTP and published app; execution pending |

Inherited regression commands, retained verbatim: `dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~ExchangeApiAuthenticationTests`; `dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~SwaggerTests`; `dotnet test AIPractice1.slnx`. Run the first two after the tracer and after relevant host/auth changes, and full solution at each wave boundary/final code change under the repository test skill. Record passed/failed/skipped counts and elapsed time from actual execution.

### Required Edge and Negative Assertions

- UI-01 concurrency: page loading, safe GET /admin/session sign-in, refresh and reconnect issue zero launch POSTs. A single rendered Start exchange event reaches the existing protected POST only once.
- UI-02 concurrency: no shared default request headers; two sessions retain exact per-request keys. Stale validation, browser-storage writes, launch completion or old-session 401 cannot authenticate, clear or overwrite a newer session. Rejection/sign-out clears storage, memory and results before late work can publish.
- UI-03 concurrency: one pending button disables only that page's request; independent requests overlap and a repeat launch is admitted after acknowledgement while an earlier harmless child remains active. No queue or process-lifetime gate.
- Transport failure, timeout and unreadable success acknowledgement show exactly: "Launch status unknown. The process may have started. Check before trying again." No response category automatically retries a launch.
- Retained old PID is always Previous launch during pending/failure/unknown states. All six values are directly visible, including blank directory cells; a PID never states exchange completion.
- Host/forwarded input cannot redirect the credential-bearing client; the actual registered handler does not follow redirects or use a proxy. Error bodies/titles/extensions and logs cannot expose synthetic key/credential sentinels.

### Capability and Assumption Evidence

- Security: every plan contains ASVS L1 STRIDE coverage, with high/critical unresolved threats blocking completion; IDs T-02-01 through T-02-11 are unique across the phase, plus reserved T-02-SC. No package installation is planned.
- API-coverage detector ran against the roadmap section and complete plans and returned detected true for same-app API prose. This is an existing in-process-hosted API surface, with no external service/SDK. COVERAGE.md must contain the reasoned no-external-integration declaration; do not fabricate external capability rows.
- Assumption-delta scan returned detected true for "another launch". 02-01 records no-change: the primary noun remains authenticated launch request; existing independent admission already supports repeats.
- Schema scan found no supported ORM schema-path patterns in scope. No database push task is applicable. Graphify is disabled; no graph freshness is asserted.
- No SPEC/prohibition projection/check descriptors exist. Descriptor-less recall retained explicit product safety/transparency boundaries in behavior tests and human UAT; generic security concerns map to the threat register. No new unresolved bespoke intent assumptions were identified.

## Wave 0 Requirements

- 02-01-01 creates and proves the component event harness alongside the production tracer; no detached test-only prerequisite plan and no package/browser install.
- The tracer starts red and must become green before 02-01-02 or any expansion; include real HTTP/authentication and zero-launch sign-in assertions.
- Reuse ApiHostFixture and CountingLauncher/harmless children. Do not execute real exchange or read local secret settings.
- Preserve the user's existing Tests/Exchange.Tests.csproj changes and untracked Tests/appsettings.json.

## Manual Verification

| Behavior | Requirement | Instructions |
|---|---|---|
| IDE opens `/admin`, compact reference-based layout, keyboard/focus and 360px viewport | UI-01 | End-of-phase UAT only: use synthetic API settings and a separately staged harmless utility. Inspect signed-out/signed-in/result/pending/error states; `/` remains Swagger. No real Exchange.exe or installed-client cleanup |
| Browser-session boundaries | UI-02 | Check same-tab refresh, bounded reconnect, fresh empty page session, sign-out and rejection; document that browser restore/duplicate-tab behavior can preserve sessionStorage, and closing a page is not a reliable erasure signal |
| Feedback and acknowledgement meaning | UI-03 | Verify direct six-value table, Previous launch labels, safe details, repeated launch after acknowledgement, and exact unknown-status/no-retry guidance using the harmless substitute |

## Validation Sign-Off

- [x] All tasks mapped to automated checks and explicit creation prerequisites in the plans
- [x] Every task has automated verification and an adjacent fails_when condition
- [x] Interactive event harness specified beyond static HTML assertions
- [x] Zero-launch authentication and uncertain-outcome no-retry tests specified
- [ ] Full solution tests pass during implementation
- [ ] Execution evidence and feedback latency recorded
- [ ] Browser/manual UAT actually observed

**Approval:** Draft planning contract; execution evidence pending.

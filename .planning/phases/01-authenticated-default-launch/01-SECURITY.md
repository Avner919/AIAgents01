---
phase: "01"
slug: authenticated-default-launch
status: verified
threats_open: 0
threats_total: 17
threats_closed: 17
asvs_level: 1
block_on: high
register_authored_at_plan_time: true
created: 2026-11-02
---

# Phase 01 — Security

Declared threat-register audit performed inline under the GSD secure-phase L1 path. Each planned mitigation was checked against implementation and regression evidence. This is not a production penetration test or a claim about successful external exchange.

## Trust Boundaries

| Boundary | Control |
| --- | --- |
| Caller header/body to launch endpoint | Single exact API-key authentication and authorization precede binding/preparation |
| Operator configuration to filesystem/process | Fixed fully qualified utility target; required assets and default client checked at startup and per request |
| Mutable settings to child environment | Pure shared resolution, defensive copies and normalized pinned leaves |
| Configuration/OS exceptions to HTTP/logs | Category-only exceptions, allowlisted DTOs and central problem mapping |
| Concurrent calls to child identity | Fresh start-info/environment and independent returned PID |
| Test/publish tooling to local machine | Test-owned helpers/process handles, bounded waits, unique temporary outputs; no real exchange |

## Threat Register

| Threat ID | Category | Component | Severity | Disposition | Mitigation and evidence | Status |
| --- | --- | --- | --- | --- | --- | --- |
| T-01-01 | Spoofing | API-key/controller | high | mitigate | ApiKeyAuthenticationHandler.HandleAuthenticateAsync; ExchangeController Authorize; unauthorized HTTP regressions | closed |
| T-01-02 | Elevation | Utility/client launch | high | mitigate | UtilityLaunchPreparation checks fixed full target; launcher UseShellExecute=false; ExchangeProcess.BuildClientStartInfo has four ArgumentList entries; launcher and argument regressions | closed |
| T-01-03 | Information disclosure | HTTP projection | high | mitigate | LaunchResponse/LaunchDefaults explicit public fields; private credential storage; AssertSafe and exact response-field tests | closed |
| T-01-04 | Tampering | Shared snapshot | high | mitigate | Shared loader, ReadOnlyDictionary copy, alias removal/pinning; actual child mutation tracer and pure snapshot tests | closed |
| T-01-05 | Denial of service | Test processes | high | mitigate | HarmlessUtility 30-second lifetime; owned pipe/PID fixtures with 10-second readiness and 5-second cleanup limits | closed |
| T-01-06 | Spoofing | Caller authentication | high | mitigate | Exactly one header value; fixed-time hashed comparison; uniform challenge; malformed-body, duplicate-key and live-child denial tests | closed |
| T-01-07 | Elevation | Startup configuration | high | mitigate | ApiOptions.ValidateKey before listening; owned API subprocess JSON/environment precedence and blank-key refusal tests | closed |
| T-01-08 | Tampering | Deployment validation | high | mitigate | Required utility files/default client validated without orchestration, rechecked per authorized request; startup/mutation matrix | closed |
| T-01-09 | Information disclosure | Error boundary | high | mitigate | UtilityLaunchException stores safe categories without inner exceptions; ApiProblem and middleware log only stable codes; Development sentinel regression | closed |
| T-01-10 | Denial of service | Immediate launch failure | medium | mitigate | Start throws safe category on OS error/null process; no exit/readiness wait; invalid executable, injected failure and immediate-exit tests | closed |
| T-01-11 | Tampering | Blank binding/pinning | high | mitigate | Controller normalizes all blank inputs to shared resolver; caller override rejected; blank/unknown-field and normalized-alias tests | closed |
| T-01-12 | Information disclosure | Observations/defaults | high | mitigate | Exact six-field response allowlist; helper emits credential-match boolean only; synthetic sentinel checks | closed |
| T-01-13 | Tampering | Concurrent launch state | high | mitigate | New ProcessStartInfo for each call; snapshot dictionaries copied; concurrent response-to-pipe/PID/default correlation test | closed |
| T-01-14 | Denial of service | Overlap admission | high | mitigate | No registry, admission semaphore, queue or completion wait; second response arrives before either child is released | closed |
| T-01-15 | Denial of service | Existing external lifecycle | medium | accept | D-12/D-13 and operator guide explicitly limit overlap to API admission; accepted risk below | closed |
| T-01-16 | Elevation | Publish smoke | high | mitigate | DeploymentContractTests owns only dotnet publish processes and verified unique temp subtree; filename-only assertions, 20/50-second deadlines, no output execution | closed |
| T-01-SC | Tampering | Dependencies | high | mitigate | Existing packages retained; user-requested Swagger addition uses fixed official Swashbuckle.AspNetCore 10.3.1 with net8.0 dependency group; no arbitrary install scripts | closed |

T-01-SC repeats across all three plans and is counted once. The original no-new-package planning baseline was amended by the user's Swagger request. Package identity and .NET 8 dependency group were checked against the [official NuGet listing](https://www.nuget.org/packages/Swashbuckle.AspNetCore/10.3.1). This provenance check is not a transitive vulnerability scan.

## Accepted Risks Log

| Risk ID | Threat Ref | Rationale | Accepted By | Date |
| --- | --- | --- | --- | --- |
| R-01 | T-01-15 | Fixed external events and broad ExchangeClient cleanup can interfere between real utility instances. User approved API overlap admission without claiming independent concurrent exchanges; lifecycle redesign is outside Phase 1. | User decisions D-12/D-13 in 01-CONTEXT.md | 2026-10-31 |

No additional acceptance or security exception was inferred from the UAT pass. HTTPS, process identity, filesystem ACLs and external-client correctness remain operator/environment obligations described in the guide.

## Security Audit Trail

| Audit Date | Threats Total | Closed | Open | Run By |
| --- | --- | --- | --- | --- |
| 2026-11-02 | 17 | 17 | 0 | Inline GSD secure-phase, ASVS L1 |

## Sign-Off

- [x] All declared threats have a disposition and implementation/documented acceptance evidence.
- [x] Existing accepted concurrency risk is recorded without expanding its scope.
- [x] threats_open is zero at the configured high blocking threshold.
- [x] L1 verified status recorded; no production exchange or installed-client cleanup executed.

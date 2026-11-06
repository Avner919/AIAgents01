# Phase 2: Blazor Administrator UI - Pattern Map

**Mapped:** 2026-11-06
**Scope:** Proposed paths below are planning assignments, not existing implementation. Research was intentionally skipped; rendering mode and browser-session mechanism still need an explicit plan decision.
**Tracked-source gate:** All existing analog paths below were confirmed with `git ls-files`. No runtime mirrors are used.

## File Classification

| New/Modified File | Role | Data Flow | Closest Analog | Match Quality |
|---|---|---|---|---|
| `Exchange.Api/ApiApplication.cs` | config | request-response | same file | exact |
| `Exchange.Api/Exchange.Api.csproj` | config | batch | same file | exact |
| `Exchange.Api/Components/App.razor`, `Routes.razor`, `_Imports.razor` | component | request-response | none | none |
| `Exchange.Api/Components/Pages/Admin.razor` | component | event-driven | none | none |
| `Exchange.Api/Components/Layout/MainLayout.razor`, `Exchange.Api/wwwroot/admin.css` | component | transform | none | none |
| `Exchange.Api/Authentication/AdminSession.cs` (provisional) | service | event-driven | `Authentication/ApiKeyAuthenticationHandler.cs` | partial |
| `Exchange.Api/Controllers/AdminSessionController.cs` (if HTTP session endpoints selected) | controller | request-response | `Controllers/ExchangeController.cs` | role-match |
| `Exchange.Api/Services/AdminApiClient.cs` (provisional transport) | service | request-response | `Tests/SwaggerTests.cs` | partial |
| `Exchange.Api/Contracts/LaunchResponse.cs`, `LaunchRequest.cs` | model | transform | same files; reuse unchanged | exact |
| `Tests/AdminUiTests.cs`, `AdminSessionTests.cs`, `AdminApiClientTests.cs` | test | request-response / event-driven | `Tests/SwaggerTests.cs`, `Tests/Fixtures/ApiHostFixture.cs` | role-match |
| `Tests/SwaggerTests.cs` | test | request-response | same file | exact |
| `Exchange.Api/Properties/launchSettings.json` | config | batch | existing tracked file | existing integration target |
| `docs/exchange-api.md`, `Tests/README.md` | utility (documentation) | transform | existing operator/test documentation | existing integration targets |

Names for new session/transport files are provisional. Do not create unused layers merely to match this inventory. There is no authored Blazor component or browser-session implementation to copy.

## Pattern Assignments

### Host and routing
**Analog:** `Exchange.Api/ApiApplication.cs`, lines 16–23, 41–48, 89–98.
```csharp
builder.Services.AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, _ => { });
builder.Services.AddAuthorization();
// Existing pipeline:
app.UseAuthentication();
app.UseAuthorization();
app.UseSwagger();
```
Add the selected Blazor registrations and endpoints in this composition root. Keep `customize?.Invoke(builder)` before `builder.Build()` for fixture injection. Swagger UI explicitly uses `RoutePrefix = string.Empty` (lines 92–96); preserve `/`, `/index.js`, and `/swagger/v1/swagger.json`. Avoid a catch-all UI route that captures API or Swagger requests. The existing SDK is `Microsoft.NET.Sdk.Web`, targeting `net8.0` (`Exchange.Api.csproj`, lines 1–5). Preserve its separate utility publish exclusions (lines 11–22).

### Authentication and safe sign-in
**Analog:** `Exchange.Api/Authentication/ApiKeyAuthenticationHandler.cs`, lines 21–30, 33–37.
```csharp
var valid = Request.Headers.TryGetValue("X-Api-Key", out var values) && values.Count == 1
    && !string.IsNullOrWhiteSpace(values[0])
    && CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(values[0]!)),
        SHA256.HashData(Encoding.UTF8.GetBytes(apiOptions.ApiKey)));
```
Reuse the existing single-header/key comparison and generic 401 boundary. A new safe validation endpoint can follow the controller attributes below, without calling launch preparation or `IUtilityProcessLauncher`. Explicitly preserve API-key authentication if another scheme is introduced; changing the default scheme can silently alter existing `[Authorize]` behavior. Session storage, refresh/reconnect handling, antiforgery if cookies are selected, and browser close semantics require new design; the handler supplies no browser session. Do not persist the key in URLs, published content, logs, or diagnostics.

### Launch transport and DTOs
**Analog:** `Exchange.Api/Controllers/ExchangeController.cs`, lines 10–15, 27–31.
```csharp
[ApiController]
[Authorize]
[Route("admin/exchanges")]
// Inside the POST action:
var snapshot = preparation.Prepare();
var pid = launcher.Start(snapshot);
```
The UI must issue one authenticated POST per explicit click and consume the existing contract, rather than implement another launcher. `LaunchResponse.cs`, lines 3–6:
```csharp
public sealed record LaunchDefaults(string ClientFileName, string ClientExecutablePath,
    string ClientWorkingDirectory, string InputDirectory, string OutputDirectory, int TimeoutMilliseconds);
public sealed record LaunchResponse(int ProcessId, LaunchDefaults Defaults);
```
Render all six values, preserving empty directory strings. `LaunchRequest.cs`, lines 3–5, contains the optional client override; the controller rejects nonblank overrides (lines 23–25), so send an empty default request. PID acknowledges creation only. The process boundary immediately returns `process.Id` (`UtilityProcessLauncher.cs`, lines 51–52); no completion polling or server-wide gate belongs in this UI.

### Errors and UI state
**Analog:** `Exchange.Api/ApiProblem.cs`, lines 7–20; `ApiApplication.cs`, lines 73–86.
```csharp
return new ProblemDetails { Status = status, Title = title, Extensions = { ["code"] = code } };
```
Consume safe `status`, `title`, and `code`; never expose exception text or arbitrary raw response bodies. Treat 401 separately: clear session and results. Keep a successful result labeled Previous launch while pending, disable only the pending button, and make a failed latest outcome unambiguous. For timeout/connection loss show exactly: "Launch status unknown. The process may have started. Check before trying again." Never automatically retry the POST. There is no existing UI state-machine analog.

### Isolated tests
**Analogs:** `Tests/SwaggerTests.cs`, lines 16–24, 42–46; `Tests/Fixtures/ApiHostFixture.cs`, lines 31–56, 185–200.
```csharp
using var deployment = new UtilityDeploymentFixture();
var launcher = new CountingLauncher();
await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher);
using var response = await host.Client.GetAsync("/");
Assert.Equal(HttpStatusCode.OK, response.StatusCode);
Assert.Equal(0, launcher.Calls);
```
Use the fixture's in-memory synthetic configuration, loopback ephemeral port, injectable launcher, and bounded lifecycle. `CountingLauncher` returns synthetic PID 42 without starting a child. Prove page loading and sign-in cause zero launches; cover 401 clearing, six fields, pending disable, retained previous result, manual retry, and ambiguous transport outcomes. HTTP HTML checks alone cannot prove interactive behavior: select a component/browser harness explicitly. Preserve existing Swagger contract assertions. Tests use system-first usings, `Exchange.Tests`, xUnit `[Fact]`/`[Theory]`, async `Task` names ending in `Async`, and deterministic waits. Validate implementation with `dotnet test AIPractice1.slnx`.

## Shared Patterns and Integration Constraints

- C# uses four spaces, Allman braces, block namespaces, UTF-8 and CRLF. Existing API imports group system, project, then Microsoft namespaces with blank separators.
- Keep the one-app `/admin` UI and `/` Swagger layout; IDE startup must open `/admin` on loopback port 5080. Only the launch URL needs changing in the existing launch profile; do not copy deployment settings or credentials.
- Extend operator instructions with browser-session behavior, startup, authentication, PID meaning, and uncertain-status guidance. Preserve separate API/utility deployment.
- No source edits, settings reads, process launches, or tests were performed for this documentation-only mapping.

## No Analog Found

Blazor root/routes/layout/page, CSS design, browser-session lifecycle, interactive component testing, and a production HTTP transport have no close existing implementation. Planner must choose their concrete implementation within `02-CONTEXT.md`; do not treat the partial authentication/test-client matches as complete production patterns.

## Metadata

**Search scope:** tracked `Exchange.Api/`, `Tests/`, project skill indexes, and phase context. Concrete extraction focused on host, authentication, controller/DTO, process boundary, problem envelope, fixture, and Swagger coverage. No RESEARCH.md was available by user decision.

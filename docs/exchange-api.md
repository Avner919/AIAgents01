# Exchange Admin API

For an API/UI-only Linux container on Docker Desktop Kubernetes, see
[the local container deployment guide](docker-desktop-kubernetes.md). That configuration sets
`AdminApi:EnableExchange=false`; authentication stays enabled and launch requests return HTTP 503
with code `exchange_disabled`. The Windows deployment below keeps exchange enabled by default.

Publish the utility and API from the same revision into separate folders, from the repository root:

```powershell
dotnet publish Exchange/Exchange.csproj -c Release -o .artifacts/publish/utility
dotnet publish Exchange.Api/Exchange.Api.csproj -c Release -o .artifacts/publish/api
```

The utility folder must contain `Exchange.exe`, its DLL/deps/runtimeconfig and dependencies, `embeddedsettings.json`, `appsettings.json`, and `exchangeNlog.config`. Configure the external client and exchange directories there. Publishing uses the repository's existing utility configuration assets; the operator maintains deployment credentials. Do not commit deployment secrets or print their contents.

The API publish excludes the referenced utility's JSON and NLog deployment files. Its own API configuration belongs in the API folder; utility settings remain in the separate utility folder. This avoids colliding `appsettings.json` publish destinations.

The API runs manually as a Windows console application. Use `Exchange.Api/appsettings.example.json` as the shape for deployment-managed API configuration. Supply a real key manually through deployment configuration or `AdminApi__ApiKey` in the launching process environment. Set `AdminApi__UtilityPath` to the full separately published `Exchange.exe` path. Environment variables override JSON. No agent edits to protected environment files are needed; the application does not load dotenv files.

For a local console deployment, run from the published API folder:

```powershell
.\Exchange.Api.exe --urls http://127.0.0.1:5080
```

Stop the API with Ctrl+C. Configure HTTPS before sending API keys across a remote network. The process identity needs read/execute access to the utility/client, access to exchange folders, Windows events and the existing log location. Startup refuses a missing/blank server key, invalid utility target, or missing/invalid required utility configuration. Startup checks inspect configuration; they do not run exchange.

Open `http://127.0.0.1:5080/admin` for the administrator UI. The launch profile opens `/admin` automatically. Swagger remains at `http://127.0.0.1:5080/` in both Development and Production; its OpenAPI document is at `/swagger/v1/swagger.json`. Use **Authorize** there to supply `X-Api-Key`; the configured key is never embedded in published UI content or the document. Opening a page or signing in does not launch the utility. Executing an authenticated launch does initiate it.

## Administrator UI

The supported UI deployment is one Exchange.Api app on this computer, listening on `http://127.0.0.1:5080`. The server-side UI client uses that fixed loopback origin with a 10-second request deadline; it does not derive a destination from Host/forwarded headers, follow redirects, use a proxy, or retry automatically. Changing the listener port requires adapting that fixed UI origin as well; ordinary external API callers can still use their configured listener. Remote/network UI deployment is outside this phase.

Enter the existing API key in the password field and select **Sign in**. The read-only `GET /admin/session` checks the key using the existing API authentication and returns 204 or generic 401 with no process launch. No separate accounts or Remember me option exist. The launch controls and a small **API documentation** link appear only after successful sign-in.

The key stays in private server-circuit memory and this tab's `sessionStorage`, not localStorage, persistent cookies, URLs, published HTML, diagnostics or logs. Refresh validates the stored key again without launching and clears previous results. A transient disconnect can reconnect to the same retained circuit for up to 30 seconds without a new launch. A fresh page session requires sign-in. Browser restore or tab duplication may preserve/copy a page session, so closing/reopening a browser is not a guaranteed erasure mechanism. Select **Sign out** to clear the stored key and visible results. Rejected keys do the same automatically. If storage cannot be cleared, close the tab as instructed. Origin-local scripts can access sessionStorage; this UI loads no third-party scripts or remote assets.

**Start exchange** immediately submits one default launch, with no confirmation dialog. Its button is disabled only while that request is pending. After acknowledgment, another exchange may be started while the earlier process is still running. The PID confirms process creation only, not readiness, completed exchange or success. API admission of overlapping launches does not guarantee isolated external exchanges.

The result table displays the PID and all six non-secret effective defaults. Input/output directories may be visibly blank and are not replaced with invented paths. The last successful result stays labeled **Previous launch** during a later request or after its failure; only a new successful acknowledgment replaces it. Latest failures are displayed separately with **Diagnostic details** limited to HTTP status and a recognized safe code.

Timeout, lost connection or unreadable/invalid acknowledgment shows: **Launch status unknown. The process may have started. Check before trying again.** There is no automatic retry. Verify the situation before a new deliberate launch click. Sign-in failures never initiate a launch.

## Default launch

```http
POST /admin/exchanges HTTP/1.1
Host: 127.0.0.1:5080
X-Api-Key: <redacted>
Content-Type: application/json

{}
```

Success is HTTP 200 with this shape (paths and PID below are synthetic):

```json
{
  "processId": 12345,
  "defaults": {
    "clientFileName": "ExchangeClient.exe",
    "clientExecutablePath": "C:\\ExchangeUtility\\client\\ExchangeClient.exe",
    "clientWorkingDirectory": "C:\\ExchangeUtility\\client",
    "inputDirectory": "C:\\ExchangeUtility\\input",
    "outputDirectory": "C:\\ExchangeUtility\\output",
    "timeoutMilliseconds": 30000
  }
}
```

No body, JSON `null`, `{}`, and a null, empty or whitespace-only `exchangeProcessFileName` select the same defaults. Nonblank executable input returns HTTP 400 `unsupported_client_override` in this phase; explicit client selection belongs to Phase 3. The request never changes the configured utility target.

The PID acknowledges OS process creation immediately. It does not confirm readiness, completion or exchange success; later utility failure cannot change the launch response. Each accepted request creates a process. Overlapping launches are admitted, but existing fixed named events and broad client-process cleanup can interfere with concurrent real exchanges. Independent exchange isolation is not guaranteed. There is no queue, status/history endpoint or completion wait.

## Effective configuration and errors

Default definitions remain in `ExchangeProcess`. Settings load from the utility folder's required `embeddedsettings.json`, then `appsettings.json`, then inherited environment overrides. The utility process runs with that folder as its working directory. The client working directory is resolved separately from `Exchange:AgentCatalog`. Relative client and input/output paths resolve against the utility folder.

Input and output directories may remain blank. Empty, whitespace-only or null configured input/output values resolve to empty strings, are reported as blank, and are passed as two empty client arguments. The API does not replace them with a folder or create directories. The external client determines how it handles those empty arguments.

Each request captures settings once and pins the consumed values into that child's environment. The six response fields describe that snapshot. Files must remain present and parseable during child startup; pinning values does not repair missing or malformed files. Credentials are never response fields or API child command arguments.

The utility loader ignores `appsettings.Development.json`. Consumed environment keys accept colon or double-underscore separators; a launch removes colliding aliases before pinning its captured values. A later valid configuration edit does not change those pinned values. Caller-supplied unknown fields do not override utility settings. Each overlapping request gets its own snapshot and PID; response arrival order is unspecified, and identical requests create separate processes.

Errors use sanitized ProblemDetails with a `code` field:

| HTTP | Code | Meaning |
|---|---|---|
| 401 | unauthorized | Missing or invalid caller key; identical generic response |
| 400 | invalid_request | Invalid JSON or request shape |
| 400 | unsupported_client_override | Nonblank client selection is unavailable in Phase 1 |
| 503 | utility_unavailable | Utility executable or required deployment asset is unavailable |
| 503 | client_executable_invalid | Default client executable or working directory is unavailable |
| 503 | exchange_configuration_invalid | Exchange configuration cannot be parsed or resolved |
| 500 | utility_start_failed | Immediate OS process creation failed |
| 500 | internal_error | Unexpected failure; details are withheld in every hosting environment |

Errors do not echo keys, credentials, request values, raw parser errors or process-start exceptions. Correct deployment issues and retry explicitly. A returned PID remains a successful creation acknowledgement even if the child exits quickly.

## Verification

Run `dotnet test AIPractice1.slnx` from the repository root. New tests use synthetic configuration and harmless test-owned executables with bounded readiness/release and owned-PID cleanup. Never run a successful real exchange as a routine smoke test: startup and cleanup can terminate installed clients. Real exchange requires a separately authorized environment.

After the test build restores dependencies, the publish smoke test runs these commands into unique temporary folders with a 20-second deadline per publish and a 50-second total deadline:

```powershell
dotnet publish Exchange/Exchange.csproj --no-restore -c Release -o <temporary-utility-folder>
dotnet publish Exchange.Api/Exchange.Api.csproj --no-restore -c Release -o <temporary-api-folder>
```

It checks required filenames and starts the published API with unique test-owned synthetic configuration and its published web root. It fetches the administrator page, CSS, Blazor bootstrap and existing Swagger routes, and checks read-only valid/invalid key validation. It makes no launch POST and never executes the published real utility. Outputs and the owned API process are cleaned up. These checks prove packaging and API launch admission, not successful real exchange or concurrent external-client isolation.

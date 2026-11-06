# Tests

Run from the repository root:

```powershell
dotnet test AIPractice1.slnx
```

Alternatively, use `dotnet test Tests/Exchange.Tests.csproj` with an SDK that does not support `.slnx`.

The xUnit end-to-end test launches the actual Exchange executable with malformed configuration in a unique temporary directory. It checks exit code 99 and configuration diagnostics on stderr. It supplies its own settings and logging configuration, so no external exchange client is started or stopped. The child process has a 30-second deadline and temporary files are cleaned up.

Successful exchange with the external Windows client requires a separately authorized integration environment.

The admin API tests use a real loopback HTTP server and synthetic configuration. Authentication tests substitute a counting launcher and assert that rejected requests launch nothing. The default-launch tracer and launcher test start only `HarmlessUtility.exe`, staged under its original name with no deployment settings. A named pipe reports safe settings and the owned PID, and the test verifies the HTTP response arrives before releasing the child. All waits and owned-process cleanup are bounded. Tests never use installed-client names for cleanup or change the host's global environment/working directory.

Four pure `ExchangeClientStartInfoTests` cases inspect ordered `ArgumentList` values, including paths/credentials containing spaces. They do not start a process or construct exchange orchestration. See [the operator guide](../docs/exchange-api.md) for configuration and request/response examples.

## Blazor administrator UI

Run `dotnet test Tests/Exchange.Tests.csproj --filter FullyQualifiedName~Admin` for the UI groups. The package-free `AdminComponentRenderer` dispatches rendered form/button events and normal lifecycle callbacks, with deterministic JS storage and bounded HTTP gates. The tracer uses the actual loopback API and counting launcher; repeat-admission tests start only harmless owned children. Session tests cover restore, rejection, sign-out, storage failure and late-response races. Feedback tests cover pending duplicates, previous results, safe details and uncertain outcomes without retries. Registered-transport checks use real loopback redirect listeners and synthetic key/log sentinels.

`DeploymentContractTests` publishes both apps with the existing 20-second subprocess / 50-second total limits. It runs only the published API with synthetic settings in a unique test folder, fetches published CSS/framework/admin/Swagger assets and validates keys read-only. It never runs the published exchange utility or uses local deployment settings. The final required check remains `dotnet test AIPractice1.slnx`.

For browser UAT, use an explicitly isolated API deployment configured to the staged harmless utility and test-owned directories, never the real Exchange.exe or installed clients. Bind it to `127.0.0.1:5080`, open `/admin`, and use only its synthetic test key. Check sign-in, one launch, all six defaults including blank directories, sign-out, refresh and a new page session. At 360px and desktop widths inspect keyboard focus, password masking, path wrapping and the documentation link to `/`. Check pending Previous launch and error/unknown-outcome feedback with controlled test responses. Release/stop only the owned fixture processes afterward. Browser restore/duplicate-tab may retain sessionStorage; explicit sign-out is the clearing action. The operator guide documents the complete session and retry contract.

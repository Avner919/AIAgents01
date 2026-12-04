using System.Net;

using Exchange.Api;
using Exchange.Api.Services;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

using Xunit;

namespace Exchange.Tests.Fixtures
{
    public sealed class AdminBrowserFixture : IAsyncLifetime
    {
        private IPlaywright? _playwright;
        public IBrowser Browser { get; private set; } = null!;

        public async Task InitializeAsync()
        {
            _playwright = await Playwright.CreateAsync();
            try
            {
                Browser = await _playwright.Chromium.LaunchAsync(new() { Headless = true, Timeout = 15000 });
            }
            catch
            {
                _playwright.Dispose();
                throw;
            }
        }

        public async Task DisposeAsync()
        {
            try
            {
                if (Browser != null) { await Browser.DisposeAsync(); }
            }
            finally { _playwright?.Dispose(); }
        }
    }

    // Each test owns a real HTTP server, browser profile and synthetic configuration.
    public sealed class AdminBrowserHost : IAsyncDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "Exchange.Browser.Tests", Guid.NewGuid().ToString("N"));
        private readonly TaskCompletionSource _launchEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _releaseLaunch = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private WebApplication? _app;
        private IBrowserContext? _context;
        private int _launchRequests;
        private int _sessionRequests;
        public const string Key = "browser-only-synthetic-key";
        public IPage Page { get; private set; } = null!;
        public int LaunchRequests => Volatile.Read(ref _launchRequests);
        public int SessionRequests => Volatile.Read(ref _sessionRequests);
        public Task LaunchEntered => _launchEntered.Task;

        public static async Task<AdminBrowserHost> StartAsync(IBrowser browser, bool holdLaunch = false)
        {
            var host = new AdminBrowserHost();
            try
            {
                Directory.CreateDirectory(host._directory);
                Uri? address = null;
                var webRoot = Path.Combine(AdminUiHostingTests.Repository(), "Exchange.Api", "wwwroot");
                host._app = ApiApplication.Build(["--contentRoot", host._directory, "--webroot", webRoot], builder =>
                {
                    builder.Configuration.Sources.Clear();
                    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["AdminApi:ApiKey"] = Key,
                        ["AdminApi:EnableExchange"] = "false",
                        ["AdminApi:UtilityPath"] = ""
                    });
                    builder.Logging.ClearProviders();
                    builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
                    builder.Services.AddHttpClient<AdminApiClient>(client => client.BaseAddress = address!);
                    // Fail closed even if launch admission regresses; no OS process can be started.
                    builder.Services.AddSingleton<IUtilityProcessLauncher>(new ForbiddenBrowserLauncher());
                });
                host._app.Use(async (context, next) =>
                {
                    if (context.Request.Path == "/admin/session")
                    {
                        Interlocked.Increment(ref host._sessionRequests);
                    }
                    if (context.Request.Method == "POST" && context.Request.Path == "/admin/exchanges")
                    {
                        Interlocked.Increment(ref host._launchRequests);
                        host._launchEntered.TrySetResult();
                        if (holdLaunch)
                        {
                            await host._releaseLaunch.Task.WaitAsync(TimeSpan.FromSeconds(8), context.RequestAborted);
                        }
                    }
                    await next(context);
                });
                await host._app.StartAsync().WaitAsync(TimeSpan.FromSeconds(10));
                var endpoint = host._app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
                address = new Uri(endpoint + "/");
                host._context = await browser.NewContextAsync(new() { BaseURL = address.ToString() });
                host._context.SetDefaultTimeout(10000);
                host.Page = await host._context.NewPageAsync();
                await host.Page.GotoAsync("admin");
                await Assertions.Expect(host.Page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true })).ToBeEnabledAsync();
                return host;
            }
            catch
            {
                await host.DisposeAsync();
                throw;
            }
        }

        public void ReleaseLaunch() => _releaseLaunch.TrySetResult();

        public async Task SignInAsync(string key = Key)
        {
            await Page.GetByLabel("API key", new() { Exact = true }).FillAsync(key);
            await Page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true }).ClickAsync();
        }

        public async ValueTask DisposeAsync()
        {
            ReleaseLaunch();
            try
            {
                if (_context != null) { await _context.DisposeAsync(); }
            }
            finally
            {
                if (_app != null)
                {
                    try
                    {
                        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                        await _app.StopAsync(deadline.Token);
                    }
                    finally { await _app.DisposeAsync(); }
                }
                if (Directory.Exists(_directory)) { Directory.Delete(_directory, recursive: true); }
            }
        }

        private sealed class ForbiddenBrowserLauncher : IUtilityProcessLauncher
        {
            public int Start(UtilityLaunchSnapshot snapshot) => throw new InvalidOperationException("Browser tests must never launch a utility.");
        }
    }
}
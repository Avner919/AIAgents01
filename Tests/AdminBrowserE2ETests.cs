using Exchange.Tests.Fixtures;

using Microsoft.Playwright;

using Xunit;

using static Microsoft.Playwright.Assertions;

namespace Exchange.Tests
{
    [Trait("Category", "BrowserE2E")]
    public sealed class AdminBrowserE2ETests(AdminBrowserFixture browser) : IClassFixture<AdminBrowserFixture>
    {
        [Fact]
        public async Task SignIn_ValidKey_ShowsControlsWithoutLaunchingAsync()
        {
            await using var host = await AdminBrowserHost.StartAsync(browser.Browser);
            await host.SignInAsync();

            await Expect(host.Page.GetByRole(AriaRole.Button, new() { Name = "Start exchange", Exact = true })).ToBeVisibleAsync();
            await Expect(host.Page.GetByRole(AriaRole.Button, new() { Name = "Sign out", Exact = true })).ToBeVisibleAsync();
            await Expect(host.Page.GetByLabel("API key", new() { Exact = true })).ToHaveCountAsync(0);
            Assert.Equal(1, host.SessionRequests);
            Assert.Equal(0, host.LaunchRequests);
        }

        [Fact]
        public async Task SignIn_InvalidKey_ShowsErrorAndKeepsControlsHiddenAsync()
        {
            await using var host = await AdminBrowserHost.StartAsync(browser.Browser);
            await host.SignInAsync("wrong-browser-key");

            await Expect(host.Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Authentication required");
            await Expect(host.Page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true })).ToBeEnabledAsync();
            await Expect(host.Page.GetByRole(AriaRole.Button, new() { Name = "Start exchange", Exact = true })).ToHaveCountAsync(0);
            Assert.Null(await host.Page.EvaluateAsync<string?>("sessionStorage.getItem('exchange.admin.apiKey')"));
            Assert.Equal(0, host.LaunchRequests);
        }

        [Fact]
        public async Task SignOut_AfterSignIn_ClearsSessionAcrossReloadAsync()
        {
            await using var host = await AdminBrowserHost.StartAsync(browser.Browser);
            await host.SignInAsync();
            var signOut = host.Page.GetByRole(AriaRole.Button, new() { Name = "Sign out", Exact = true });
            await Expect(signOut).ToBeVisibleAsync();
            Assert.NotNull(await host.Page.EvaluateAsync<string?>("sessionStorage.getItem('exchange.admin.apiKey')"));
            await signOut.ClickAsync();

            await Expect(host.Page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true })).ToBeEnabledAsync();
            await host.Page.WaitForFunctionAsync("sessionStorage.getItem('exchange.admin.apiKey') === null");
            await host.Page.ReloadAsync();
            await Expect(host.Page.GetByRole(AriaRole.Button, new() { Name = "Sign in", Exact = true })).ToBeEnabledAsync();
            Assert.Null(await host.Page.EvaluateAsync<string?>("sessionStorage.getItem('exchange.admin.apiKey')"));
            await Expect(host.Page.GetByRole(AriaRole.Button, new() { Name = "Start exchange", Exact = true })).ToHaveCountAsync(0);
            Assert.Equal(1, host.SessionRequests);
            Assert.Equal(0, host.LaunchRequests);
        }

        [Fact]
        public async Task WebOnly_Launch_ShowsDisabledExecutionWithoutProcessResultAsync()
        {
            await using var host = await AdminBrowserHost.StartAsync(browser.Browser);
            await host.SignInAsync();
            var start = host.Page.GetByRole(AriaRole.Button, new() { Name = "Start exchange", Exact = true });
            await start.ClickAsync();

            await Expect(host.Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Exchange execution is disabled");
            await host.Page.GetByText("Diagnostic details", new() { Exact = true }).ClickAsync();
            await Expect(host.Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("HTTP status: 503");
            await Expect(host.Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("exchange_disabled");
            await Expect(host.Page.GetByRole(AriaRole.Heading, new() { Name = "Process started", Exact = true })).ToHaveCountAsync(0);
            await Expect(host.Page.GetByRole(AriaRole.Table)).ToHaveCountAsync(0);
            await Expect(start).ToBeEnabledAsync();
            Assert.Equal(1, host.LaunchRequests);
        }

        [Fact]
        public async Task DoubleClick_WhileLaunchPending_SendsOnlyOneLaunchRequestAsync()
        {
            await using var host = await AdminBrowserHost.StartAsync(browser.Browser, holdLaunch: true);
            await host.SignInAsync();
            var start = host.Page.GetByRole(AriaRole.Button, new() { Name = "Start exchange", Exact = true });
            await start.DblClickAsync();
            await host.LaunchEntered.WaitAsync(TimeSpan.FromSeconds(5));

            await Expect(start).ToBeDisabledAsync();
            await Expect(host.Page.GetByRole(AriaRole.Status)).ToContainTextAsync("Starting process");
            Assert.Equal(1, host.LaunchRequests);
            host.ReleaseLaunch();
            await Expect(host.Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Exchange execution is disabled");
            await Expect(start).ToBeEnabledAsync();
            Assert.Equal(1, host.LaunchRequests);
        }
    }
}
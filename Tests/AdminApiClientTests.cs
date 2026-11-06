using System.Net;

using Exchange.Api.Services;
using Exchange.Tests.Fixtures;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Xunit;

namespace Exchange.Tests
{
    public class AdminApiClientTests
    {
        [Theory]
        [InlineData("http://example.invalid/")]
        [InlineData("https://127.0.0.1/")]
        [InlineData("http://127.0.0.1/path/")]
        [InlineData("http://user@127.0.0.1/")]
        [InlineData("http://127.0.0.1/?destination=other")]
        public void UnsafeDestination_IsRefusedBeforeSending(string address)
        {
            var calls = 0;
            using var client = new HttpClient(new AdminTestHttp(_ =>
            {
                calls++;
                return Task.FromResult(AdminTestHttp.Success());
            }));
            client.BaseAddress = new Uri(address);
            Assert.Throws<ArgumentException>(() => new AdminApiClient(client));
            Assert.Equal(0, calls);
        }

        [Fact]
        public async Task ConcurrentUiRequests_KeepKeysAndAcknowledgementsSeparateAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher);
            var api = new AdminApiClient(host.Client);
            var results = await Task.WhenAll(api.LaunchAsync(ApiHostFixture.Key), api.LaunchAsync("wrong-synthetic-key"));
            Assert.Equal(AdminApiStatus.Success, results[0].Status);
            Assert.Equal(AdminApiStatus.Unauthorized, results[1].Status);
            Assert.Equal(1, launcher.Calls);
            Assert.False(host.Client.DefaultRequestHeaders.Contains("X-Api-Key"));

            await using var first = await AdminComponentRenderer.CreateAsync(api);
            await using var second = await AdminComponentRenderer.CreateAsync(api);
            await Task.WhenAll(first.SignInAsync(ApiHostFixture.Key), second.SignInAsync(ApiHostFixture.Key));
            await Task.WhenAll(first.ClickAsync("Start exchange"), second.ClickAsync("Start exchange"));
            Assert.Equal(3, launcher.Calls);
            Assert.Contains("42", first.Text);
            Assert.Contains("42", second.Text);
        }

        [Fact]
        public async Task AnotherUiLaunch_IsAcknowledgedBeforeOwnedChildExitAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var firstChild = new OwnedChildFixture();
            await using var secondChild = new OwnedChildFixture();
            var calls = 0;
            var captures = 0;
            var launcher = new CountingLauncher
            {
                Inner = new UiOwnedLauncher(() => Interlocked.Increment(ref calls) == 1 ? firstChild : secondChild)
            };
            await using var host = await ApiHostFixture.StartAsync(deployment,
                () => deployment.EnvironmentValues(Interlocked.Increment(ref captures) <= 2 ? firstChild.PipeName : secondChild.PipeName), launcher);
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(host.Client));
            await page.SignInAsync(ApiHostFixture.Key);
            await page.ClickAsync("Start exchange");
            await firstChild.ReadObservationAsync();
            Assert.True(firstChild.IsAlive);
            await page.ClickAsync("Start exchange");
            await secondChild.ReadObservationAsync();
            Assert.True(firstChild.IsAlive);
            Assert.True(secondChild.IsAlive);
            Assert.Equal(2, launcher.Calls);
        }

        [Fact]
        public async Task RegisteredTransport_DoesNotFollowRedirectsOrLogKeyAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var targetCalls = 0;
            await using var target = await LoopbackServer.StartAsync(deployment.DirectoryPath, context =>
            {
                Interlocked.Increment(ref targetCalls);
                context.Response.StatusCode = 204;
                return Task.CompletedTask;
            });
            await using var redirect = await LoopbackServer.StartAsync(deployment.DirectoryPath, context =>
            {
                context.Response.StatusCode = 307;
                context.Response.Headers.Location = target.Address + "admin/session";
                return Task.CompletedTask;
            });
            using var logs = new CapturedApiLogs();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: new CountingLauncher(), configure: builder =>
            {
                builder.Services.AddHttpClient<AdminApiClient>(client => client.BaseAddress = new Uri(redirect.Address));
                builder.Logging.AddProvider(logs);
            });
            var api = host.Services.GetRequiredService<AdminApiClient>();
            var result = await api.ValidateKeyAsync("credential-sentinel-for-redirection");
            Assert.Equal(AdminApiStatus.Failed, result.Status);
            Assert.Equal(0, targetCalls);
            Assert.DoesNotContain("credential-sentinel-for-redirection", logs.Text);
        }

        [Fact]
        public async Task RequestHeaders_AreSinglePerMessageEvenWhenResponsesOverlapAsync()
        {
            var seen = new List<string>();
            var both = AdminTestHttp.Signal();
            using var client = AdminTestHttp.Client(new AdminTestHttp(async request =>
            {
                lock (seen)
                {
                    seen.Add(Assert.Single(request.Headers.GetValues("X-Api-Key")));
                    if (seen.Count == 2) { both.TrySetResult(); }
                }
                await both.Task.WaitAsync(TimeSpan.FromSeconds(5));
                return AdminTestHttp.Success();
            }));
            var api = new AdminApiClient(client);
            var outcomes = await Task.WhenAll(api.LaunchAsync("first-synthetic-key"), api.LaunchAsync("second-synthetic-key"));
            Assert.All(outcomes, outcome => Assert.Equal(AdminApiStatus.Success, outcome.Status));
            Assert.Equal<string>(new[] { "first-synthetic-key", "second-synthetic-key" }, seen.Order());
        }

        private sealed class UiOwnedLauncher(Func<OwnedChildFixture> owner) : IUtilityProcessLauncher
        {
            public int Start(UtilityLaunchSnapshot snapshot)
            {
                var child = owner();
                var pid = new UtilityProcessLauncher().Start(snapshot);
                child.Attach(pid);
                return pid;
            }
        }
    }

    internal sealed class LoopbackServer(WebApplication app, string address) : IAsyncDisposable
    {
        public string Address { get; } = address.EndsWith('/') ? address : address + "/";
        public static async Task<LoopbackServer> StartAsync(string root, RequestDelegate handler)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = root, EnvironmentName = "Testing" });
            builder.Configuration.Sources.Clear();
            builder.Logging.ClearProviders();
            builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
            var app = builder.Build();
            app.Run(handler);
            await app.StartAsync().WaitAsync(TimeSpan.FromSeconds(5));
            var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
            return new LoopbackServer(app, address);
        }
        public async ValueTask DisposeAsync()
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await app.StopAsync(deadline.Token);
            await app.DisposeAsync();
        }
    }
}
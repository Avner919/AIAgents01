using System.Net;
using System.Net.Http.Json;

using Exchange.Api.Contracts;
using Exchange.Api.Services;
using Exchange.Tests.Fixtures;

using Xunit;

namespace Exchange.Tests
{
    public class AdminUiSessionTests
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task RestoredKey_IsValidatedWithoutLaunchingAsync(bool valid)
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher);
            var js = new SessionJs { Stored = valid ? ApiHostFixture.Key : "invalid-synthetic-key" };
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(host.Client), js);
            Assert.Equal(valid, page.Text.Contains("Start exchange", StringComparison.Ordinal));
            Assert.Equal(valid ? ApiHostFixture.Key : null, js.Stored);
            Assert.Equal(0, launcher.Calls);
        }

        [Fact]
        public async Task SignOut_ClearsStoredKeyAndPreviousResultAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: new CountingLauncher());
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(host.Client));
            await page.SignInAsync(ApiHostFixture.Key);
            await page.ClickAsync("Start exchange");
            Assert.Contains("42", page.Text);
            await page.ClickAsync("Sign out");
            Assert.Null(page.JS.Stored);
            Assert.DoesNotContain("42", page.Text);
            Assert.DoesNotContain("Start exchange", page.Text);
        }

        [Fact]
        public async Task RejectedLaunch_ClearsSessionAndAcknowledgementAsync()
        {
            var launches = 0;
            using var client = AdminTestHttp.Client(new AdminTestHttp(request => Task.FromResult(
                request.Method == HttpMethod.Get ? new HttpResponseMessage(HttpStatusCode.NoContent)
                : Interlocked.Increment(ref launches) == 1 ? AdminTestHttp.Success() : new(HttpStatusCode.Unauthorized))));
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(client));
            await page.SignInAsync("first-synthetic-key");
            await page.ClickAsync("Start exchange");
            await page.ClickAsync("Start exchange");
            Assert.Null(page.JS.Stored);
            Assert.DoesNotContain("42", page.Text);
            Assert.DoesNotContain("Start exchange", page.Text);
            Assert.Contains("Authentication required", page.Text);
        }

        [Fact]
        public async Task LateOldUnauthorized_DoesNotClearNewSessionAsync()
        {
            var started = AdminTestHttp.Signal();
            var response = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var client = AdminTestHttp.Client(new AdminTestHttp(request =>
            {
                if (request.Method == HttpMethod.Get) { return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)); }
                started.TrySetResult();
                return response.Task;
            }));
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(client));
            await page.SignInAsync("old-synthetic-key");
            var pending = page.ClickAsync("Start exchange");
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await page.ClickAsync("Sign out");
            await page.SignInAsync("new-synthetic-key");
            response.SetResult(new(HttpStatusCode.Unauthorized));
            await pending.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal("new-synthetic-key", page.JS.Stored);
            Assert.Contains("Start exchange", page.Text);
            Assert.DoesNotContain("Authentication required", page.Text);
        }

        [Fact]
        public async Task DelayedStorageRemoval_CannotEraseNewSignInAsync()
        {
            var started = AdminTestHttp.Signal();
            var release = AdminTestHttp.Signal();
            var js = new SessionJs
            {
                BeforeInvoke = async (identifier, _) =>
                {
                    if (identifier == "sessionStorage.removeItem")
                    {
                        started.TrySetResult();
                        await release.Task.WaitAsync(TimeSpan.FromSeconds(5));
                    }
                }
            };
            using var client = AdminTestHttp.Client(new AdminTestHttp(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent))));
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(client), js);
            await page.SignInAsync("old-synthetic-key");
            var signOut = page.ClickAsync("Sign out");
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            var newSignIn = page.SignInAsync("new-synthetic-key");
            release.TrySetResult();
            await Task.WhenAll(signOut, newSignIn).WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal("new-synthetic-key", js.Stored);
            Assert.Contains("Start exchange", page.Text);
        }

        [Fact]
        public async Task UnavailableStorage_FailsClosedWithoutLaunchingAsync()
        {
            var posts = 0;
            using var client = AdminTestHttp.Client(new AdminTestHttp(request =>
            {
                if (request.Method == HttpMethod.Post) { posts++; }
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
            }));
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(client), new SessionJs { Fail = true });
            Assert.DoesNotContain("Start exchange", page.Text);
            Assert.Contains("Close this tab", page.Text);
            Assert.Equal(0, posts);
        }

        [Fact]
        public async Task UnauthorizedValidation_IsNotCacheableAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher);
            using var response = await host.Client.GetAsync("admin/session");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
            Assert.Equal(0, launcher.Calls);
        }
    }

    internal sealed class AdminTestHttp(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
        public static HttpClient Client(HttpMessageHandler handler) => new(handler) { BaseAddress = new Uri("http://127.0.0.1:5080/") };
        public static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
        public static HttpResponseMessage Success(int pid = 42) => new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new LaunchResponse(pid, new LaunchDefaults("client.exe", "C:/test/client.exe", "C:/test", "", "", 1000)))
        };
    }
}
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Exchange.Tests.Fixtures;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using Xunit;

namespace Exchange.Tests
{
    public sealed class ExchangeApiAuthenticationTests
    {
        [Fact]
        public async Task UnauthorizedMalformedBody_ReturnsGeneric401WithoutLaunchAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher);

            using var response = await host.Client.PostAsync("/admin/exchanges", new StringContent("{broken", Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Contains("\"code\":\"unauthorized\"", await response.Content.ReadAsStringAsync());
            Assert.Equal(0, launcher.Calls);
        }

        [Fact]
        public async Task InvalidHeaders_ReturnIdenticalDenialBeforePreparationAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            using var logs = new CapturedApiLogs();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher,
                configure: b => b.Logging.AddProvider(logs));
            // Even unavailable deployment must not be inspected by unauthorized calls.
            File.Delete(deployment.UtilityPath);
            string? expected = null;
            string[][] variants = [[], ["wrong-key-sentinel"], [""], ["   "], [ApiHostFixture.Key, ApiHostFixture.Key],
                [ApiHostFixture.Key, "wrong-key-sentinel"], [ApiHostFixture.Key + ",wrong-key-sentinel"], [ApiHostFixture.Key.ToUpperInvariant()]];
            foreach (var values in variants)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "/admin/exchanges")
                {
                    Content = new StringContent("{broken", Encoding.UTF8, "application/json")
                };
                request.Headers.TryAddWithoutValidation("X-Api-Key", values);
                using var response = await host.Client.SendAsync(request);
                Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
                var body = await response.Content.ReadAsStringAsync();
                expected ??= body;
                Assert.Equal(expected, body);
                AssertSafe(body);
            }
            Assert.Equal(0, launcher.Calls);
            AssertSafe(logs.Text);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" \t ")]
        public async Task BlankServerKey_RefusesStartupWithSafeDiagnosisAsync(string? key)
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            using var logs = new CapturedApiLogs();
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => ApiHostFixture.StartAsync(deployment,
                launcher: launcher, configure: b =>
                {
                    b.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["AdminApi:ApiKey"] = key });
                    b.Logging.AddProvider(logs);
                }));
            Assert.Contains("admin_api_key_required", error.Message);
            AssertSafe(error.ToString() + logs.Text);
            Assert.Equal(0, launcher.Calls);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task OwnedApi_UsesJsonKeyAndEnvironmentPrecedenceAsync(bool useOverride)
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var api = new OwnedApiProcess();
            const string jsonKey = "json-key-sentinel";
            const string overrideKey = "environment-key-sentinel";
            await api.StartAsync(deployment, jsonKey, useOverride ? overrideKey : null);
            // Authenticated validation response proves the real handler accepted this source without spawning a child.
            api.Client.DefaultRequestHeaders.Add("X-Api-Key", useOverride ? overrideKey : jsonKey);
            using var accepted = await api.Client.PostAsJsonAsync("/admin/exchanges", new { ExchangeProcessFileName = "unsupported" });
            Assert.Equal(HttpStatusCode.BadRequest, accepted.StatusCode);
            api.Client.DefaultRequestHeaders.Remove("X-Api-Key");
            api.Client.DefaultRequestHeaders.Add("X-Api-Key", useOverride ? jsonKey : overrideKey);
            using var rejected = await api.Client.PostAsync("/admin/exchanges", new StringContent("{broken", Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
            AssertSafe(await accepted.Content.ReadAsStringAsync() + await rejected.Content.ReadAsStringAsync() + api.Logs);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task OwnedApi_BlankServerKeyRefusesToListenAsync(string? key)
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var api = new OwnedApiProcess();
            await Assert.ThrowsAsync<InvalidOperationException>(() => api.StartAsync(deployment, key));
            Assert.True(api.Logs.Contains("admin_api_key_required", StringComparison.Ordinal));
            AssertSafe(api.Logs);
        }

        [Fact]
        public async Task UnauthorizedDuringLiveLaunch_DoesNotCreateAnotherChildAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var child = new OwnedChildFixture();
            var launcher = new CountingLauncher { Inner = new Exchange.Api.Services.UtilityProcessLauncher() };
            using var logs = new CapturedApiLogs();
            await using var host = await ApiHostFixture.StartAsync(deployment, () => deployment.EnvironmentValues(child.PipeName),
                launcher, b => b.Logging.AddProvider(logs));
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);
            using var success = await host.Client.PostAsJsonAsync("/admin/exchanges", new { });
            Assert.Equal(HttpStatusCode.OK, success.StatusCode);
            var body = await success.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(body);
            child.Attach(document.RootElement.GetProperty("processId").GetInt32());
            await child.ReadObservationAsync();
            // A forbidden request must not even capture a new launch environment.
            host.Client.DefaultRequestHeaders.Remove("X-Api-Key");
            File.Delete(Path.Combine(deployment.DirectoryPath, "appsettings.json"));
            using var denied = await host.Client.PostAsJsonAsync("/admin/exchanges", new { });
            Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
            Assert.True(child.IsAlive);
            Assert.Equal(1, launcher.Calls);
            AssertSafe(body + await denied.Content.ReadAsStringAsync() + logs.Text);
        }

        internal static void AssertSafe(string text)
        {
            foreach (var sentinel in new[] { ApiHostFixture.Key, "wrong-key-sentinel", "json-key-sentinel",
                "environment-key-sentinel", "synthetic-user", "synthetic-password", "raw-exception-sentinel" })
            {
                Assert.False(text.Contains(sentinel, StringComparison.Ordinal), "Sensitive sentinel was exposed.");
            }
        }
    }
}

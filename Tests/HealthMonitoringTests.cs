using System.Net;
using System.Net.Http.Json;

using Exchange.Tests.Fixtures;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace Exchange.Tests
{
    public sealed class HealthMonitoringTests
    {
        [Theory]
        [InlineData("/health/live")]
        [InlineData("/health/ready")]
        public async Task WebOnly_ProbeWithoutKey_ReturnsHealthyWithoutUtilityAsync(string path)
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher, configure: builder =>
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AdminApi:EnableExchange"] = "false",
                    ["AdminApi:UtilityPath"] = ""
                }));

            using var response = await host.Client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
            Assert.True(response.Headers.CacheControl?.NoStore);
            Assert.Equal(0, launcher.Calls);
        }

        [Fact]
        public async Task MissingUtilityAfterStartup_OnlyReadinessFailsAndRecoversAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher);
            var configuration = Path.Combine(deployment.DirectoryPath, "appsettings.json");
            File.Delete(configuration);

            using var ready = await host.Client.GetAsync("/health/ready");
            Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
            Assert.Equal("Unhealthy", await ready.Content.ReadAsStringAsync());
            using var live = await host.Client.GetAsync("/health/live");
            Assert.Equal(HttpStatusCode.OK, live.StatusCode);
            using var metrics = await host.Client.GetAsync("/metrics");
            var body = await metrics.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, metrics.StatusCode);
            Assert.Contains("exchange_api_ready 0", body);
            Assert.DoesNotContain(deployment.DirectoryPath, body);
            Assert.DoesNotContain(ApiHostFixture.Key, body);

            File.WriteAllText(configuration, "{}");
            using var recovered = await host.Client.GetAsync("/health/ready");
            Assert.Equal(HttpStatusCode.OK, recovered.StatusCode);
            Assert.Contains("exchange_api_ready 1", await host.Client.GetStringAsync("/metrics"));
            Assert.Equal(0, launcher.Calls);
        }

        [Fact]
        public async Task Metrics_RecordsSanitizedStatusesAndIsolatesHostsAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            await using var first = await ApiHostFixture.StartAsync(deployment, launcher: launcher);
            await using var second = await ApiHostFixture.StartAsync(deployment, launcher: launcher);
            using var rejected = await first.Client.PostAsync("/admin/exchanges?secret=query-sentinel", null);
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
            first.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);
            using var invalid = await first.Client.PostAsJsonAsync("/admin/exchanges", new { ExchangeProcessFileName = "caller-path-sentinel" });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

            var body = await first.Client.GetStringAsync("/metrics");
            Assert.Contains("http_requests_received_total", body);
            Assert.Contains("controller=\"Exchange\"", body);
            Assert.Contains("code=\"401\"", body);
            Assert.Contains("code=\"400\"", body);
            Assert.Contains("http_request_duration_seconds_bucket", body);
            Assert.DoesNotContain("query-sentinel", body);
            Assert.DoesNotContain("caller-path-sentinel", body);
            Assert.DoesNotContain(ApiHostFixture.Key, body);
            Assert.DoesNotContain("code=\"401\"", await second.Client.GetStringAsync("/metrics"));
            Assert.Equal(0, launcher.Calls);
        }

        [Fact]
        public async Task Metrics_LaunchException_RecordsFinal500WithoutRawErrorAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher { Failure = new IOException("private-exception-sentinel") };
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher);
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);
            using var response = await host.Client.PostAsync("/admin/exchanges", null);
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

            var body = await host.Client.GetStringAsync("/metrics");
            Assert.Contains("code=\"500\"", body);
            Assert.DoesNotContain("private-exception-sentinel", body);
            Assert.DoesNotContain(ApiHostFixture.Key, body);
            Assert.Equal(1, launcher.Calls);
        }
    }
}
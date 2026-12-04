using System.Net;
using System.Net.Http.Json;

using Exchange.Api;
using Exchange.Api.Services;
using Exchange.Tests.Fixtures;

using Microsoft.Extensions.Configuration;

using Xunit;

namespace Exchange.Tests
{
    public sealed class ApiWebOnlyTests
    {
        [Fact]
        public async Task WebOnly_WithoutUtility_ServesUiAndRejectsLaunchAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var host = await ApiHostFixture.StartAsync(deployment, configure: builder =>
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AdminApi:EnableExchange"] = "false",
                    ["AdminApi:UtilityPath"] = ""
                }));

            foreach (var path in new[] { "/admin", "/swagger/v1/swagger.json" })
            {
                using var page = await host.Client.GetAsync(path);
                Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            }
            using var unauthorized = await host.Client.PostAsJsonAsync("/admin/exchanges", new { });
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

            var client = new AdminApiClient(host.Client);
            Assert.Equal(AdminApiStatus.Success, (await client.ValidateKeyAsync(ApiHostFixture.Key)).Status);
            var outcome = await client.LaunchAsync(ApiHostFixture.Key);
            Assert.Equal(AdminApiStatus.Failed, outcome.Status);
            Assert.Equal(503, outcome.HttpStatus);
            Assert.Equal("exchange_disabled", outcome.Code);

            await using var pageRenderer = await AdminComponentRenderer.CreateAsync(client);
            await pageRenderer.SignInAsync(ApiHostFixture.Key);
            await pageRenderer.ClickAsync("Start exchange");
            Assert.Contains("Exchange execution is disabled", pageRenderer.Text);
            Assert.DoesNotContain("Process started", pageRenderer.Text);
        }

        [Fact]
        public void WebOnly_WithoutKey_StillRefusesStartup()
        {
            var error = Assert.Throws<InvalidOperationException>(() => ApiApplication.Build([], builder =>
            {
                builder.Configuration.Sources.Clear();
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AdminApi:EnableExchange"] = "false"
                });
            }));
            Assert.StartsWith("admin_api_key_required:", error.Message);
        }
    }
}
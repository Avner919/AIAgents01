using System.Net;
using System.Text.Json;

using Exchange.Api.Services;
using Exchange.Tests.Fixtures;

using Microsoft.AspNetCore.Hosting;

using Xunit;

namespace Exchange.Tests
{
    public class AdminUiHostingTests
    {
        [Fact]
        public async Task AdminAndSwaggerAssets_CoexistWithoutLaunchingAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            var root = Repository();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher,
                webRoot: Path.Combine(root, "Exchange.Api", "wwwroot"));
            foreach (var path in new[] { "/admin", "/admin.css", "/_framework/blazor.web.js", "/", "/index.js", "/swagger/v1/swagger.json" })
            {
                using var response = await host.Client.GetAsync(path);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var body = await response.Content.ReadAsStringAsync();
                Assert.NotEmpty(body);
                Assert.DoesNotContain(ApiHostFixture.Key, body);
                if (path == "/admin")
                {
                    Assert.Contains("admin.css", body);
                    Assert.Contains("_framework/blazor.web.js", body);
                    Assert.True(response.Headers.CacheControl?.NoStore);
                }
            }
            Assert.Equal(0, launcher.Calls);
        }

        [Fact]
        public async Task AuthenticatedMarkup_HasDocumentationAndAccessibleResultTableAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: new CountingLauncher());
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(host.Client));
            Assert.DoesNotContain("API documentation", page.Text);
            await page.SignInAsync(ApiHostFixture.Key);
            Assert.Contains("API documentation", page.Text);
            Assert.Contains("No process started yet", page.Text);
            await page.ClickAsync("Start exchange");
            Assert.Contains("Process ID and effective defaults", page.Text);
            Assert.Contains("Timeout (milliseconds)", page.Text);
        }

        [Fact]
        public void LaunchProfile_OpensAdminAtExistingLoopbackAddress()
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repository(), "Exchange.Api", "Properties", "launchSettings.json")));
            var profile = json.RootElement.GetProperty("profiles").GetProperty("Exchange.Api");
            Assert.Equal("admin", profile.GetProperty("launchUrl").GetString());
            Assert.Equal("http://127.0.0.1:5080", profile.GetProperty("applicationUrl").GetString());
        }

        internal static string Repository()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "AIPractice1.slnx"))) { directory = directory.Parent; }
            return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
        }
    }
}
using System.Net;

using Exchange.Tests.Fixtures;

using Xunit;

namespace Exchange.Tests
{
    public class AdminUiTracerTests
    {
        [Fact]
        public async Task SignInValidation_UsesExistingKeyAndNeverLaunchesAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher);
            using var request = new HttpRequestMessage(HttpMethod.Get, "admin/session");
            request.Headers.Add("X-Api-Key", ApiHostFixture.Key);
            using var response = await host.Client.SendAsync(request);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
            Assert.Equal(0, launcher.Calls);
        }
    }
}
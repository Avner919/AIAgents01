using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Exchange.Api.Services;
using Exchange.Tests.Fixtures;

using Xunit;

namespace Exchange.Tests
{
    public sealed class ExchangeApiDefaultsTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("null")]
        [InlineData("{}")]
        [InlineData("{\"unknown\":\"synthetic-password\",\"login\":\"caller-synthetic-user\",\"password\":\"caller-synthetic-password\",\"timeoutMilliseconds\":9999}")]
        [InlineData("{\"exchangeProcessFileName\":null}")]
        [InlineData("{\"exchangeProcessFileName\":\"\"}")]
        [InlineData("{\"exchangeProcessFileName\":\" \\t\\r\\n\"}")]
        public async Task BlankInput_ReturnsClassDefaultsAndOwnChildSnapshotAsync(string? body)
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var child = new OwnedChildFixture();
            var captures = 0;
            await using var host = await ApiHostFixture.StartAsync(deployment, () =>
            {
                Interlocked.Increment(ref captures);
                var environment = deployment.EnvironmentValues(child.PipeName);
                environment["EXCHANGE_TEST_EXPECT_LOGIN"] = "synthetic-user";
                environment["EXCHANGE_TEST_EXPECT_PASSWORD"] = "synthetic-password";
                return environment;
            });
            Assert.Equal(1, captures); // Startup validates but never launches.
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);
            using var content = body == null ? null : new StringContent(body, Encoding.UTF8, "application/json");
            using var response = await host.Client.PostAsync("/admin/exchanges", content);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            child.Attach(json.GetProperty("processId").GetInt32());
            var observation = await child.ReadObservationAsync();
            AssertResponseMatchesChild(json, observation);
            Assert.True(observation.GetProperty("CredentialsMatch").GetBoolean());
            Assert.Equal(2, captures); // Exactly one capture per authorized request.
            var defaults = json.GetProperty("defaults");
            Assert.Equal("ExchangeClient.exe", defaults.GetProperty("clientFileName").GetString());
            Assert.Equal(Path.Combine(deployment.DirectoryPath, "client folder", "ExchangeClient.exe"), defaults.GetProperty("clientExecutablePath").GetString());
            Assert.Equal(Path.Combine(deployment.DirectoryPath, "input folder"), defaults.GetProperty("inputDirectory").GetString());
            Assert.Equal(Path.Combine(deployment.DirectoryPath, "output folder"), defaults.GetProperty("outputDirectory").GetString());
            Assert.Equal(1234, defaults.GetProperty("timeoutMilliseconds").GetInt32());
            ExchangeApiAuthenticationTests.AssertSafe(json.ToString() + observation.ToString());
        }

        [Fact]
        public async Task NonblankClientOverride_DoesNotCaptureOrLaunchAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            var captures = 0;
            await using var host = await ApiHostFixture.StartAsync(deployment, () =>
            {
                Interlocked.Increment(ref captures);
                return deployment.EnvironmentValues();
            }, launcher);
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);
            using var response = await host.Client.PostAsJsonAsync("/admin/exchanges", new { ExchangeProcessFileName = "synthetic-password" });
            await ExchangeApiFailureTests.AssertProblemAsync(response, HttpStatusCode.BadRequest, "unsupported_client_override");
            Assert.Equal(0, launcher.Calls);
            Assert.Equal(1, captures);
        }

        [Fact]
        public async Task MissingProperty_WithValidFileMutation_ResponseMatchesPinnedChildAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var child = new OwnedChildFixture();
            var launcher = new BeforeStartLauncher(snapshot =>
            {
                File.WriteAllText(Path.Combine(deployment.DirectoryPath, "appsettings.json"), JsonSerializer.Serialize(new
                {
                    Exchange = new
                    {
                        AgentCatalog = "changed client",
                        InFilePath = "changed input",
                        OutFilePath = "changed output",
                        Agent = new { Timeout = 9876, Login = "changed-synthetic-user", Password = "changed-synthetic-password" }
                    }
                }));
            });
            await using var host = await ApiHostFixture.StartAsync(deployment, () =>
            {
                var environment = deployment.EnvironmentValues(child.PipeName);
                environment["EXCHANGE_TEST_EXPECT_LOGIN"] = "synthetic-user";
                environment["EXCHANGE_TEST_EXPECT_PASSWORD"] = "synthetic-password";
                return environment;
            }, launcher);
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);

            using var response = await host.Client.PostAsJsonAsync("/admin/exchanges", new { });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            child.Attach(json.GetProperty("processId").GetInt32());
            var observation = await child.ReadObservationAsync();

            AssertResponseMatchesChild(json, observation);
            Assert.True(observation.GetProperty("CredentialsMatch").GetBoolean());
            Assert.Equal(1234, json.GetProperty("defaults").GetProperty("timeoutMilliseconds").GetInt32());
            Assert.True(child.IsAlive);
            ExchangeApiAuthenticationTests.AssertSafe(json.ToString() + observation.ToString());
        }

        internal static void AssertResponseMatchesChild(JsonElement response, JsonElement observation)
        {
            Assert.Equal(new[] { "defaults", "processId" }, response.EnumerateObject().Select(p => p.Name).Order().ToArray());
            Assert.Equal(observation.GetProperty("ProcessId").GetInt32(), response.GetProperty("processId").GetInt32());
            var defaults = response.GetProperty("defaults");
            Assert.Equal(new[] { "clientExecutablePath", "clientFileName", "clientWorkingDirectory", "inputDirectory", "outputDirectory", "timeoutMilliseconds" },
                defaults.EnumerateObject().Select(p => p.Name).Order().ToArray());
            foreach (var property in defaults.EnumerateObject())
            {
                var name = char.ToUpperInvariant(property.Name[0]) + property.Name[1..];
                Assert.Equal(observation.GetProperty(name).ToString(), property.Value.ToString());
            }
            Assert.NotEqual(observation.GetProperty("WorkingDirectory").GetString(), defaults.GetProperty("clientWorkingDirectory").GetString());
            Assert.True(defaults.GetProperty("timeoutMilliseconds").TryGetInt32(out _));
        }
    }

    internal sealed class BeforeStartLauncher(Action<UtilityLaunchSnapshot> beforeStart) : IUtilityProcessLauncher
    {
        public int Start(UtilityLaunchSnapshot snapshot)
        {
            beforeStart(snapshot);
            return new UtilityProcessLauncher().Start(snapshot);
        }
    }
}
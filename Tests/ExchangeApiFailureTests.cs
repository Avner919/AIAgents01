using System.ComponentModel;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Exchange.Tests.Fixtures;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Xunit;

namespace Exchange.Tests
{
    public sealed class ExchangeApiFailureTests
    {
        [Theory]
        [InlineData("missing")]
        [InlineData("relative")]
        [InlineData("directory")]
        [InlineData("extension")]
        [InlineData("invalid-path")]
        [InlineData("embeddedsettings.json")]
        [InlineData("appsettings.json")]
        [InlineData("exchangeNlog.config")]
        [InlineData("malformed-json")]
        [InlineData("invalid-timeout")]
        [InlineData("invalid-client")]
        [InlineData("client-directory")]
        public async Task InvalidDeployment_RefusesStartupWithSafeCategoryAsync(string scenario)
        {
            using var deployment = new UtilityDeploymentFixture();
            var path = Mutate(deployment, scenario);
            var launcher = new CountingLauncher();
            using var logs = new CapturedApiLogs();
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => ApiHostFixture.StartAsync(deployment,
                launcher: launcher, configure: b =>
                {
                    b.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["AdminApi:UtilityPath"] = path });
                    b.Logging.AddProvider(logs);
                }));
            Assert.Contains("utility_deployment_invalid", error.Message);
            var category = scenario switch
            {
                "embeddedsettings.json" or "appsettings.json" or "exchangeNlog.config" => scenario,
                "malformed-json" or "invalid-timeout" => "exchange_configuration_invalid",
                "invalid-client" or "client-directory" => "client_executable_invalid",
                _ => "UtilityPath"
            };
            Assert.Contains(category, error.Message);
            ExchangeApiAuthenticationTests.AssertSafe(error.ToString() + logs.Text);
            Assert.Equal(0, launcher.Calls);
        }

        [Theory]
        [InlineData("missing", "utility_unavailable")]
        [InlineData("embeddedsettings.json", "utility_unavailable")]
        [InlineData("appsettings.json", "utility_unavailable")]
        [InlineData("exchangeNlog.config", "utility_unavailable")]
        [InlineData("malformed-json", "exchange_configuration_invalid")]
        [InlineData("invalid-timeout", "exchange_configuration_invalid")]
        [InlineData("invalid-client", "client_executable_invalid")]
        [InlineData("client-directory", "client_executable_invalid")]
        public async Task DeploymentChangedAfterStartup_ReturnsCategorized503WithoutPidAsync(string scenario, string code)
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            using var logs = new CapturedApiLogs();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher,
                configure: b => b.Logging.AddProvider(logs));
            Mutate(deployment, scenario);
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);
            using var response = await host.Client.PostAsJsonAsync("/admin/exchanges", new { });
            await AssertProblemAsync(response, HttpStatusCode.ServiceUnavailable, code);
            Assert.Equal(0, launcher.Calls);
            ExchangeApiAuthenticationTests.AssertSafe(logs.Text);
        }

        [Theory]
        [InlineData("win32")]
        [InlineData("permission")]
        [InlineData("no-process")]
        [InlineData("unexpected")]
        public async Task LauncherFailure_ReturnsSafe500EvenInDevelopmentAsync(string scenario)
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher
            {
                Failure = scenario switch
                {
                    "win32" => new Win32Exception("raw-exception-sentinel synthetic-password"),
                    "permission" => new UnauthorizedAccessException("raw-exception-sentinel"),
                    "no-process" => new InvalidOperationException("raw-exception-sentinel"),
                    _ => new Exception("raw-exception-sentinel synthetic-user")
                }
            };
            using var logs = new CapturedApiLogs();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher, configure: b =>
            {
                b.Environment.EnvironmentName = Environments.Development;
                b.Logging.AddProvider(logs);
            });
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);
            using var response = await host.Client.PostAsJsonAsync("/admin/exchanges", new { });
            await AssertProblemAsync(response, HttpStatusCode.InternalServerError,
                scenario == "unexpected" ? "internal_error" : "utility_start_failed");
            Assert.Equal(1, launcher.Calls);
            ExchangeApiAuthenticationTests.AssertSafe(logs.Text);
        }

        [Fact]
        public async Task InvalidExecutable_RealProductionLauncherReturnsSafe500Async()
        {
            using var deployment = new UtilityDeploymentFixture();
            File.WriteAllText(deployment.UtilityPath, "not an executable");
            using var logs = new CapturedApiLogs();
            await using var host = await ApiHostFixture.StartAsync(deployment, configure: b => b.Logging.AddProvider(logs));
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);
            using var response = await host.Client.PostAsJsonAsync("/admin/exchanges", new { });
            await AssertProblemAsync(response, HttpStatusCode.InternalServerError, "utility_start_failed");
            ExchangeApiAuthenticationTests.AssertSafe(logs.Text);
        }

        [Theory]
        [InlineData("{\"synthetic-password\":")]
        [InlineData("{\"exchangeProcessFileName\":42}")]
        [InlineData("{\"exchangeProcessFileName\":\"synthetic-password\"}")]
        public async Task AuthorizedInvalidInput_ReturnsSafe400WithoutLaunchAsync(string json)
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            using var logs = new CapturedApiLogs();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher,
                configure: b => b.Logging.AddProvider(logs));
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);
            using var response = await host.Client.PostAsync("/admin/exchanges", new StringContent(json, Encoding.UTF8, "application/json"));
            await AssertProblemAsync(response, HttpStatusCode.BadRequest,
                json.Contains("42", StringComparison.Ordinal) || !json.EndsWith('}') ? "invalid_request" : "unsupported_client_override");
            Assert.Equal(0, launcher.Calls);
            ExchangeApiAuthenticationTests.AssertSafe(logs.Text);
        }

        internal static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
        {
            Assert.Equal(status, response.StatusCode);
            var text = await response.Content.ReadAsStringAsync();
            ExchangeApiAuthenticationTests.AssertSafe(text);
            using var document = JsonDocument.Parse(text);
            var problem = document.RootElement;
            Assert.Equal(code, problem.GetProperty("code").GetString());
            Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
            Assert.False(problem.TryGetProperty("processId", out _));
            Assert.False(problem.TryGetProperty("defaults", out _));
            Assert.False(problem.TryGetProperty("detail", out var detail) && detail.ValueKind != JsonValueKind.Null);
        }

        private static string Mutate(UtilityDeploymentFixture deployment, string scenario)
        {
            var path = deployment.UtilityPath;
            switch (scenario)
            {
                case "missing": File.Delete(path); break;
                case "relative": return "HarmlessUtility.exe";
                case "directory": return deployment.DirectoryPath;
                case "extension":
                    path = Path.Combine(deployment.DirectoryPath, "utility.txt");
                    File.WriteAllText(path, "not executable");
                    return path;
                case "invalid-path": return "\0raw-exception-sentinel";
                case "embeddedsettings.json":
                case "appsettings.json":
                case "exchangeNlog.config": File.Delete(Path.Combine(deployment.DirectoryPath, scenario)); break;
                case "malformed-json": File.WriteAllText(Path.Combine(deployment.DirectoryPath, "appsettings.json"), "{synthetic-password"); break;
                case "invalid-timeout": File.WriteAllText(Path.Combine(deployment.DirectoryPath, "appsettings.json"), "{\"Exchange\":{\"Agent\":{\"Timeout\":\"synthetic-password\"}}}"); break;
                case "invalid-client": File.Delete(Path.Combine(deployment.DirectoryPath, "client folder", "ExchangeClient.exe")); break;
                case "client-directory": Directory.Delete(Path.Combine(deployment.DirectoryPath, "client folder"), true); break;
                default: throw new ArgumentOutOfRangeException(nameof(scenario));
            }
            return path;
        }
    }
}

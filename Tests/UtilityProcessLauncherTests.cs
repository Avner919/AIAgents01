using Exchange.Api.Options;
using Exchange.Api.Services;
using Exchange.Tests.Fixtures;
using System.ComponentModel;
using System.Diagnostics;

using Xunit;

namespace Exchange.Tests
{
    public class UtilityProcessLauncherTests
    {
        [Theory]
        [InlineData("null")]
        [InlineData("win32")]
        [InlineData("permission")]
        public void Start_ImmediateOsFailureHasSafeCategory(string scenario)
        {
            using var deployment = new UtilityDeploymentFixture();
            var snapshot = new UtilityLaunchPreparation(new ApiOptions { UtilityPath = deployment.UtilityPath },
                () => deployment.EnvironmentValues()).Prepare();
            Func<ProcessStartInfo, Process?> start = _ => scenario switch
            {
                "null" => null,
                "win32" => throw new Win32Exception("raw-exception-sentinel"),
                _ => throw new UnauthorizedAccessException("raw-exception-sentinel")
            };
            var constructor = typeof(UtilityProcessLauncher).GetConstructor([typeof(Func<ProcessStartInfo, Process?>)]);
            Assert.NotNull(constructor);
            var launcher = (UtilityProcessLauncher)constructor.Invoke([start]);
            var error = Assert.ThrowsAny<Exception>(() => launcher.Start(snapshot));
            Assert.Contains("utility_start_failed", error.Message);
            ExchangeApiAuthenticationTests.AssertSafe(error.ToString());
        }

        [Fact]
        public async Task ImmediateChildExit_RemainsSuccessfulAcknowledgementAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var host = await ApiHostFixture.StartAsync(deployment, () =>
            {
                var environment = deployment.EnvironmentValues();
                environment["EXCHANGE_TEST_EXIT_IMMEDIATELY"] = "1";
                return environment;
            });
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);
            using var response = await host.Client.PostAsync("/admin/exchanges", null);
            Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
            using var document = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var pid = document.RootElement.GetProperty("processId").GetInt32();
            Assert.True(pid > 0);
            try
            {
                using var child = Process.GetProcessById(pid);
                try
                {
                    await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
                }
                catch (TimeoutException)
                {
                    child.Kill();
                    await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
                    throw;
                }
            }
            catch (ArgumentException)
            {
                // The acknowledged child already exited and the OS released its PID.
            }
        }

        [Fact]
        public async Task Start_UsesConfiguredTargetAndWorkingDirectoryAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var child = new OwnedChildFixture();
            var preparation = new UtilityLaunchPreparation(new ApiOptions { UtilityPath = deployment.UtilityPath },
                () => deployment.EnvironmentValues(child.PipeName));
            var snapshot = preparation.Prepare();
            var pid = new UtilityProcessLauncher().Start(snapshot);
            child.Attach(pid);
            var observation = await child.ReadObservationAsync();
            Assert.Equal(pid, observation.GetProperty("ProcessId").GetInt32());
            Assert.Equal(deployment.DirectoryPath, observation.GetProperty("WorkingDirectory").GetString());
            Assert.True(child.IsAlive);
        }
    }
}

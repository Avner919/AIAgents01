using System.Text.Json;

using Exchange.Configuration;
using Exchange.Api.Options;
using Exchange.Api.Services;
using Exchange.Tests.Fixtures;

using Xunit;

namespace Exchange.Tests
{
    public class ExchangeConfigurationTests
    {
        [Theory]
        [InlineData(0, 1234)]
        [InlineData(1, 4567)]
        [InlineData(2, 6789)]
        public void Providers_ApplyUtilityOrderAndIgnoreDevelopmentJson(int layers, int expected)
        {
            using var deployment = new UtilityDeploymentFixture();
            File.WriteAllText(Path.Combine(deployment.DirectoryPath, "appsettings.Development.json"),
                JsonSerializer.Serialize(new { Exchange = new { Agent = new { Timeout = 9999 } } }));
            if (layers >= 1)
            {
                File.WriteAllText(Path.Combine(deployment.DirectoryPath, "appsettings.json"),
                    JsonSerializer.Serialize(new { Exchange = new { Agent = new { Timeout = 4567 } } }));
            }
            var environment = deployment.EnvironmentValues();
            if (layers >= 2)
            {
                environment["Exchange__Agent__Timeout"] = "6789";
            }
            var settings = ExchangeProcess.ResolveDefaults(ExchangeConfigurationLoader.Load(deployment.DirectoryPath, environment), deployment.DirectoryPath);
            Assert.Equal(expected, settings.TimeoutMilliseconds);
        }

        [Theory]
        [InlineData("relative")]
        [InlineData("absolute")]
        [InlineData("unc")]
        public void Paths_ResolveAgainstUtilityFolderWithoutAccessingTargets(string scenario)
        {
            using var deployment = new UtilityDeploymentFixture();
            var expected = scenario switch
            {
                "relative" => Path.Combine(deployment.DirectoryPath, "client space"),
                "absolute" => Path.Combine(Path.GetPathRoot(deployment.DirectoryPath)!, "synthetic folder", "client space"),
                _ => @"\\synthetic-server\share\client space"
            };
            var path = scenario == "relative" ? @"relative folder\..\client space" : expected;
            File.WriteAllText(Path.Combine(deployment.DirectoryPath, "appsettings.json"),
                JsonSerializer.Serialize(new { Exchange = new { AgentCatalog = path, InFilePath = path, OutFilePath = path } }));
            var settings = ExchangeProcess.ResolveDefaults(ExchangeConfigurationLoader.Load(deployment.DirectoryPath, deployment.EnvironmentValues()), deployment.DirectoryPath);
            Assert.Equal(expected, settings.ClientWorkingDirectory);
            Assert.Equal(Path.Combine(expected, "ExchangeClient.exe"), settings.ClientExecutablePath);
            Assert.Equal(expected, settings.InputDirectory);
            Assert.Equal(expected, settings.OutputDirectory);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Snapshot_RemovesNormalizedAliasesAndDefensivelyPinsAllConsumedLeaves(bool reverseAliases)
        {
            using var deployment = new UtilityDeploymentFixture();
            var source = deployment.EnvironmentValues();
            var leaves = new Dictionary<string, string>
            {
                ["AgentCatalog"] = "client folder",
                ["InFilePath"] = "pinned input",
                ["OutFilePath"] = "pinned output",
                ["Agent:Timeout"] = "4321",
                ["Agent:Login"] = "synthetic-user",
                ["Agent:Password"] = "synthetic-password"
            };
            foreach (var pair in leaves)
            {
                var colon = "Exchange:" + pair.Key;
                var underscore = colon.Replace(":", "__");
                source[reverseAliases ? underscore : colon] = pair.Key == "Agent:Timeout" ? "5678" : pair.Value;
                source[reverseAliases ? colon : underscore] = pair.Value;
            }
            var snapshot = new UtilityLaunchPreparation(new ApiOptions { UtilityPath = deployment.UtilityPath }, () => source).Prepare();
            var expectedArguments = ExchangeProcess.BuildClientStartInfo(snapshot.Settings).ArgumentList.ToArray();
            foreach (var key in source.Keys.Where(k => k.Replace("__", ":").StartsWith("Exchange:", StringComparison.OrdinalIgnoreCase)).ToArray())
            {
                source[key] = "changed-source";
            }
            File.WriteAllText(Path.Combine(deployment.DirectoryPath, "appsettings.json"), JsonSerializer.Serialize(new
            {
                Exchange = new
                {
                    AgentCatalog = "other client",
                    InFilePath = "other input",
                    OutFilePath = "other output",
                    Agent = new { Login = "changed-user", Password = "changed-password", Timeout = 9999 }
                }
            }));
            foreach (var leaf in leaves.Keys)
            {
                Assert.Single(snapshot.Environment.Keys.Where(k => k.Replace("__", ":").Equals("Exchange:" + leaf, StringComparison.OrdinalIgnoreCase)));
            }
            var reloaded = ExchangeProcess.ResolveDefaults(ExchangeConfigurationLoader.Load(deployment.DirectoryPath, snapshot.Environment), deployment.DirectoryPath);
            Assert.Equal(snapshot.Settings.TimeoutMilliseconds, reloaded.TimeoutMilliseconds);
            Assert.Equal(snapshot.Settings.ClientExecutablePath, reloaded.ClientExecutablePath);
            Assert.Equal(snapshot.Settings.InputDirectory, reloaded.InputDirectory);
            Assert.Equal(snapshot.Settings.OutputDirectory, reloaded.OutputDirectory);
            var reloadedArguments = ExchangeProcess.BuildClientStartInfo(reloaded).ArgumentList;
            Assert.True(expectedArguments.SequenceEqual(reloadedArguments), "Pinned arguments changed after source mutation.");
            Assert.Throws<NotSupportedException>(() => ((IDictionary<string, string>)snapshot.Environment)["new"] = "value");
            ExchangeApiAuthenticationTests.AssertSafe(JsonSerializer.Serialize(snapshot.Settings));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void BlankExchangeDirectories_RemainEmptyInChildAndArguments(string? value)
        {
            using var deployment = new UtilityDeploymentFixture();
            File.WriteAllText(Path.Combine(deployment.DirectoryPath, "appsettings.json"),
                JsonSerializer.Serialize(new { Exchange = new { InFilePath = value, OutFilePath = value } }));
            var environment = deployment.EnvironmentValues();
            var settings = ExchangeProcess.ResolveDefaults(ExchangeConfigurationLoader.Load(deployment.DirectoryPath, environment), deployment.DirectoryPath);
            var startInfo = ExchangeProcess.BuildClientStartInfo(settings);
            Assert.Equal(string.Empty, settings.InputDirectory);
            Assert.Equal(string.Empty, settings.OutputDirectory);
            Assert.Equal(4, startInfo.ArgumentList.Count);
            Assert.Equal(string.Empty, startInfo.ArgumentList[2]);
            Assert.Equal(string.Empty, startInfo.ArgumentList[3]);

            var childEnvironment = settings.CreateChildEnvironment(environment);
            var childSettings = ExchangeProcess.ResolveDefaults(ExchangeConfigurationLoader.Load(deployment.DirectoryPath, childEnvironment), deployment.DirectoryPath);
            Assert.Equal(string.Empty, childSettings.InputDirectory);
            Assert.Equal(string.Empty, childSettings.OutputDirectory);
        }

        [Fact]
        public void SharedDefaults_UseUtilityFolderAndEnvironment()
        {
            using var deployment = new UtilityDeploymentFixture();
            File.WriteAllText(Path.Combine(deployment.DirectoryPath, "appsettings.json"),
                JsonSerializer.Serialize(new { Exchange = new { Agent = new { Timeout = 4567 } } }));
            var environment = deployment.EnvironmentValues();
            environment["Exchange__Agent__Timeout"] = "6789";
            var settings = ExchangeProcess.ResolveDefaults(ExchangeConfigurationLoader.Load(deployment.DirectoryPath, environment), deployment.DirectoryPath);
            Assert.Equal(6789, settings.TimeoutMilliseconds);
            Assert.Equal(Path.Combine(deployment.DirectoryPath, "client folder"), settings.ClientWorkingDirectory);
            Assert.Equal(Path.Combine(settings.ClientWorkingDirectory, settings.ClientFileName), settings.ClientExecutablePath);
            Assert.Equal(Path.Combine(deployment.DirectoryPath, "input folder"), settings.InputDirectory);
            Assert.NotEqual(deployment.DirectoryPath, settings.ClientWorkingDirectory);
        }
    }
}
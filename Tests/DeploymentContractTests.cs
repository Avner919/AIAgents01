using System.Diagnostics;

using Xunit;
using Xunit.Abstractions;

namespace Exchange.Tests
{
    public sealed class DeploymentContractTests(ITestOutputHelper output)
    {
        [Fact]
        public async Task PublishedOutputs_ContainRequiredAssetsWithoutExecutionAsync()
        {
            var repository = FindRepository();
            var tempRoot = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "Exchange.Publish.Tests"));
            var directory = Path.GetFullPath(Path.Combine(tempRoot, Guid.NewGuid().ToString("N")));
            Assert.True(directory.StartsWith(tempRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            Directory.CreateDirectory(directory);
            using var totalDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(50));
            var elapsed = Stopwatch.StartNew();
            try
            {
                var utility = Path.Combine(directory, "utility");
                var api = Path.Combine(directory, "api");
                await PublishAsync(repository, "Exchange/Exchange.csproj", utility, totalDeadline.Token);
                foreach (var name in new[] { "Exchange.exe", "Exchange.dll", "Exchange.deps.json", "Exchange.runtimeconfig.json",
                    "embeddedsettings.json", "appsettings.json", "exchangeNlog.config" })
                {
                    Assert.True(File.Exists(Path.Combine(utility, name)), "Missing utility publish asset: " + name);
                }
                await PublishAsync(repository, "Exchange.Api/Exchange.Api.csproj", api, totalDeadline.Token);
                foreach (var name in new[] { "Exchange.Api.exe", "Exchange.Api.dll", "Exchange.Api.deps.json", "Exchange.Api.runtimeconfig.json", "Exchange.dll" })
                {
                    Assert.True(File.Exists(Path.Combine(api, name)), "Missing API publish asset: " + name);
                }
                Assert.False(File.Exists(Path.Combine(api, "embeddedsettings.json")), "Utility settings leaked into API publish.");
                Assert.False(File.Exists(Path.Combine(api, "exchangeNlog.config")), "Utility logging configuration leaked into API publish.");
                Assert.False(totalDeadline.IsCancellationRequested, "Publish smoke exceeded its total deadline.");
                output.WriteLine("Publish smoke completed in {0:F2} seconds; filenames inspected only.", elapsed.Elapsed.TotalSeconds);
            }
            finally
            {
                // The verified unique temp subtree contains only outputs owned by these publish processes.
                Directory.Delete(directory, true);
            }
        }

        private static async Task PublishAsync(string repository, string project, string destination, CancellationToken totalDeadline)
        {
            var info = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = repository,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (var argument in new[] { "publish", project, "--no-restore", "-c", "Release", "-o", destination, "--nologo" })
            {
                info.ArgumentList.Add(argument);
            }
            using var process = Process.Start(info) ?? throw new InvalidOperationException("Owned publish process did not start.");
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(totalDeadline);
            deadline.CancelAfter(TimeSpan.FromSeconds(20));
            try
            {
                await process.WaitForExitAsync(deadline.Token);
            }
            catch (OperationCanceledException)
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
                await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
                Assert.Fail("Owned dotnet publish exceeded its deadline for " + project);
            }
            var diagnostics = await stdout + await stderr;
            // Expose only SDK diagnostic codes, never raw captured output or configuration contents.
            var codes = System.Text.RegularExpressions.Regex.Matches(diagnostics, @"\b(?:NETSDK|MSB|NU|CS)\d{4}\b")
                .Select(m => m.Value).Distinct();
            Assert.True(process.ExitCode == 0, "Publish failed for " + project + "; diagnostic codes: " + string.Join(", ", codes));
        }

        private static string FindRepository()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "AIPractice1.slnx")))
            {
                directory = directory.Parent;
            }
            return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
        }
    }
}
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Exchange.Api.Services;
using Exchange.Tests.Fixtures;

using Xunit;

namespace Exchange.Tests
{
    public sealed class ExchangeApiOverlapTests
    {
        [Fact]
        public async Task OverlappingDefaultRequests_ReturnDistinctPidsBeforeEitherReleaseAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var first = new OwnedChildFixture();
            await using var second = new OwnedChildFixture();
            var captures = 0;
            var launcher = new OwnedTestLauncher(snapshot => snapshot.Environment["EXCHANGE_TEST_PIPE"] == first.PipeName ? first : second);
            await using var host = await ApiHostFixture.StartAsync(deployment, () =>
            {
                var capture = Interlocked.Increment(ref captures);
                return deployment.EnvironmentValues(capture <= 2 ? first.PipeName : second.PipeName);
            }, launcher);
            Assert.False(first.IsAlive);
            Assert.False(second.IsAlive);
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);

            using var firstResponse = await host.Client.PostAsJsonAsync("/admin/exchanges", new { });
            Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
            var firstJson = await firstResponse.Content.ReadFromJsonAsync<JsonElement>();
            var firstObservation = await first.ReadObservationAsync();
            Assert.True(first.IsAlive);

            // Identical request must complete before either test-owned child is released.
            using var secondResponse = await host.Client.PostAsJsonAsync("/admin/exchanges", new { });
            Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
            var secondJson = await secondResponse.Content.ReadFromJsonAsync<JsonElement>();
            var secondObservation = await second.ReadObservationAsync();
            Assert.True(first.IsAlive);
            Assert.True(second.IsAlive);
            Assert.NotEqual(firstJson.GetProperty("processId").GetInt32(), secondJson.GetProperty("processId").GetInt32());
            Assert.Equal(firstJson.GetProperty("defaults").ToString(), secondJson.GetProperty("defaults").ToString());
            ExchangeApiDefaultsTests.AssertResponseMatchesChild(firstJson, firstObservation);
            ExchangeApiDefaultsTests.AssertResponseMatchesChild(secondJson, secondObservation);
            Assert.Equal(3, captures);
        }

        [Fact]
        public async Task ConcurrentRequests_KeepOwnSnapshotsAndPidsAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            await using var first = new OwnedChildFixture();
            await using var second = new OwnedChildFixture();
            using var bothStarted = new CountdownEvent(2);
            var captures = 0;
            var launcher = new OwnedTestLauncher(snapshot => snapshot.Environment["EXCHANGE_TEST_PIPE"] == first.PipeName ? first : second,
                () =>
                {
                    bothStarted.Signal();
                    Assert.True(bothStarted.Wait(TimeSpan.FromSeconds(10)), "Both requests must reach independent process creation.");
                });
            await using var host = await ApiHostFixture.StartAsync(deployment, () =>
            {
                var capture = Interlocked.Increment(ref captures);
                var index = capture <= 2 ? 1 : 2;
                var environment = deployment.EnvironmentValues(index == 1 ? first.PipeName : second.PipeName);
                environment["Exchange__Agent__Timeout"] = (index * 1111).ToString(System.Globalization.CultureInfo.InvariantCulture);
                environment["Exchange__InFilePath"] = "request " + index;
                return environment;
            }, launcher);
            host.Client.DefaultRequestHeaders.Add("X-Api-Key", ApiHostFixture.Key);

            var responses = await Task.WhenAll(host.Client.PostAsJsonAsync("/admin/exchanges", new { }),
                host.Client.PostAsJsonAsync("/admin/exchanges", new { }));
            try
            {
                var observations = await Task.WhenAll(first.ReadObservationAsync(), second.ReadObservationAsync());
                Assert.True(first.IsAlive);
                Assert.True(second.IsAlive);
                var byPid = observations.ToDictionary(o => o.GetProperty("ProcessId").GetInt32());
                var received = new List<JsonElement>();
                foreach (var response in responses)
                {
                    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                    var json = await response.Content.ReadFromJsonAsync<JsonElement>();
                    var observation = byPid[json.GetProperty("processId").GetInt32()];
                    ExchangeApiDefaultsTests.AssertResponseMatchesChild(json, observation);
                    ExchangeApiAuthenticationTests.AssertSafe(json.ToString() + observation.ToString());
                    received.Add(json);
                }
                Assert.Equal(2, received.Select(j => j.GetProperty("processId").GetInt32()).Distinct().Count());
                Assert.Equal(new[] { 1111, 2222 }, received.Select(j => j.GetProperty("defaults").GetProperty("timeoutMilliseconds").GetInt32()).Order().ToArray());
                Assert.Equal(new[] { Path.Combine(deployment.DirectoryPath, "request 1"), Path.Combine(deployment.DirectoryPath, "request 2") },
                    received.Select(j => j.GetProperty("defaults").GetProperty("inputDirectory").GetString()).Order().ToArray());
                Assert.Equal(3, captures);
            }
            finally
            {
                foreach (var response in responses)
                {
                    response.Dispose();
                }
            }
        }

        // Attach before responding, so failed HTTP assertions still clean up exactly the owned children.
        private sealed class OwnedTestLauncher(Func<UtilityLaunchSnapshot, OwnedChildFixture> owner, Action? afterStart = null) : IUtilityProcessLauncher
        {
            public int Start(UtilityLaunchSnapshot snapshot)
            {
                var pid = new UtilityProcessLauncher().Start(snapshot);
                owner(snapshot).Attach(pid);
                afterStart?.Invoke();
                return pid;
            }
        }
    }
}

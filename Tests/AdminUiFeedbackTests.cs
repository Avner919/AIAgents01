using System.Net;

using Exchange.Api.Services;

using Xunit;

namespace Exchange.Tests
{
    public class AdminUiFeedbackTests
    {
        [Fact]
        public async Task PendingRequest_KeepsPreviousResultAndSuppressesDuplicateClicksAsync()
        {
            var posts = 0;
            var started = AdminTestHttp.Signal();
            var response = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var client = AdminTestHttp.Client(new AdminTestHttp(request =>
            {
                if (request.Method == HttpMethod.Get) { return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)); }
                if (Interlocked.Increment(ref posts) == 1) { return Task.FromResult(AdminTestHttp.Success()); }
                started.TrySetResult();
                return response.Task;
            }));
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(client));
            await page.SignInAsync("synthetic-key");
            await page.ClickAsync("Start exchange");
            var pending = page.ClickAsync("Start exchange");
            await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(page.LaunchDisabled);
            Assert.Contains("Previous launch", page.Text);
            Assert.Contains("42", page.Text);
            Assert.Contains("Starting process", page.Text);
            await page.ClickAsync("Start exchange");
            Assert.Equal(2, posts);
            response.SetResult(AdminTestHttp.Success(43));
            await pending.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(page.LaunchDisabled);
            Assert.Contains("43", page.Text);
            Assert.DoesNotContain("42", page.Text);
            Assert.DoesNotContain("Previous launch", page.Text);
        }

        [Theory]
        [InlineData(400)]
        [InlineData(500)]
        [InlineData(503)]
        public async Task KnownFailure_ShowsOnlySafeDetailsAndRetainsPreviousAcknowledgementAsync(int status)
        {
            var posts = 0;
            using var client = AdminTestHttp.Client(new AdminTestHttp(request =>
            {
                if (request.Method == HttpMethod.Get) { return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)); }
                return Task.FromResult(++posts == 1 ? AdminTestHttp.Success() : new HttpResponseMessage((HttpStatusCode)status)
                {
                    Content = new StringContent(/*lang=json,strict*/ "{\"code\":\"utility_start_failed\",\"title\":\"SENSITIVE_SENTINEL\",\"detail\":\"<script>bad()</script>\"}")
                });
            }));
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(client));
            await page.SignInAsync("synthetic-key");
            await page.ClickAsync("Start exchange");
            await page.ClickAsync("Start exchange");
            Assert.Contains("Previous launch", page.Text);
            Assert.Contains("42", page.Text);
            Assert.Contains("could not be started", page.Text);
            Assert.Contains("Diagnostic details", page.Text);
            Assert.Contains(status.ToString(), page.Text);
            Assert.DoesNotContain("SENSITIVE_SENTINEL", page.Text);
            Assert.DoesNotContain("<script>", page.Text);
            Assert.False(page.LaunchDisabled);
            Assert.Equal(2, posts);
        }

        [Theory]
        [InlineData("html")]
        [InlineData("missing")]
        [InlineData("invalid")]
        [InlineData("oversized")]
        [InlineData("connection")]
        [InlineData("timeout")]
        public async Task UncertainAcknowledgement_ShowsWarningWithoutRetryAsync(string kind)
        {
            var posts = 0;
            using var client = AdminTestHttp.Client(new AdminTestHttp(request =>
            {
                if (request.Method == HttpMethod.Get) { return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)); }
                posts++;
                if (kind == "connection") { return Task.FromException<HttpResponseMessage>(new HttpRequestException("SENSITIVE_SENTINEL")); }
                if (kind == "timeout") { return Task.FromException<HttpResponseMessage>(new TaskCanceledException("SENSITIVE_SENTINEL")); }
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(kind switch
                    {
                        "html" => "<html>SENSITIVE_SENTINEL</html>",
                        "missing" => "{}",
                        "invalid" => /*lang=json,strict*/ "{\"processId\":-1,\"defaults\":{}}",
                        _ => new string('x', 70000)
                    })
                });
            }));
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(client));
            await page.SignInAsync("synthetic-key");
            await page.ClickAsync("Start exchange");
            Assert.Contains(AdminApiOutcome.UnknownMessage, page.Text);
            Assert.Contains("No launch acknowledgment yet", page.Text);
            Assert.DoesNotContain("No process started yet", page.Text);
            Assert.DoesNotContain("SENSITIVE_SENTINEL", page.Text);
            Assert.DoesNotContain("Process started", page.Text);
            Assert.False(page.LaunchDisabled);
            Assert.Equal(1, posts);
        }
    }
}
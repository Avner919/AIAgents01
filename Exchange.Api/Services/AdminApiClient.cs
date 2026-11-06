using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Exchange.Api.Contracts;

namespace Exchange.Api.Services
{
    public enum AdminApiStatus { Success, Unauthorized, Failed, Unknown }

    public sealed record AdminApiOutcome(AdminApiStatus Status, LaunchResponse? Launch = null,
        int? HttpStatus = null, string? Code = null)
    {
        public const string UnknownMessage = "Launch status unknown. The process may have started. Check before trying again.";
    }

    public sealed class AdminApiClient
    {
        private readonly HttpClient _client;

        public AdminApiClient(HttpClient client)
        {
            // Production uses the fixed origin in ApiApplication. Test clients use owned ephemeral loopback ports.
            var origin = client.BaseAddress;
            if (origin == null || origin.Scheme != "http" || origin.Host != "127.0.0.1"
                || origin.AbsolutePath != "/" || origin.UserInfo.Length != 0 || origin.Query.Length != 0
                || origin.Fragment.Length != 0)
            {
                throw new ArgumentException("Administrator API requires a loopback origin.", nameof(client));
            }
            _client = client;
        }

        public Task<AdminApiOutcome> ValidateKeyAsync(string key, CancellationToken cancellationToken = default)
        {
            return SendAsync(HttpMethod.Get, "admin/session", key, false, cancellationToken);
        }

        public Task<AdminApiOutcome> LaunchAsync(string key, CancellationToken cancellationToken = default)
        {
            return SendAsync(HttpMethod.Post, "admin/exchanges", key, true, cancellationToken);
        }

        private async Task<AdminApiOutcome> SendAsync(HttpMethod method, string path, string key, bool launch,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(key) || key.Contains('\r') || key.Contains('\n'))
            {
                return new(AdminApiStatus.Unauthorized);
            }
            try
            {
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                deadline.CancelAfter(TimeSpan.FromSeconds(10));
                cancellationToken = deadline.Token;
                using var request = new HttpRequestMessage(method, path);
                request.Headers.Add("X-Api-Key", key);
                if (launch)
                {
                    request.Content = JsonContent.Create(new LaunchRequest());
                }
                using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                var status = (int)response.StatusCode;
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return new(AdminApiStatus.Unauthorized, HttpStatus: status);
                }
                if (!launch && response.StatusCode == HttpStatusCode.NoContent)
                {
                    return new(AdminApiStatus.Success, HttpStatus: status);
                }
                // Bound buffering even for chunked responses and clients supplied by test/hosting DI.
                using var body = new MemoryStream();
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                var buffer = new byte[4096];
                int read;
                while ((read = await stream.ReadAsync(buffer, cancellationToken)) != 0)
                {
                    if (body.Length + read > 65536)
                    {
                        return new(launch ? AdminApiStatus.Unknown : AdminApiStatus.Failed, HttpStatus: status);
                    }
                    body.Write(buffer, 0, read);
                }
                body.Position = 0;
                if (response.StatusCode == HttpStatusCode.OK && launch)
                {
                    var result = await JsonSerializer.DeserializeAsync<LaunchResponse>(body,
                        new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
                    if (result is { ProcessId: > 0, Defaults: { } defaults }
                        && defaults.ClientFileName != null && defaults.ClientExecutablePath != null
                        && defaults.ClientWorkingDirectory != null && defaults.InputDirectory != null
                        && defaults.OutputDirectory != null && defaults.TimeoutMilliseconds > 0)
                    {
                        return new(AdminApiStatus.Success, result, status);
                    }
                    return new(AdminApiStatus.Unknown, HttpStatus: status);
                }
                string? code = null;
                try
                {
                    using var json = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
                    if (json.RootElement.ValueKind == JsonValueKind.Object
                        && json.RootElement.TryGetProperty("code", out var value) && value.ValueKind == JsonValueKind.String)
                    {
                        var candidate = value.GetString();
                        if (candidate is "invalid_request" or "unsupported_client_override" or "utility_unavailable"
                            or "client_executable_invalid" or "exchange_configuration_invalid" or "utility_start_failed" or "internal_error")
                        {
                            code = candidate;
                        }
                    }
                }
                catch (JsonException) { }
                return new(response.IsSuccessStatusCode && launch ? AdminApiStatus.Unknown : AdminApiStatus.Failed,
                    HttpStatus: status, Code: code);
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException or JsonException)
            {
                return new(launch ? AdminApiStatus.Unknown : AdminApiStatus.Failed);
            }
        }
    }
}
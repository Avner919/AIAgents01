using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text.Json;

using Exchange.Api;
using Exchange.Api.Services;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Exchange.Tests.Fixtures
{
    public sealed class ApiHostFixture : IAsyncDisposable
    {
        private readonly WebApplication _app;
        private ApiHostFixture(WebApplication app, HttpClient client)
        {
            _app = app;
            Client = client;
        }

        public const string Key = "synthetic-test-key";
        public HttpClient Client { get; }
        public IServiceProvider Services => _app.Services;

        public static async Task<ApiHostFixture> StartAsync(UtilityDeploymentFixture deployment,
            Func<IReadOnlyDictionary<string, string>>? environment = null, IUtilityProcessLauncher? launcher = null,
            Action<WebApplicationBuilder>? configure = null, string? webRoot = null)
        {
            var app = ApiApplication.Build(webRoot == null ? [] : ["--webroot", webRoot], builder =>
            {
                builder.Configuration.Sources.Clear();
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AdminApi:ApiKey"] = Key,
                    ["AdminApi:UtilityPath"] = deployment.UtilityPath
                });
                builder.Logging.ClearProviders();
                builder.WebHost.ConfigureKestrel(o => o.Listen(IPAddress.Loopback, 0));
                builder.Services.AddSingleton(environment ?? (() => deployment.EnvironmentValues()));
                if (launcher != null)
                {
                    builder.Services.AddSingleton(launcher);
                }
                configure?.Invoke(builder);
            });
            try
            {
                await app.StartAsync().WaitAsync(TimeSpan.FromSeconds(10));
                var url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
                return new ApiHostFixture(app, new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(10) });
            }
            catch
            {
                await app.DisposeAsync();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await _app.StopAsync(deadline.Token);
            await _app.DisposeAsync();
        }
    }

    // All files, environment overrides and process handles belong to this fixture.
    public sealed class OwnedApiProcess : IAsyncDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "Exchange.Api.Tests", Guid.NewGuid().ToString("N"));
        private readonly ConcurrentQueue<string> _logs = new();
        private readonly TaskCompletionSource<Uri> _listening = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private Process? _process;
        private Task? _stdout;
        private Task? _stderr;
        public HttpClient Client { get; private set; } = null!;
        public string Logs => string.Join('\n', _logs);

        public async Task StartAsync(UtilityDeploymentFixture deployment, string? jsonKey, string? environmentKey = null,
            string? executablePath = null, string? webRoot = null)
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(Path.Combine(_directory, "appsettings.json"), JsonSerializer.Serialize(new
            {
                AdminApi = new { ApiKey = jsonKey, deployment.UtilityPath }
            }));
            var info = new ProcessStartInfo(executablePath ?? Path.Combine(AppContext.BaseDirectory, "ApiApp", "Exchange.Api.exe"))
            {
                WorkingDirectory = _directory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            info.ArgumentList.Add("--urls");
            info.ArgumentList.Add("http://127.0.0.1:0");
            info.ArgumentList.Add("--contentRoot");
            info.ArgumentList.Add(_directory);
            if (webRoot != null)
            {
                info.ArgumentList.Add("--webroot");
                info.ArgumentList.Add(webRoot);
            }
            info.Environment.Clear();
            foreach (var pair in deployment.EnvironmentValues().Where(p =>
                !p.Key.Replace("__", ":").StartsWith("AdminApi:", StringComparison.OrdinalIgnoreCase)
                && !p.Key.StartsWith("ASPNETCORE_", StringComparison.OrdinalIgnoreCase)
                && !p.Key.StartsWith("DOTNET_", StringComparison.OrdinalIgnoreCase)))
            {
                info.Environment[pair.Key] = pair.Value;
            }
            info.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
            if (environmentKey != null)
            {
                info.Environment["AdminApi__ApiKey"] = environmentKey;
            }
            _process = Process.Start(info) ?? throw new InvalidOperationException("Test API did not start.");
            _stdout = ReadAsync(_process.StandardOutput);
            _stderr = ReadAsync(_process.StandardError);
            var exit = _process.WaitForExitAsync();
            var first = await Task.WhenAny(_listening.Task, exit).WaitAsync(TimeSpan.FromSeconds(10));
            if (first != _listening.Task)
            {
                await Task.WhenAll(_stdout, _stderr).WaitAsync(TimeSpan.FromSeconds(5));
                throw new InvalidOperationException("Test API refused startup.");
            }
            Client = new HttpClient { BaseAddress = await _listening.Task, Timeout = TimeSpan.FromSeconds(10) };
        }

        private async Task ReadAsync(StreamReader reader)
        {
            while (await reader.ReadLineAsync() is { } line)
            {
                // Bound retention; no raw diagnostics are printed by assertions.
                if (_logs.Count < 200)
                {
                    _logs.Enqueue(line);
                }
                const string marker = "Now listening on: ";
                var index = line.IndexOf(marker, StringComparison.Ordinal);
                if (index >= 0 && Uri.TryCreate(line[(index + marker.Length)..].Trim(), UriKind.Absolute, out var uri))
                {
                    _listening.TrySetResult(uri);
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            Client?.Dispose();
            if (_process != null)
            {
                if (!_process.HasExited)
                {
                    _process.Kill();
                }
                await _process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
                await Task.WhenAll(_stdout!, _stderr!).WaitAsync(TimeSpan.FromSeconds(5));
                _process.Dispose();
            }
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }
    }

    public sealed class CapturedApiLogs : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _messages = new();
        public string Text => string.Join('\n', _messages);
        public ILogger CreateLogger(string categoryName) => new CaptureLogger(_messages);
        public void Dispose() { }
        private sealed class CaptureLogger(ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                messages.Enqueue(formatter(state, exception) + exception?.ToString());
            }
        }
    }

    public sealed class CountingLauncher : IUtilityProcessLauncher
    {
        private int _calls;
        public int Calls => _calls;
        public Exception? Failure { get; init; }
        public IUtilityProcessLauncher? Inner { get; init; }
        public UtilityLaunchSnapshot? LastSnapshot { get; private set; }
        public int Start(UtilityLaunchSnapshot snapshot)
        {
            Interlocked.Increment(ref _calls);
            LastSnapshot = snapshot;
            if (Failure != null)
            {
                throw Failure;
            }
            return Inner?.Start(snapshot) ?? 42;
        }
    }
}
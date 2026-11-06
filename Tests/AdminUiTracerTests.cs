using System.Net;
using System.Text;

using Exchange.Api.Components.Pages;
using Exchange.Api.Services;

using Exchange.Tests.Fixtures;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

using Xunit;

namespace Exchange.Tests
{
    public class AdminUiTracerTests
    {
        [Fact]
        public async Task EndToEnd_SignInThenDefaultLaunch_ReturnsAcknowledgementAsync()
        {
            using var deployment = new UtilityDeploymentFixture();
            var launcher = new CountingLauncher();
            await using var host = await ApiHostFixture.StartAsync(deployment, launcher: launcher);
            await using var page = await AdminComponentRenderer.CreateAsync(new AdminApiClient(host.Client));
            Assert.DoesNotContain("Start exchange", page.Text);
            Assert.Equal(0, launcher.Calls);
            await page.SignInAsync(ApiHostFixture.Key);
            Assert.Equal(0, launcher.Calls);
            await page.ClickAsync("Start exchange");
            Assert.Equal(1, launcher.Calls);
            Assert.Contains("42", page.Text);
            foreach (var label in new[] { "Client filename", "Client executable path", "Client working directory",
                "Input directory", "Output directory", "Timeout (milliseconds)" })
            {
                Assert.Contains(label, page.Text);
            }
            Assert.Contains("does not confirm exchange completion", page.Text);
        }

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

    // Exercise render frames and the framework's event/lifecycle dispatcher, without another package.
#pragma warning disable BL0006
    internal sealed class AdminComponentRenderer : Renderer
    {
        private readonly ServiceProvider _services;
        private int _root;
        private int _renders;
        private TaskCompletionSource _changed = Signal();
        private Exception? _error;
        public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();
        public SessionJs JS { get; }

        private AdminComponentRenderer(ServiceProvider services, SessionJs js)
            : base(services, services.GetRequiredService<ILoggerFactory>())
        {
            _services = services;
            JS = js;
        }

        public static async Task<AdminComponentRenderer> CreateAsync(AdminApiClient api, SessionJs? js = null)
        {
            js ??= new SessionJs();
            var services = new ServiceCollection().AddLogging().AddSingleton(api).AddSingleton<IJSRuntime>(js).BuildServiceProvider();
            var renderer = new AdminComponentRenderer(services, js);
            await renderer.Dispatcher.InvokeAsync(async () =>
            {
                renderer._root = renderer.AssignRootComponentId(renderer.InstantiateComponent(typeof(Admin)));
                await renderer.RenderRootComponentAsync(renderer._root);
            });
            await renderer.WaitForAsync(() => renderer._renders >= 2);
            return renderer;
        }

        protected override void HandleException(Exception exception) { _error = exception; }

        protected override Task UpdateDisplayAsync(in RenderBatch renderBatch)
        {
            _renders++;
            var previous = _changed;
            _changed = Signal();
            previous.TrySetResult();
            return Task.CompletedTask;
        }

        private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

        public string Text => string.Concat(Frames().Select(f => f.FrameType switch
        {
            RenderTreeFrameType.Text => f.TextContent,
            RenderTreeFrameType.Markup => f.MarkupContent,
            _ => ""
        }));

        private RenderTreeFrame[] Frames()
        {
            if (_error != null) { throw new InvalidOperationException("Component rendering failed.", _error); }
            var frames = GetCurrentRenderTreeFrames(_root);
            return frames.Array.Take(frames.Count).ToArray();
        }

        private (ulong Handler, bool Disabled) Find(string tag, string? text, string eventName)
        {
            var frames = Frames();
            for (var i = 0; i < frames.Length; i++)
            {
                var frame = frames[i];
                if (frame.FrameType != RenderTreeFrameType.Element || frame.ElementName != tag) { continue; }
                var contents = string.Concat(frames.Skip(i + 1).Take(frame.ElementSubtreeLength - 1)
                    .Select(f => f.FrameType == RenderTreeFrameType.Text ? f.TextContent : f.FrameType == RenderTreeFrameType.Markup ? f.MarkupContent : ""));
                if (text != null && !contents.Contains(text, StringComparison.Ordinal)) { continue; }
                var attributes = frames.Skip(i + 1).TakeWhile(f => f.FrameType == RenderTreeFrameType.Attribute).ToArray();
                return (attributes.Single(f => f.AttributeName == eventName).AttributeEventHandlerId,
                    attributes.Any(f => f.AttributeName == "disabled" && f.AttributeValue is true));
            }
            throw new InvalidOperationException("Rendered control not found: " + tag);
        }

        public bool LaunchDisabled => Find("button", "Start exchange", "onclick").Disabled;

        public Task ClickAsync(string text) => EventAsync("button", text, "onclick", new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        public async Task SignInAsync(string key)
        {
            await EventAsync("input", null, "onchange", new ChangeEventArgs { Value = key });
            await EventAsync("form", null, "onsubmit", EventArgs.Empty);
        }

        private Task EventAsync(string tag, string? text, string eventName, EventArgs args) => Dispatcher.InvokeAsync(async () =>
        {
            var control = Find(tag, text, eventName);
            await DispatchEventAsync(control.Handler, null, args);
            if (_error != null) { throw new InvalidOperationException("Component event failed.", _error); }
        });

        public Task WaitForAsync(Func<bool> predicate) => Dispatcher.InvokeAsync(async () =>
        {
            while (!predicate())
            {
                if (_error != null) { throw new InvalidOperationException("Component failed.", _error); }
                await _changed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            }
        });

        public new async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            await _services.DisposeAsync();
        }
    }
#pragma warning restore BL0006

    internal sealed class SessionJs : IJSRuntime
    {
        public string? Stored { get; set; }
        public bool Fail { get; set; }
        public Func<string, object?[]?, Task>? BeforeInvoke { get; set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, default, args);

        public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (BeforeInvoke != null) { await BeforeInvoke(identifier, args); }
            if (Fail) { throw new JSException("Synthetic unavailable storage."); }
            if (identifier == "sessionStorage.getItem") { return Stored is null ? default! : (TValue)(object)Stored; }
            if (identifier == "sessionStorage.setItem") { Stored = (string)args![1]!; }
            if (identifier == "sessionStorage.removeItem") { Stored = null; }
            return default!;
        }
    }
}
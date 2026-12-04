using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using Prometheus;

namespace Exchange.Api.Monitoring
{
    public static class ApplicationMonitoring
    {
        public static void AddApplicationMonitoring(this IServiceCollection services)
        {
            services.AddSingleton(_ => Metrics.NewCustomRegistry());
            services.AddHealthChecks().AddCheck<ExchangeReadinessCheck>("exchange", tags: ["ready"],
                timeout: TimeSpan.FromSeconds(2));
        }

        public static void UseApplicationMonitoring(this WebApplication app)
        {
            var registry = app.Services.GetRequiredService<CollectorRegistry>();
            var readiness = Metrics.WithCustomRegistry(registry).CreateGauge("exchange_api_ready",
                "Whether the API is ready to serve its configured mode (1 ready, 0 not ready).");
            var health = app.Services.GetRequiredService<HealthCheckService>();
            registry.AddBeforeCollectCallback(async cancellationToken =>
            {
                var report = await health.CheckHealthAsync(check => check.Tags.Contains("ready"), cancellationToken);
                readiness.Set(report.Status == HealthStatus.Healthy ? 1 : 0);
            });

            app.UseRouting();
            // Capture the final status, including authorization failures and sanitized exception responses.
            app.UseHttpMetrics(options => options.ConfigureMeasurements(measurement => measurement.Registry = registry));
            app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
            app.MapHealthChecks("/health/ready", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("ready")
            }).AllowAnonymous();
            // Internal telemetry only: no headers, query strings, credentials or configured paths as labels.
            app.MapMetrics("/metrics", registry).AllowAnonymous().ExcludeFromDescription();
        }
    }
}
using Exchange.Api.Options;
using Exchange.Api.Services;

using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Exchange.Api.Monitoring
{
    public sealed class ExchangeReadinessCheck(ApiOptions options, UtilityLaunchPreparation preparation) : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!options.EnableExchange)
            {
                return Task.FromResult(HealthCheckResult.Healthy());
            }
            try
            {
                // Inspect deployment assets only. Health probes must never start or stop a process.
                preparation.Prepare();
                return Task.FromResult(HealthCheckResult.Healthy());
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Do not attach raw configuration/OS exceptions to health results or their logs.
                return Task.FromResult(HealthCheckResult.Unhealthy("utility_unavailable"));
            }
        }
    }
}
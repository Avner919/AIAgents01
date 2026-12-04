# Health checks and monitoring

## API endpoints

| Endpoint | Purpose | Result |
| --- | --- | --- |
| `/health/live` | HTTP process availability; no dependency checks | `200 Healthy` while the host serves requests |
| `/health/ready` | Can this API serve its configured mode? | `200 Healthy`, or `503 Unhealthy` if the Windows deployment assets become invalid |
| `/metrics` | Prometheus text-format metrics | HTTP request count/duration/in-progress and `exchange_api_ready` |

The health endpoints are anonymous, return no configuration details and disable response caching.
Readiness in web-only mode is healthy without a Windows utility. With exchange enabled, it reuses
read-only deployment validation: utility/configuration/client files and parseable settings. It does not
start or stop any process, contact the external exchange system, or prove a successful real exchange.
Startup still refuses a missing API key or an initially invalid enabled utility deployment.

`exchange_api_ready` is recomputed at each scrape: `1` for healthy readiness and `0` otherwise.
Each API host owns its own metrics registry. Labels use bounded HTTP route metadata and status codes;
they do not include raw paths, query strings, API keys, credentials or exception text. The `/metrics`
scrape itself is excluded from HTTP request metrics. API request measurements include sanitized 500
responses and authentication failures; they describe HTTP admission, not exchange completion.

Example read-only verification after starting your configured API:

```powershell
Invoke-WebRequest http://127.0.0.1:5080/health/live
Invoke-WebRequest http://127.0.0.1:5080/health/ready
Invoke-WebRequest http://127.0.0.1:5080/metrics
```

## Docker Desktop Kubernetes configuration

The [API deployment](../deploy/kubernetes/deployment.yaml) uses dedicated startup/liveness and readiness
probes. The normal Service routes only to ready Pods. A separate headless `exchange-api-metrics` Service
has `publishNotReadyAddresses: true`, so Prometheus can still scrape readiness failures. This static
scrape setup is intended for the current single API replica. For multiple replicas, use Pod discovery
and per-Pod targets before scaling; a single Service target cannot reliably represent every replica.

The [monitoring Kustomize bundle](../deploy/monitoring/kustomization.yaml) adds Prometheus 3.16.0 and
Grafana 13.3.2 in `exchange-local`, without requiring Prometheus Operator or extra CRDs/RBAC.
Both run without root, a service-account token or privilege escalation. Prometheus stores seven days
of metrics, capped at 1 GB, on a 2 GiB PVC. Grafana stores its database on a 1 GiB PVC. A default
StorageClass must exist. Deleting these PVCs removes the corresponding history and settings.

No images have been built or deployed as part of preparing this configuration.
Follow the [API deployment guide](docker-desktop-kubernetes.md) first. Rebuild the API image with these
changes, load it into the selected Docker Desktop cluster if needed, and update the API deployment
and Services before installing monitoring:

```powershell
kubectl --context docker-desktop apply -f deploy/kubernetes/deployment.yaml -f deploy/kubernetes/service.yaml
kubectl --context docker-desktop -n exchange-local rollout restart deployment/exchange-api
```

Create Grafana's own administrator Secret manually. It does not need the Exchange API key:

```powershell
$grafanaPassword = [System.Net.NetworkCredential]::new('', (Read-Host 'Choose a Grafana admin password' -AsSecureString)).Password
if ([string]::IsNullOrWhiteSpace($grafanaPassword)) { throw 'Password must not be blank.' }
try {
    @{
        apiVersion = 'v1'
        kind = 'Secret'
        metadata = @{ name = 'grafana-admin'; namespace = 'exchange-local' }
        type = 'Opaque'
        stringData = @{ 'admin-user' = 'admin'; 'admin-password' = $grafanaPassword }
    } | ConvertTo-Json -Depth 4 | kubectl --context docker-desktop apply -f -
} finally {
    $grafanaPassword = $null
}
kubectl --context docker-desktop apply -k deploy/monitoring
kubectl --context docker-desktop -n exchange-local rollout status deployment/prometheus --timeout=120s
kubectl --context docker-desktop -n exchange-local rollout status deployment/grafana --timeout=120s
```

The Secret initializes the Grafana administrator only on the first start with an empty database.
Changing it after that does not rotate the stored Grafana password; use Grafana's supported password
reset flow. No default administrator password or anonymous Grafana login is configured.

Open each UI through a separate terminal, bound only to loopback:

```powershell
kubectl --context docker-desktop -n exchange-local port-forward --address 127.0.0.1 service/prometheus 9090:9090
kubectl --context docker-desktop -n exchange-local port-forward --address 127.0.0.1 service/grafana 3000:3000
```

Use <http://127.0.0.1:9090/targets> to confirm `exchange-api` is UP and
<http://127.0.0.1:9090/alerts> to inspect alerts. At <http://127.0.0.1:3000>, sign in with your Grafana
credentials and open **Exchange -> Exchange API**. The provisioned datasource and dashboard show
availability, readiness, exchange request rate, HTTP statuses and p95 request latency. Empty traffic
panels before any exchange API requests are expected; probes still provide availability/readiness.

All Services are internal ClusterIP/headless Services; no Ingress, NodePort or LoadBalancer is added.
Health and metrics are intentionally unauthenticated, as is Prometheus's internal UI. Keep them on a
trusted local cluster/loopback. Add network controls and TLS/authentication before external exposure.

## Alert rules and verification

- `ExchangeApiDown`: scraping fails or the target series is absent for two minutes.
- `ExchangeApiNotReady`: readiness stays at zero for one minute.
- `ExchangeApiInternalErrors`: over 5% HTTP 500 responses for five minutes, with at least 20 exchange
  requests in the preceding five minutes. Expected web-only HTTP 503 responses do not trigger it.
- `ExchangeApiSlow`: request p95 exceeds two seconds for five minutes, with the same minimum traffic.

Alerts are evaluated by Prometheus and visible in its UI. Notification delivery is not configured:
an Alertmanager receiver/destination is needed for email, chat or paging. Nothing is sent externally.
This stack does not collect application logs, traces, cluster-wide node metrics or real exchange outcomes.

Validate configuration without deploying, using kubectl and the matching Prometheus `promtool` binary:

```powershell
kubectl kustomize deploy/monitoring
promtool check rules deploy/monitoring/alerts.yml
promtool test rules deploy/monitoring/alerts.test.yml
dotnet test AIPractice1.slnx
```

For `promtool check config`, paths in the production config assume the container's `/etc/prometheus`
mount. Use the config inside the Prometheus container or adjust only a temporary validation copy.
Kustomize hashes ConfigMap names, so applying configuration changes rolls the relevant Pods. Remove
workloads with `kubectl --context docker-desktop delete -k deploy/monitoring` only when you intend to
remove this dedicated stack; review PVC backup/retention needs first.

References: [ASP.NET Core health checks](https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-8.0),
[prometheus-net](https://github.com/prometheus-net/prometheus-net),
[Grafana provisioning](https://grafana.com/docs/grafana/latest/administration/provisioning/).

# API/UI on Docker Desktop Kubernetes

These are operator instructions; no image build or deployment was performed when adding these files.
Run the PowerShell commands below from the repository root when you choose to deploy.

## Scope

The Linux image runs the ASP.NET Core API, Swagger and Blazor administrator UI only.
`AdminApi__EnableExchange=false` skips Windows utility validation at startup and rejects authenticated
exchange launches with HTTP 503 and code `exchange_disabled`. The UI displays an explanatory message.
API-key authentication remains required. The Windows utility and external client are not installed,
mounted or executed, and no exchange credentials are needed. The ASP.NET Core runtime is still
required to host the API and is supplied by the final Docker image stage.

Outside this configuration, `AdminApi:EnableExchange` defaults to `true`, preserving Windows deployment behavior.
Do not enable it in the Linux image: the real exchange implementation requires Windows.
Docker Desktop Kubernetes cannot host that Windows implementation directly; its Kubernetes settings
are unavailable in Windows-container mode.

The build context uses an allowlist of source/project/web asset files. Local API settings, utility JSON
settings, credentials, external executables and generated output are excluded. The referenced Exchange
assembly is compiled because the API uses its types; the separate utility deployment is not packaged.

## 1. Prepare Docker Desktop

Use Linux containers. Enable Kubernetes in Docker Desktop and wait for it to become ready.
For the **kind** provisioner, enable the **containerd image store** in Docker Desktop settings;
kind does not support the classic Docker image store. The kubeadm provisioner supports both stores.
Use the default Docker Desktop builder so the image is loaded into the local engine, not a remote builder.

Check the target explicitly before each cluster-changing command:

```powershell
docker info --format '{{.OSType}}'
kubectl --context docker-desktop get nodes -L kubernetes.io/os
```

The engine and nodes must report Linux. Every Kubernetes command here names `docker-desktop`
explicitly to avoid changing another cluster selected in your current context.

## 2. Test and build locally

```powershell
dotnet test AIPractice1.slnx
docker build --tag exchange-api:local --file Dockerfile .
```

The manifest uses `imagePullPolicy: Never`: Kubernetes must find this exact image tag locally.
Nothing is pushed to a registry. If a pod reports `ErrImageNeverPull`, check the selected Docker engine,
builder and image store, then rebuild into Docker Desktop's local engine. Do not substitute an image
from an unrelated registry.

For a kind-backed cluster whose nodes do not already see the local image, install the kind CLI,
identify the Docker Desktop cluster with `kind get clusters`, and load the image into that cluster's
nodes before applying the Deployment:

```powershell
kind get clusters
# Replace YOUR_DESKTOP_CLUSTER with the verified Docker Desktop kind cluster name.
kind load docker-image exchange-api:local --name YOUR_DESKTOP_CLUSTER
```

Repeat the image load after each rebuild when using this route. See the
[kind local-image instructions](https://kind.sigs.k8s.io/docs/user/quick-start/#loading-an-image-into-your-cluster).

## 3. Create the namespace and API-key Secret

```powershell
kubectl --context docker-desktop apply -f deploy/kubernetes/namespace.yaml
$apiKey = [System.Net.NetworkCredential]::new('', (Read-Host 'Choose an API key' -AsSecureString)).Password
if ([string]::IsNullOrWhiteSpace($apiKey)) { throw 'API key must not be blank.' }
try {
    @{
        apiVersion = 'v1'
        kind = 'Secret'
        metadata = @{ name = 'exchange-api'; namespace = 'exchange-local' }
        type = 'Opaque'
        stringData = @{ 'api-key' = $apiKey }
    } | ConvertTo-Json -Depth 4 | kubectl --context docker-desktop apply -f -
} finally {
    $apiKey = $null
}
```

Enter your own key at the prompt and retain it for UI sign-in. The command sends it through stdin;
no secret manifest or credentials are checked into the repository. Kubernetes Secrets are not
automatically encrypted at rest; keep this local cluster under your control.

## 4. Install and inspect

```powershell
kubectl --context docker-desktop apply -f deploy/kubernetes/deployment.yaml -f deploy/kubernetes/service.yaml
kubectl --context docker-desktop -n exchange-local rollout status deployment/exchange-api --timeout=120s
kubectl --context docker-desktop -n exchange-local get pods,services
kubectl --context docker-desktop -n exchange-local logs deployment/exchange-api --tail=100
```

One replica avoids distributing Blazor server circuits across pods. Restarting a pod interrupts active
UI sessions; this local setup does not persist data-protection keys or circuit state. Startup and liveness
use `/health/live`; readiness uses `/health/ready`. These probes never launch exchange.
See [health checks and monitoring](monitoring.md) for Prometheus, Grafana and alert configuration.

## 5. Open locally

Keep this command running in a separate terminal:

```powershell
kubectl --context docker-desktop -n exchange-local port-forward --address 127.0.0.1 service/exchange-api 5081:80
```

Open <http://127.0.0.1:5081/admin> for the UI or <http://127.0.0.1:5081/> for Swagger.
Sign in with the key you supplied. The UI's server-side API client calls the same container at
`127.0.0.1:5080`; changing the forwarded host port does not affect that connection.
This setup exposes only a loopback port; use HTTPS before exposing API-key traffic beyond the machine.
Launch attempts display "Exchange execution is disabled in this web-only deployment."

## 6. Update or remove

After changing code, rebuild the same local tag and restart the pod (also required after rotating the Secret):

```powershell
docker build --tag exchange-api:local --file Dockerfile .
kubectl --context docker-desktop -n exchange-local rollout restart deployment/exchange-api
kubectl --context docker-desktop -n exchange-local rollout status deployment/exchange-api --timeout=120s
```

To remove everything installed in this dedicated namespace, including the Secret:

```powershell
kubectl --context docker-desktop delete namespace exchange-local
```

## References

- [Docker Desktop Kubernetes](https://docs.docker.com/desktop/use-desktop/kubernetes/)
- [Docker Desktop settings and Windows-container limitation](https://docs.docker.com/desktop/settings-and-maintenance/settings/)
- [.NET 8 container non-root user](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-8/containers)
- [Windows workloads require Windows Kubernetes nodes](https://kubernetes.io/docs/concepts/windows/user-guide/)

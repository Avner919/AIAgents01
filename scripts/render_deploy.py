"""Deploy a tested commit to Render without printing credentials."""

import json
import os
import re
import sys
import time
from urllib.error import HTTPError, URLError
from urllib.parse import parse_qsl, urlencode, urlsplit, urlunsplit
from urllib.request import Request, urlopen


class DeploymentError(RuntimeError):
    pass


def request_json(url, token, body=None):
    headers = {"Accept": "application/json", "User-Agent": "AIAgents01-deployment"}
    if token:
        headers["Authorization"] = "Bearer " + token
    data = None
    if body is not None:
        data = json.dumps(body).encode()
        headers["Content-Type"] = "application/json"
    try:
        with urlopen(Request(url, data=data, headers=headers), timeout=30) as response:
            return json.load(response)
    except HTTPError as error:
        code = error.code
        error.close()
        raise DeploymentError(f"Deployment API returned HTTP {code}.") from None
    except (URLError, OSError, ValueError):
        raise DeploymentError("Deployment API request failed.") from None


def deploy(service_id, commit, api_key, base_url, timeout=1500, interval=10, deploy_hook=""):
    address = urlsplit(base_url)
    hook = urlsplit(deploy_hook)
    hook_query = parse_qsl(hook.query, keep_blank_values=True)
    if (not api_key or not re.fullmatch(r"srv-[a-zA-Z0-9]+", service_id)
            or not re.fullmatch(r"[a-f0-9]{40}", commit)
            or address.scheme != "https" or not address.hostname
            or not address.hostname.endswith(".onrender.com")
            or address.netloc != address.hostname or address.path not in ("", "/")
            or address.query or address.fragment
            or hook.scheme != "https" or hook.netloc != "api.render.com"
            or hook.path != "/deploy/" + service_id or hook.fragment
            or len(hook_query) != 1 or hook_query[0][0] != "key" or not hook_query[0][1]):
        raise DeploymentError("Set a matching service deploy hook, read-only API key, HTTPS onrender.com URL, and full SHA.")

    endpoint = "https://api.render.com/v1/services/" + service_id + "/deploys"
    deadline = time.monotonic() + timeout
    trigger = urlunsplit((hook.scheme, hook.netloc, hook.path,
                         urlencode(hook_query + [("ref", commit)]), ""))
    result = request_json(trigger, "", {})
    deploy_id = result.get("deploy", {}).get("id", "")
    if not re.fullmatch(r"dep-[a-zA-Z0-9]+", deploy_id):
        raise DeploymentError("Render did not return a deployment ID.")

    pending = {"created", "queued", "build_in_progress", "pre_deploy_in_progress", "update_in_progress"}
    while time.monotonic() < deadline:
        result = request_json(endpoint + "/" + deploy_id, api_key)
        status = result.get("status")
        if status == "live":
            if result.get("commit", {}).get("id") != commit:
                raise DeploymentError("Render deployed a different commit.")
            break
        if status not in pending:
            raise DeploymentError("Render deployment failed, was canceled, or returned an unsupported status.")
        time.sleep(interval)
    else:
        raise DeploymentError("Timed out waiting for Render deployment; check Render before retrying.")

    while time.monotonic() < deadline:
        try:
            # Never send either provider credential to the application.
            with urlopen(Request(base_url.rstrip("/") + "/health/ready"), timeout=30) as response:
                if response.read(64).strip() == b"Healthy":
                    return deploy_id
        except HTTPError as error:
            error.close()
        except (URLError, OSError):
            pass
        time.sleep(interval)
    raise DeploymentError("Deployment is live but readiness did not become healthy.")


def verify_main(repository, commit, token):
    result = request_json("https://api.github.com/repos/" + repository + "/git/ref/heads/main", token)
    if result.get("object", {}).get("sha") != commit:
        raise DeploymentError("Main has advanced; use the CI run for the current main commit.")


def verify_production_approval(repository, token):
    result = request_json("https://api.github.com/repos/" + repository + "/environments/production", token)
    rules = result.get("protection_rules", [])
    if not any(rule.get("type") == "required_reviewers" and rule.get("reviewers") for rule in rules):
        raise DeploymentError("Production requires a GitHub Environment with required reviewers.")


def main():
    try:
        commit = os.environ.get("DEPLOY_COMMIT", "")
        repository = os.environ.get("GITHUB_REPOSITORY", "")
        token = os.environ.get("GITHUB_TOKEN", "")
        target = os.environ.get("TARGET_ENVIRONMENT", "")
        if (os.environ.get("GITHUB_REF") != "refs/heads/main"
                or os.environ.get("GITHUB_EVENT_NAME") != "workflow_run"
                or os.environ.get("TRIGGER_EVENT") not in ("push", "workflow_dispatch")
                or not re.fullmatch(r"[a-f0-9]{40}", commit)
                or not re.fullmatch(r"[\w.-]+/[\w.-]+", repository)
                or not token or target not in ("demo", "production")):
            raise DeploymentError("Deployments require successful CI from a main push or main workflow dispatch.")
        if target == "production":
            verify_production_approval(repository, token)
        verify_main(repository, commit, token)
        deployment = deploy(os.environ.get("RENDER_SERVICE_ID", ""), commit,
                            os.environ.get("RENDER_API_KEY", ""), os.environ.get("RENDER_URL", ""),
                            deploy_hook=os.environ.get("RENDER_DEPLOY_HOOK", ""))
        print(f"Render deployment {deployment} is live and ready at commit {commit}.")
        return 0
    except DeploymentError as error:
        print(str(error), file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())

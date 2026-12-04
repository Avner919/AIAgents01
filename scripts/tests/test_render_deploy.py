"""Deployment boundaries: commit identity, approval, failures, and credentials."""

import io
import json
import os
import sys
import unittest
from pathlib import Path
from unittest.mock import patch
from urllib.error import HTTPError

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import render_deploy

SHA = "a" * 40


class RenderDeployTests(unittest.TestCase):
    def setUp(self):
        self.requests = []

    def transport(self, responses):
        def respond(request, timeout):
            self.requests.append(request)
            result = responses.pop(0)
            if isinstance(result, Exception):
                raise result
            data = result if isinstance(result, bytes) else json.dumps(result).encode()
            return io.BytesIO(data)
        return patch.object(render_deploy, "urlopen", side_effect=respond)

    def deploy(self, **overrides):
        arguments = dict(service_id="srv-demo", commit=SHA, api_key="render-test-key",
                         base_url="https://demo.onrender.com", timeout=1, interval=0,
                         deploy_hook="https://api.render.com/deploy/srv-demo?key=test-hook-key")
        arguments.update(overrides)
        return render_deploy.deploy(**arguments)

    def test_exact_commit_waits_for_live_and_checks_health_without_credentials(self):
        with self.transport([
            {"deploy": {"id": "dep-test"}},
            {"status": "build_in_progress", "commit": {"id": SHA}},
            {"status": "live", "commit": {"id": SHA}},
            b"Healthy",
        ]):
            self.assertEqual("dep-test", self.deploy())
        self.assertEqual("https://api.render.com/deploy/srv-demo?key=test-hook-key&ref=" + SHA,
                         self.requests[0].full_url)
        self.assertIsNone(self.requests[0].get_header("Authorization"))
        self.assertEqual("https://api.render.com/v1/services/srv-demo/deploys/dep-test",
                         self.requests[2].full_url)
        self.assertEqual("https://demo.onrender.com/health/ready", self.requests[3].full_url)
        self.assertIsNone(self.requests[3].get_header("Authorization"))

    def test_service_hook_triggers_deploy_without_workspace_write_credentials(self):
        with self.transport([
            {"deploy": {"id": "dep-test"}}, {"status": "live", "commit": {"id": SHA}}, b"Healthy"
        ]):
            self.deploy(deploy_hook="https://api.render.com/deploy/srv-demo?key=test-hook-key")
        self.assertEqual("https://api.render.com/deploy/srv-demo?key=test-hook-key&ref=" + SHA,
                         self.requests[0].full_url)
        self.assertIsNone(self.requests[0].get_header("Authorization"))
        self.assertEqual("Bearer render-test-key", self.requests[1].get_header("Authorization"))

    def test_failed_or_canceled_deploy_never_counts_as_success(self):
        for status in ("build_failed", "update_failed", "pre_deploy_failed", "canceled", "deactivated"):
            with self.subTest(status=status), self.transport([
                {"deploy": {"id": "dep-test"}}, {"status": status, "commit": {"id": SHA}}
            ]), self.assertRaises(render_deploy.DeploymentError):
                self.deploy()

    def test_wrong_live_commit_is_rejected(self):
        with self.transport([
            {"deploy": {"id": "dep-test"}}, {"status": "live", "commit": {"id": "b" * 40}}
        ]), self.assertRaises(render_deploy.DeploymentError):
            self.deploy()

    def test_unhealthy_response_is_retried_until_healthy(self):
        with self.transport([
            {"deploy": {"id": "dep-test"}}, {"status": "live", "commit": {"id": SHA}},
            b"Unhealthy", b"Healthy",
        ]):
            self.deploy()
        self.assertEqual(4, len(self.requests))

    def test_timeout_does_not_report_live(self):
        with self.transport([{"deploy": {"id": "dep-test"}}]), self.assertRaises(render_deploy.DeploymentError):
            self.deploy(timeout=0)

    def test_invalid_configuration_never_contacts_render(self):
        for arguments in ({"api_key": ""}, {"service_id": "../other"}, {"commit": "main"},
                          {"base_url": "http://demo.onrender.com"},
                          {"base_url": "https://example.com@evil.test"},
                          {"deploy_hook": "https://api.render.com/deploy/srv-production?key=other"},
                          {"deploy_hook": "https://evil.test/deploy/srv-demo?key=other"},
                          {"deploy_hook": ""}):
            with self.subTest(arguments=arguments), self.transport([]), self.assertRaises(render_deploy.DeploymentError):
                self.deploy(**arguments)
        self.assertEqual([], self.requests)

    def test_http_error_is_sanitized_and_post_is_not_retried(self):
        failure = HTTPError("https://api.render.com", 401, "render-test-key", {}, None)
        with self.transport([failure]), self.assertRaises(render_deploy.DeploymentError) as raised:
            self.deploy()
        self.assertNotIn("render-test-key", str(raised.exception))
        self.assertEqual(1, len(self.requests))

    def test_stale_main_commit_is_rejected_before_deployment(self):
        with self.transport([{"object": {"sha": "b" * 40}}]), self.assertRaises(render_deploy.DeploymentError):
            render_deploy.verify_main("Avner919/AIAgents01", SHA, "github-test-key")

    def test_main_verification_uses_only_github_token(self):
        with self.transport([{"object": {"sha": SHA}}]):
            render_deploy.verify_main("Avner919/AIAgents01", SHA, "github-test-key")
        self.assertEqual("https://api.github.com/repos/Avner919/AIAgents01/git/ref/heads/main",
                         self.requests[0].full_url)
        self.assertEqual("Bearer github-test-key", self.requests[0].get_header("Authorization"))

    def test_production_fails_closed_without_required_reviewer(self):
        for rules in ([], [{"type": "required_reviewers", "reviewers": []}]):
            with self.subTest(rules=rules), self.transport([{"protection_rules": rules}]), \
                    self.assertRaises(render_deploy.DeploymentError):
                render_deploy.verify_production_approval("Avner919/AIAgents01", "github-test-key")

    def test_production_accepts_configured_required_reviewer(self):
        with self.transport([{"protection_rules": [
            {"type": "required_reviewers", "reviewers": [{"type": "User", "reviewer": {"login": "Avner919"}}]}
        ]}]):
            render_deploy.verify_production_approval("Avner919/AIAgents01", "github-test-key")

    def test_cli_rejects_pr_and_non_main_context_without_network_requests(self):
        for overrides in ({"GITHUB_REF": "refs/heads/feature"}, {"TRIGGER_EVENT": "pull_request"},
                          {"GITHUB_EVENT_NAME": "push"}, {"DEPLOY_COMMIT": "main"}):
            environment = {"GITHUB_REF": "refs/heads/main", "GITHUB_EVENT_NAME": "workflow_run",
                           "TRIGGER_EVENT": "push", "DEPLOY_COMMIT": SHA,
                           "GITHUB_REPOSITORY": "Avner919/AIAgents01", "GITHUB_TOKEN": "github-test-key",
                           "TARGET_ENVIRONMENT": "demo"}
            environment.update(overrides)
            with self.subTest(overrides=overrides), patch.dict(os.environ, environment, clear=True), \
                    self.transport([]), patch("sys.stderr", new_callable=io.StringIO):
                self.assertEqual(1, render_deploy.main())
        self.assertEqual([], self.requests)

    def test_cli_production_without_reviewers_never_calls_render(self):
        environment = {"GITHUB_REF": "refs/heads/main", "GITHUB_EVENT_NAME": "workflow_run",
                       "TRIGGER_EVENT": "push", "DEPLOY_COMMIT": SHA,
                       "GITHUB_REPOSITORY": "Avner919/AIAgents01", "GITHUB_TOKEN": "github-test-key",
                       "TARGET_ENVIRONMENT": "production"}
        with patch.dict(os.environ, environment, clear=True), self.transport([{"protection_rules": []}]), \
                patch("sys.stderr", new_callable=io.StringIO):
            self.assertEqual(1, render_deploy.main())
        self.assertEqual(1, len(self.requests))
        self.assertEqual("https://api.github.com/repos/Avner919/AIAgents01/environments/production",
                         self.requests[0].full_url)


if __name__ == "__main__":
    unittest.main()

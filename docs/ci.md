# GitHub Actions and the merge gate

## Repository protection

The active [main-ci ruleset](https://github.com/Avner919/AIAgents01/settings/rules/28745426)
targets the default branch (`main`), requires a PR and the `Tests (Windows)` check on an up-to-date
branch, blocks force pushes/deletion, and has no bypass actors. The check was added manually before
its first run, so its source is currently **Any source**; bind it to **GitHub Actions** once that source
appears after the first workflow run. Until the workflow is published and reports the required check,
PRs remain blocked waiting for it.

## Workflow

[CI](../.github/workflows/ci.yml) runs on every pull request, including draft PRs, and reruns
when its commits or base branch change. It also runs on pushes to `main`, merge-queue groups,
and manual dispatch. There are no branch/path filters on PRs and no conditional skips on the test job.
First-time fork contributors may need a maintainer to approve their workflow run in GitHub.

The stable required check name is **`Tests (Windows)`**, from workflow **`CI`**.
It uses a fresh GitHub-hosted `windows-2022` runner because the existing process and packaging tests
expect Windows executable files. SDK .NET 10 supports the `.slnx` solution; .NET 8 is also installed
to run the current `net8.0` applications and tests. Migrating away from unsupported .NET 8 remains
a separate task; this workflow does not change application target frameworks.

The job restores and builds the solution in Release, installs Playwright Chromium, and executes:

```powershell
dotnet test AIPractice1.slnx --configuration Release --no-build --no-restore --logger "trx;LogFileName=tests.trx" --logger "console;verbosity=normal" --results-directory TestResults
```

A test failure makes the job fail. An additional guard rejects zero executed tests, non-passed results
(including skipped tests), and reports without at least five `AdminBrowserE2ETests` results.
Only TRX reports are uploaded, including when tests fail; build output and deployment settings are not
uploaded. Reports expire after seven days. The browser tests use synthetic keys and web-only hosts;
the other process tests use their test-owned harmless utilities. The test job performs no deployment or real exchange.
It also runs isolated Python checks for Render deployment safeguards. After a successful main CI run,
the separate [Render delivery workflow](../.github/workflows/deploy-render.yml) can deploy demo and queue
production for manual approval. See [Render setup](render.md) for environments, secrets, and activation flags.

The workflow uses a read-only token, does not persist checkout credentials, and pins official actions
to commit SHAs. It uses `pull_request`, not the privileged `pull_request_target` event. New pushes cancel
obsolete runs for the same PR. Do not reuse the check name in another workflow.

## Enforce blocking merges on GitHub

**The YAML file alone does not block merges.** An administrator must enable a required status check
in the repository's server-side branch protection or ruleset. Local files cannot enable this setting.
The workflow and the browser tests/fixtures/Playwright reference must be committed and pushed together;
their current working-tree presence does not make them available to GitHub runners.

After the workflow has run once on a PR:

1. Open [repository rulesets](https://github.com/Avner919/AIAgents01/settings/rules).
2. Edit the existing ruleset for `main`, or create a branch ruleset named `main-ci` if none exists.
   Preserve existing protections. Set enforcement to **Active** and target `main` (or the default branch).
3. Enable **Require a pull request before merging** to prevent direct pushes around PR checks.
4. Enable **Require status checks to pass** and add **`Tests (Windows)`** from **GitHub Actions**.
5. Require the branch to be up to date before merging. Leave bypass actors empty so normal administrator
   pushes/merges are also subject to the gate. Preserve stronger existing rules.
6. Save and reopen the rule to verify its target, enforcement and required check.

With classic branch protection, select the same required check under Settings -> Branches, enable
**Require status checks to pass before merging**, **Require branches to be up to date before merging**,
and **Do not allow bypassing the above settings**. Require a PR before merging there as well.
GitHub plan/repository visibility can limit availability of these protections.

Pending, failed, cancelled and timed-out required checks must prevent merging. The job deliberately has
no `if` condition or `continue-on-error`, since GitHub can accept skipped/neutral required checks.
A `[skip ci]` commit message does not grant permission to merge without the required check.

## Verify the gate

Use a temporary PR after enabling the protection:

1. Confirm the full test job runs and all five browser scenarios appear in its TRX artifact.
2. Introduce a deliberate failing assertion in that temporary PR and push it; confirm the check is red
   and GitHub marks merging as blocked. Do not merge this commit.
3. Correct the assertion, push again, and confirm the new green result removes the test-check blocker.
4. Verify that a missing/cancelled check does not allow merging and that bypass is not enabled.

Do not treat a local successful test run as proof that server-side protection is active.

## References

- [GitHub protected branches and required checks](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches)
- [Merge-queue workflow events](https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows#merge_group)
- [Playwright .NET setup](https://playwright.dev/dotnet/docs/intro)

# Code signing setup (maintainer guide)

Releases are signed for free through the [SignPath Foundation](https://signpath.org), which provides code-signing
certificates for open-source projects. The build workflow already contains the signing step. It stays switched off
until the steps below are done, so builds keep working in the meantime.

**What gets signed:** only release builds, meaning a pushed tag starting with `v` (for example `v1.0.1`). Ordinary
pushes and pull requests are never signed.

## 1. Apply to the SignPath Foundation

1. Go to <https://signpath.org> and use the application form for open-source projects.
2. Fill in the project details:
   - Repository: `https://github.com/PeterDBNL/ActiveDisplaySwitcher`
   - License: MIT (see [`LICENSE`](../LICENSE))
   - Build system: GitHub Actions (`.github/workflows/build.yml`)
   - Code signing policy: the [*Code signing policy*](../README.md#code-signing-policy) section of the README
3. Wait for approval. SignPath reviews each project, which can take a while. They may ask for changes; that section of
   the README is usually what they check.

## 2. Set up the project in SignPath

Once you're approved and have access to SignPath:

1. **Project:** create a project with the slug `ActiveDisplaySwitcher` (or another slug; see step 3).
2. **Trusted build system:** link the project to *GitHub.com* as a trusted build system, and connect it to this repository.
3. **Artifact configuration:** open the project's default artifact configuration and paste in the contents of
   [`.signpath/artifact-configuration.xml`](../.signpath/artifact-configuration.xml).
4. **Signing policy:** create (or use) a policy with the slug `release-signing`, using the release certificate the
   Foundation provides. Add yourself as an approver if you want to approve each release by hand.
5. **CI user:** create a CI user (an API token) that may submit signing requests for this project and policy. Copy the token.
6. Note your **organization ID** (shown in SignPath's organization settings).

## 3. Add the credentials to GitHub

In the repository on GitHub, go to **Settings › Secrets and variables › Actions**.

| Kind | Name | Value |
|---|---|---|
| Secret | `SIGNPATH_API_TOKEN` | The CI user's API token |
| Variable | `SIGNPATH_ORGANIZATION_ID` | Your SignPath organization ID |
| Variable (optional) | `SIGNPATH_PROJECT_SLUG` | Only if your project slug isn't `ActiveDisplaySwitcher` |
| Variable (optional) | `SIGNPATH_SIGNING_POLICY_SLUG` | Only if your policy slug isn't `release-signing` |

Never paste the API token anywhere else (chat, issues, commits). Only in the GitHub secret.

## 4. Release

Create a release the usual way (*Releases › Draft a new release*, new tag such as `v1.0.1` on `main`, then *Publish*).
The workflow then:

1. builds both versions;
2. sends them to SignPath and waits for the signed files (if your policy requires manual approval, approve the request
   in SignPath; the build waits for it);
3. checks that both `.exe` files have a valid signature, and fails the build if not;
4. attaches the signed zips to the release.

To check a downloaded file yourself: right-click `ActiveDisplaySwitcher.exe` › **Properties › Digital Signatures**.

## Notes

- **SmartScreen:** a signed app can still show the *"Windows protected your PC"* warning at first. Microsoft builds up
  reputation for a certificate as more people download and run it, and the warning goes away over time. The publisher
  name is shown instead of *Unknown publisher* straight away.
- **Releases made before signing was set up** (such as `v1.0.0`) stay unsigned. Publish a new version to get a signed one.
- If the signing step fails, the release isn't created with unsigned files. The build fails instead, and you can re-run
  it from the Actions tab once the problem is fixed.

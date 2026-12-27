# Build the unsigned iOS IPA with GitHub Actions

The `ios-ipa.yml` workflow runs on a hosted Intel macOS runner. It installs Unity 2023.2.22f1 with iOS Build Support, exports a Unity project with AssetRipper, runs the repository's iOS preparation/build scripts, and uploads an unsigned arm64 IPA as a workflow artifact.

## One-time setup

In the repository, open **Settings → Secrets and variables → Actions → New repository secret** and add:

| Secret | Value |
|---|---|
| `MEGABONK_ARCHIVE_URL` | A private, direct HTTPS download URL for a ZIP of your legally obtained Megabonk installation. Keep the URL private. |
| `MEGABONK_ARCHIVE_SHA256` | SHA-256 checksum of that exact ZIP (64 hexadecimal characters). |
| `UNITY_USERNAME` | Email address for the Unity account used for the Personal license. |
| `UNITY_PASSWORD` | Password for that Unity account. |

Do not put game files, download URLs, Unity credentials, or license data in the repository, workflow inputs, issues, or logs. Use a private file host that provides a direct download URL; a normal HTML sharing page is not sufficient.

The workflow calculates and prints the archive's SHA-256 after downloading it. The archive must contain the game's `Megabonk_Data` folder and executable from a legitimate installation. The workflow does not bypass Steam DRM, generate Steam credentials, or package redistributed game files.

## Run

1. Open the repository's **Actions** tab.
2. Select **Build native iOS IPA**.
3. Press **Run workflow** on branch `ios-port`.
4. Keep the default bundle identifier unless you have a reason to change it.
5. When the run succeeds, open the run summary and download **OpenBonk-iOS-unsigned-IPA**.

The IPA is unsigned. Import it into SideStore and sign it with your own Apple ID. The build artifact is retained for 7 days.

## Troubleshooting

- A missing-secret error means one of the three secrets above is not configured.
- A checksum error means the URL is not serving the exact ZIP whose SHA-256 was entered.
- Unity activation errors must be resolved in the Unity account/license setup; never paste account credentials into a chat or commit.
- AssetRipper or Unity import errors appear in the **OpenBonk-iOS-build-logs** artifact when that step has produced logs.
- A successful workflow build does not by itself prove the game runs correctly on a physical iPhone; device installation and runtime testing are still required.

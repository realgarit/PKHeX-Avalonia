# Packaging & distribution

**Installing the app?** Start with the [platform setup instructions](../README.md#download).
For sandbox access and bundle updates, go directly to [Linux Flatpak](#linux-flatpak).
The sections below are primarily for release maintainers.

Quick links: [Artifact matrix](#artifact-matrix) · [macOS signing](#macos-signing--notarization) · [Windows installer](#windows-installer--code-signing) · [Linux AppImage](#appimage-catalog-metadata-and-updates) · [Linux Flatpak](#linux-flatpak) · [Flathub](#flathub) · [Homebrew & winget](#package-managers-homebrew-cask-winget).

This document covers how `release.yml` builds installers for each platform,
which secrets unlock real code signing / notarization, and how to submit the
package-manager templates under `packaging/` once signed builds exist.

Everything described here runs automatically on each release. `release.yml` runs on the
19:00 UTC daily schedule (when releasable changes exist) or via a manual
`workflow_dispatch` with `dry_run=false` at the end of a work round — merging to `main`
does not release immediately. CI resolves the next version from the highest existing `v*`
git tag, passes it to every build, then tags the released `main` commit and publishes in a
single run. It does not commit a version change to `main` (see
[`development.md`](development.md#release-cadence-one-release-per-round)). The default
`workflow_dispatch` (`dry_run=true`) only prints what *would* be released. There are no manual
signing steps — the workflow signs when it can and clearly labels artifacts as unsigned when
it can't.

## Artifact matrix

| Platform | Artifact(s) | Notes |
|---|---|---|
| Windows x64 | `PKHeX-Avalonia-win-x64.zip` (unchanged) + `PKHeX-Avalonia-Setup.exe` (or `PKHeX-Avalonia-Setup-unsigned.exe`) | Installer built with Inno Setup via chocolatey |
| Linux x64 | `PKHeX-Avalonia-linux-x64.zip` + `PKHeX-Avalonia-<version>-x86_64.AppImage` + `.AppImage.zsync` + `PKHeX-Avalonia-linux-x86_64.flatpak` | Flatpak uses the Freedesktop 25.08 runtime; AppImageUpdate and AppStream metadata are included |
| macOS arm64 / x64 | `PKHeX-Avalonia-osx-{arm64,x64}.zip` (unchanged, ad-hoc signed as before) + `PKHeX-Avalonia-osx-{arm64,x64}.dmg` or `-unsigned.dmg` | `.dmg` contains the `.app` bundle plus an `Applications` symlink |

The ZIP naming stays stable. AppImages use the catalog's application/version/architecture
convention; older releases retain their original `PKHeX-Avalonia-linux-x64.AppImage` name.

## macOS: signing & notarization

`release.yml`'s `build` job (macOS legs of the matrix) gates real Developer
ID signing on three secrets:

| Secret | Contents |
|---|---|
| `MACOS_CERT_P12` | Base64-encoded `.p12` export of a **Developer ID Application** certificate (`base64 -i cert.p12 \| pbcopy`) |
| `MACOS_CERT_PASSWORD` | Password used when exporting the `.p12` |
| `MACOS_SIGN_IDENTITY` | The identity string codesign should use, e.g. `Developer ID Application: Your Name (TEAMID)` |
| `APPLE_NOTARY_KEY_ID` | Key ID of an App Store Connect API key with the Developer role |
| `APPLE_NOTARY_KEY` | Base64-encoded `.p8` private key for that API key |
| `APPLE_NOTARY_ISSUER_ID` | Issuer ID (UUID) for the API key, from App Store Connect > Users and Access > Keys |

If `MACOS_CERT_P12`, `MACOS_SIGN_IDENTITY`, and `APPLE_NOTARY_KEY` are all
present, the workflow:

1. Imports the certificate into a temporary keychain.
2. Re-signs the `.app` with `codesign --options runtime` (hardened runtime,
   required for notarization) using the Developer ID identity.
3. Submits it to `notarytool`, waits for the result, and staples the ticket
   with `stapler staple`.
4. Packs the notarized `.app` into `PKHeX-Avalonia-osx-<arch>.dmg`.

If any of those secrets are absent, the workflow skips straight to step 4
and names the output `PKHeX-Avalonia-osx-<arch>-unsigned.dmg` so it's obvious
from the filename (and should be called out in release notes) that
Gatekeeper will still complain.

The existing ad-hoc-signed `.zip` artifacts are untouched by this change.

## macOS: stable self-signed identity (the "tertius" pattern)

Real Developer ID signing needs a paid Apple Developer account. Without one,
`release.yml` falls back to a second tier before giving up and shipping
unsigned: a **stable self-signed identity**.

**Why a stable identity matters.** Gatekeeper's "this app is from an
unidentified developer" prompt, and macOS's re-prompting for TCC permissions
(Accessibility, Full Disk Access, etc.) and keychain access, are keyed off
the app's *codesign designated requirement* — effectively a hash derived
from the signing certificate. An ad-hoc signature (`codesign --sign -`) has
no stable identity: every build gets a new one, so macOS treats every
update as a brand-new, never-before-seen app. That means every single
release re-triggers Gatekeeper's "are you sure?" dialog and drops any TCC
grants the user already approved.

If instead every release is signed with the **same** self-signed
certificate, the designated requirement stays identical release over
release. macOS then recognizes an update as *the same app* upgrading in
place — TCC grants and keychain items persist across `brew upgrade` or a
manual re-download and reinstall, and Gatekeeper only has an opinion about
the app once, not on every update.

This does **not** replace notarization — a self-signed cert isn't trusted by
Apple, so first launch of a freshly downloaded artifact still shows the
Gatekeeper "unidentified developer" prompt once. What it fixes is the
*repeat* prompting on every subsequent update, and it works entirely without
an Apple Developer Program membership.

**Generating the certificate (one-time, by the repo owner):**

```bash
P12_PASSWORD='choose-a-password' Scripts/make-signing-cert.sh ./secrets
base64 -i ./secrets/signing.p12 | pbcopy   # paste into SELFSIGN_CERT_P12_BASE64
```

This produces a 10-year self-signed EC certificate with the `codeSigning`
extended key usage, packaged as `signing.p12`. Keep this file (and the
password) somewhere durable outside the repo — regenerating it produces a
*different* identity, which resets the stability this whole pattern exists
for.

**The three secrets to add** (repo Settings → Secrets and variables →
Actions), used only when the Developer ID secrets above are absent:

| Secret | Contents |
|---|---|
| `SELFSIGN_CERT_P12_BASE64` | Base64 of the `.p12` produced above |
| `SELFSIGN_CERT_PASSWORD` | The `P12_PASSWORD` used to generate it |
| `SELFSIGN_IDENTITY` | The certificate's CN, default `Patrik Lleshaj` (override via `CERT_CN` when running the script) |

When present, `release.yml` imports the cert into a dedicated CI keychain
(`Scripts/import-cert.sh`, same idempotent import-and-unlock-partition-list
flow used for local testing) and re-signs every Mach-O in
`PKHeX.Avalonia.app` with that identity before building the `.dmg`. The
artifact is named `PKHeX-Avalonia-osx-<arch>-selfsigned.dmg` so it's
distinguishable from a Developer ID build and from a fully unsigned one.

**Homebrew users get the whole problem solved for them.** The cask template
(`packaging/homebrew/pkhex-avalonia.rb`) runs a `postflight` block that
strips the quarantine extended attribute Homebrew's downloader adds
(`xattr -dr com.apple.quarantine`), so `brew install --cask pkhex-avalonia`
never shows a Gatekeeper prompt at all, on first install or any later
upgrade.

**Manual `.dmg`/`.zip` downloads** still see the one-time "unidentified
developer" prompt on first launch (self-signed, not notarized). Either
right-click → **Open** once, or clear the quarantine bit yourself:

```bash
xattr -dr com.apple.quarantine /Applications/PKHeX-Avalonia.app
```

After that one time, updating in place (replacing the same `/Applications`
copy) keeps the same designated requirement release to release, so this
manual step should not be needed again as long as the self-signed cert
itself isn't regenerated.

## Windows: installer & code signing

`release.yml`'s Windows leg installs Inno Setup via `choco install
innosetup`, then builds `packaging/windows/installer.iss` into
`PKHeX-Avalonia-Setup.exe` (registers Start Menu / desktop shortcuts and an
Add/Remove Programs entry that uninstalls cleanly).

Code signing (via `signtool.exe`, part of the Windows SDK already present on
`windows-latest`) is gated on:

| Secret | Contents |
|---|---|
| `WINDOWS_CERT_P12` | Base64-encoded `.pfx`/`.p12` of an OV (or EV) code-signing certificate |
| `WINDOWS_CERT_PASSWORD` | Password for that `.pfx` |

If both secrets are present, the workflow signs both the published
`PKHeX.Avalonia.exe` (before packaging) and the final
`PKHeX-Avalonia-Setup.exe` with a SHA-256 signature and a DigiCert RFC 3161
timestamp. If they're absent, the installer is renamed to
`PKHeX-Avalonia-Setup-unsigned.exe` so SmartScreen's "unknown publisher"
warning is expected and self-explanatory from the filename.

**Note:** an OV certificate alone does not eliminate SmartScreen warnings
immediately — Microsoft's reputation system needs download volume to build
trust for a given cert. An EV certificate (or Azure Trusted Signing) avoids
the warning from day one. Either kind of certificate works with the signing
steps above; only the secret contents change.

## Linux distribution

GitHub releases provide portable ZIPs, AppImages built with `appimagetool`, and
Flatpak bundles built from source inside the SDK sandbox. Choose the package
that fits your desktop; [Flatpak installation and maintenance](#linux-flatpak)
are documented below. The app is also
[listed on Flathub](https://flathub.org/apps/io.github.realgarit.PKHeX-Avalonia)
for x86_64 and aarch64; see [Flathub](#flathub).

### AppImage catalog metadata and updates

`.github/scripts/prepare-appdir.sh` stages the published application, desktop entry,
icon and AppStream metadata from `packaging/linux/`. Both metadata formats are
validated before packaging. The desktop and AppStream display name is **PKHeX-Avalonia**.

The embedded update string is
`gh-releases-zsync|realgarit|PKHeX-Avalonia|latest|PKHeX-Avalonia-*x86_64.AppImage.zsync`.
`appimagetool` creates the delta-update file, and CI publishes it beside the AppImage.
The release fails if that file or the embedded update information is missing.
This enables external AppImageUpdate tools; the application does not automatically
download updates because this metadata exists.

The AppStream default screenshot uses the README dark-theme capture with the
checked-in legal Pokémon Legends: Z-A save; the light capture is also supplied.
See [screenshot provenance](screenshots/README.md). Image URLs are pinned to the
release's source commit, so future README changes cannot alter an older package's
screenshots. No save file is added to the distributed application.
The catalog [supports supplied AppStream screenshots](https://github.com/AppImage/appimage.github.io#checklist-for-submitting-your-own-appimage);
its entry needs to be re-tested against the new release to refresh cached metadata.

To refresh an existing listing, comment `/retest` on its catalog PR. If the PR
is already merged, the catalog bot opens a new refresh PR. After it passes and
merges, a second test run writes the generated entry in `apps/` and metadata in
`database/`. The PR report still includes a screenshot captured at application
startup; the catalog page instead uses the supplied AppStream default image.

Updating the generated entry does **not** publish the website. As verified on
2026-09-30, the catalog uses GitHub Actions for Pages, and its
[`Build website` workflow](https://github.com/AppImage/appimage.github.io/blob/master/.github/workflows/build-website.yml)
is manual-only. A catalog maintainer must run it before the public page changes.
Check the generated entry's `screenshots` URL and then the live page's image;
a passed re-test or merged refresh PR alone does not prove the screenshot is live.

The .NET runtime is bundled, but Linux system libraries are still required. The
catalog's initial report identified a glibc 2.27 reference; this is not a guarantee
that every distribution with that glibc version supports the bundled .NET runtime.
Use a [supported .NET 10 Linux distribution](https://learn.microsoft.com/dotnet/core/install/linux)
with the runtime's native dependencies. On systems without FUSE, launch with
`--appimage-extract-and-run`.

## Package managers (Homebrew cask, winget)

Publishing to Homebrew/winget means opening a PR against **their**
repositories (`homebrew/homebrew-cask`, `microsoft/winget-pkgs`) — this repo
cannot and does not auto-publish there. `packaging/` contains ready-to-fill
templates plus the exact submission steps:

### Homebrew cask — `packaging/homebrew/pkhex-avalonia.rb`

Prerequisite: a release with signed & notarized `.dmg` files (see above) —
Homebrew cask maintainers reject casks whose binaries fail Gatekeeper.

1. `shasum -a 256 PKHeX-Avalonia-osx-arm64.dmg PKHeX-Avalonia-osx-x64.dmg`
   and fill in `version` + both `sha256` values in the template.
2. `brew bump-cask-pr --cask pkhex-avalonia --version <version>` (once the
   cask already exists upstream), or for the first submission, fork
   `homebrew/homebrew-cask`, copy the file to
   `Casks/p/pkhex-avalonia.rb`, and open a PR.
3. `brew audit --cask --online pkhex-avalonia` locally before submitting.

### winget — `packaging/winget/realgarit.PKHeXAvalonia.*.yaml`

Prerequisite: a release with a signed `PKHeX-Avalonia-Setup.exe` — winget
also flags unsigned installers during validation and Microsoft's manual
review is far more likely to reject them.

1. Replace `{{VERSION}}` in all three files and `{{INSTALLER_SHA256}}` in
   the installer manifest (`Get-FileHash PKHeX-Avalonia-Setup.exe -Algorithm
   SHA256` on Windows, or `sha256sum` elsewhere).
2. Easiest path: `wingetcreate update realgarit.PKHeXAvalonia -u
   https://github.com/realgarit/PKHeX-Avalonia/releases/download/v<version>/PKHeX-Avalonia-Setup.exe
   -v <version> -s` (the `-s` submits a PR directly if you're
   authenticated with `gh`).
3. Manual path: `winget validate --manifest packaging/winget/` then copy the
   three files into a fork of `microsoft/winget-pkgs` under
   `manifests/r/realgarit/PKHeXAvalonia/<version>/` and open a PR.

## Summary: what's automatic vs. gated vs. manual

- **Fully automatic, every release:** zip artifacts (all platforms),
  AppImage, Flatpak bundle, `.dmg` (signed, self-signed, or unsigned), Windows installer
  (signed or unsigned), GitHub Release creation and asset upload.
- **Gated on secrets (automatic once configured):** Developer ID codesigning
  + notarization/stapling for macOS (tier 1), stable self-signed identity
  for macOS (tier 2, the "tertius" pattern — no Apple Developer account
  needed), code signing for the Windows installer and exe, and the Flathub
  update (`FLATHUB_TOKEN`; version bumps only, see [Flathub](#flathub)).
- **Manual, one-time-per-version, by design (cannot be automated without
  publishing into third-party repos on the maintainer's behalf):**
  submitting the Homebrew cask and winget manifest PRs, and any Flathub change
  beyond a version bump (permissions, runtime).

## Linux Flatpak

PKHeX-Avalonia is on [Flathub](https://flathub.org/apps/io.github.realgarit.PKHeX-Avalonia),
which is the recommended Flatpak install because it delivers updates:

```bash
flatpak install flathub io.github.realgarit.PKHeX-Avalonia
```

GitHub releases also include an x86_64 Flatpak bundle built from the exact tagged
source, using the Freedesktop 25.08 runtime and .NET 10 SDK extension. The bundle does
not require a system-wide .NET installation. Install it on a Linux desktop with Flatpak
and an XDG desktop portal backend:

```bash
flatpak remote-add --user --if-not-exists flathub https://dl.flathub.org/repo/flathub.flatpakrepo
flatpak install --user ./PKHeX-Avalonia-linux-x86_64.flatpak
flatpak run io.github.realgarit.PKHeX-Avalonia
```

For the bundle, the Flathub remote supplies only the runtime dependencies. A standalone
GitHub bundle has no application update remote: install the newer release bundle with
the same `flatpak install --user` command to update it, or move to Flathub. Flathub,
FlatPark and the bundle share one app ID, so uninstall the bundle before installing
from Flathub; `flatpak uninstall` keeps `~/.var/app/io.github.realgarit.PKHeX-Avalonia/`
unless `--delete-data` is given. In every Flatpak package the app keeps release notes
available, explains that Flatpak owns updates, and hides the portable download/install actions. It never replaces `/app`
or starts an update helper inside the sandbox.

File and folder pickers use Avalonia's XDG portal backend. With native Wayland turned on,
Avalonia uses the portal only when the compositor supports the xdg-foreign protocol and
otherwise shows its built-in picker, which inside the sandbox sees only the app's own data.
No home, host, or
removable-drive filesystem permission is granted: select individual saves or a
folder through the picker. Persistent portal grants allow reopening selected files;
dragging a host file into the app may require opening it through the picker first.
Use File > Save As to choose a new destination. Settings, backups and other private
data live under `~/.var/app/io.github.realgarit.PKHeX-Avalonia/`. Network access supports
legality resources, mystery gifts, and release notes; DRI access supports rendering.

### X11 and native Wayland

On Linux the app uses X11 by default (XWayland on Wayland desktops). **Settings → Linux
display → Use native Wayland (experimental)** switches to Avalonia's native Wayland backend
on the next start; it applies to the AppImage, the ZIP and the Flatpak alike. Native Wayland
needs a compositor with xdg-shell version 3 or newer and otherwise falls back to X11. It is
opt-in because Avalonia's Wayland backend has no screen-reader (AT-SPI) support yet, and on
compositors without server-side decorations (GNOME) Avalonia draws its own title bar.

The environment variable `PKHEX_AVALONIA_WAYLAND` overrides the setting: `1` forces native
Wayland and `0` forces X11, so a misbehaving backend can be undone without opening the app.
For the Flatpak, use for example
`flatpak override --user --env=PKHEX_AVALONIA_WAYLAND=0 io.github.realgarit.PKHeX-Avalonia`.

This repository's manifest (the release bundle) grants both the X11 and the Wayland socket;
the Flathub manifest keeps its own permission list. flatpak-builder-lint reports this pair as
the warning `finish-args-contains-both-x11-and-wayland`. That is expected: X11 is the default
and Wayland is opt-in, and `fallback-x11` cannot replace the X11 socket because it grants no X11
socket on Wayland desktops (lint also rejects `x11` together with `fallback-x11` as an error).

### Community FlatPark repository

[FlatPark](https://flatpark.org/apps/io.github.realgarit.PKHeX-Avalonia) is a
community Flatpak repository that also packages GitHub releases. Its PKHeX-Avalonia
package downloads the unchanged `PKHeX-Avalonia-linux-x64.zip` from each GitHub
release and grants X11, network, IPC and DRI but no Wayland socket, so the native Wayland
setting falls back to X11 there. Because `FLATPAK_ID` is set, the
app hands updates to `flatpak update` exactly as it does for the release bundle.

FlatPark is maintained independently. It signs with its own key, builds on the
Freedesktop 26.08 runtime, and picks up new releases by its own schedule. It uses the
same app ID as Flathub and the release bundle, so a system should have only one of
them installed. This project accepts the listing as a community install option; it
is not part of the release pipeline. Flathub replaced the earlier plan for a
self-hosted repository signed by this project.

### Rebuild and maintain

The [Flatpak workflow](../.github/workflows/flatpak.yml) compiles the committed
source inside the SDK sandbox without build-time network access, exports a bundle,
installs that bundle and launches the native application under Xvfb. It records
the sandbox permissions, runtime log and screenshot as CI artifacts.

On Linux, install `flatpak-builder`, `appstream`, `desktop-file-utils`, Python 3,
and the three runtimes, then build a committed revision:

```bash
flatpak install --user flathub org.freedesktop.Platform//25.08 org.freedesktop.Sdk//25.08 org.freedesktop.Sdk.Extension.dotnet10//25.08
python3 .github/scripts/prepare-flatpak.py tmp/flatpak
flatpak-builder --user --force-clean --repo=tmp/flatpak/repo tmp/flatpak/build tmp/flatpak/io.github.realgarit.PKHeX-Avalonia.json
flatpak build-bundle --runtime-repo=https://dl.flathub.org/repo/flathub.flatpakrepo tmp/flatpak/repo tmp/flatpak/PKHeX-Avalonia-linux-x86_64.flatpak io.github.realgarit.PKHeX-Avalonia
```

The preparation script reads version, date, packaging and source files from the
same Git commit and pins the local source archive by SHA-256. It refuses to overlay
an existing destination. Uncommitted edits do not enter the build. Dependencies
come from the checked-in `packaging/flatpak/nuget-sources.json`; each package has a
public NuGet URL and a SHA-512 digest. After changing package versions, run
`python3 .github/scripts/update-flatpak-nuget.py` with the .NET 10 SDK installed,
review the package changes, and commit the refreshed list. The script restores for
both `linux-x64` and `linux-arm64`, because Flathub also builds aarch64; runtime and
apphost packs carry `only-arches`, so each architecture downloads only its own.
Dependency generation uses the network; the actual Flatpak build does not. NuGet vulnerability auditing
is disabled only for the offline publish; normal application CI retains it.

### Flathub

Flathub accepted the app in
[flathub/flathub#10519](https://github.com/flathub/flathub/pull/10519). The packaging
lives in [flathub/io.github.realgarit.PKHeX-Avalonia](https://github.com/flathub/io.github.realgarit.PKHeX-Avalonia):
a YAML manifest that builds a tagged source archive from this repository offline for
x86_64 and aarch64, plus a copy of `nuget-sources.json` from the same tag. The
manifest runs `packaging/flatpak/install-assets.sh` from that source, so the desktop
file, MetaInfo, icons and licenses that Flathub shows come from this repository.

The Flatpak installs `packaging/linux/io.pkhex.avalonia.svg` as its only icon. It is a
vector redraw of the original app icon without the baked-in shadow, sized to Flathub's
icon grid, so Flathub can generate sharp 1x and 2x icons. Windows, macOS, the AppImage
and the app window keep the original raster icon. The MetaInfo template also sets the
Flathub brand colors (light `#f6a3a3`, dark `#7d1717`) and the input and screen-size
hints that Flathub shows as hardware support.

Release builds use the same tag-derived `UIVersion` for the downloadable Flatpak
and the macOS artifacts that Homebrew installs. A local Flatpak build uses the
developer version unless `prepare-flatpak.py` receives `--version X.Y.Z`.

Flathub follows every GitHub release. After `release.yml` publishes a release, its
`flathub-publish` job (`.github/workflows/flathub-publish.yml`) renders
`packaging/flatpak/flathub/io.github.realgarit.PKHeX-Avalonia.yaml.in` for the new
tag (archive URL and SHA-256, source commit, version, date), copies
`nuget-sources.json` from the same tag, commits them to an `update-X.Y.Z` branch of
the Flathub repository, opens a pull request, waits for flathubbot's test build
(the required `flathub/build` and `flathub/permissions` checks; `master` is
protected and accepts no direct push), and merges it. The merge starts Flathub's
build and publishing flow, so that merge is the whole Flathub release; there is no
`x-checker-data`. The job needs the `FLATHUB_TOKEN` repository secret (a GitHub
token with push access to the Flathub repository) and is skipped with a warning
without it. A run that starts before the secret exists does not see it. Run the
job by hand with `gh workflow run flathub-publish.yml -f tag=vX.Y.Z -f dry_run=true`
to see the staged diff without opening a pull request, or with `-f dry_run=false`
to publish a release the automatic run skipped.

The automation only ever changes those release values. Before writing anything,
`.github/scripts/publish-flathub.py` renders the template with the values of the
manifest Flathub currently builds and requires a byte-identical result; if the
published manifest differs in any other way (permissions, runtime, build commands,
or a changed template), the job fails without pushing and the update stays manual.
Flathub moderators review permission changes, so such a change goes through a
pull request in the Flathub repository with the reason explained, and the template
here is updated in the same release so the automation matches again afterwards.
Do not push partial or follow-up fixes to Flathub; collect them into the next release.
The switch to tag-derived versions requires a one-time reviewed Flathub manifest
update to pass `-p:UIVersion` to `dotnet publish`.

Flathub reviews listings against its
[quality guidelines](https://docs.flathub.org/docs/for-app-authors/metainfo-guidelines/quality-guidelines).
Owner [verification](https://docs.flathub.org/docs/for-app-authors/verification)
for the `io.github.realgarit` ID uses a Flathub login with the GitHub account that
owns this repository. Until it is verified, Flathub marks the listing as unverified
and says the package is community-provided.

The application is GPL-3.0-only with GPL-compatible vendored AutoMod code and
separately attributed assets. Third-party sprite and artwork provenance is retained
in the package; this documentation does not certify third-party artwork
redistribution or trademark approval.

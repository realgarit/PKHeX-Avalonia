<h1 align="center">PKHeX-Avalonia</h1>

<p align="center">
  <a href="https://github.com/realgarit/PKHeX-Avalonia/releases/latest"><img src="https://img.shields.io/github/v/release/realgarit/PKHeX-Avalonia" alt="Release"></a>
  <a href="https://github.com/realgarit/PKHeX-Avalonia/actions/workflows/ci.yml"><img src="https://github.com/realgarit/PKHeX-Avalonia/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPLv3-blue.svg" alt="License: GPLv3"></a>
  <a href="https://github.com/realgarit/PKHeX-Avalonia/releases"><img src="https://img.shields.io/github/downloads/realgarit/PKHeX-Avalonia/total" alt="Downloads"></a>
  <a href="https://flathub.org/apps/io.github.realgarit.PKHeX-Avalonia"><img src="https://img.shields.io/flathub/v/io.github.realgarit.PKHeX-Avalonia?logo=flathub&amp;logoColor=white&amp;label=Flathub" alt="Flathub version"></a>
  <a href="https://discord.gg/DY2SWKsV75"><img src="https://img.shields.io/badge/Discord-Join%20the%20community-5865F2?logo=discord&amp;logoColor=white" alt="Join the Discord community"></a>
</p>

<p align="center">
  A native Pokémon save editor for <strong>Windows, macOS, and Linux</strong>, built with .NET 10 and Avalonia 12 on the upstream <a href="https://github.com/kwsch/PKHeX">PKHeX</a> engine.
</p>

<p align="center">
  <a href="#download">Download</a> · <a href="#getting-started">Getting started</a> · <a href="#features">Features</a> · <a href="#screenshots">Screenshots</a> · <a href="#building-from-source">Build</a> · <a href="#community">Community</a>
</p>

<p align="center">
  <a href="docs/screenshots/pokemon-editor-dark.png"><img src="docs/screenshots/pokemon-editor-dark.png" alt="Compact Pokémon editor in dark theme with Shiny Alpha Machamp, combined state markers, a populated box and party strip" width="600"></a>
</p>

<p align="center">
  The default 900×600 workspace keeps Pokémon editing, box navigation, and the party together. Advanced fields and game-specific tools are available through <strong>More</strong>, <strong>Tools</strong>, and the searchable tool launcher.
</p>

## Download

Get a self-contained package from the [official latest release](https://github.com/realgarit/PKHeX-Avalonia/releases/latest). **No .NET installation is required to run it.** On Linux, you can also install from Flathub and get updates through your software center.

<p align="center">
  <a href='https://flathub.org/apps/io.github.realgarit.PKHeX-Avalonia'><img height='56' alt='Get it on Flathub' src='https://flathub.org/api/badge?locale=en'/></a>
  <a href="https://flatpark.org/apps/io.github.realgarit.PKHeX-Avalonia/"><img height="56" src="https://flatpark.org/badges/get-it-on-flatpark.svg" alt="Get it on FlatPark"></a>
</p>

| Platform | Portable package | Installer or app image |
|---|---|---|
| Windows x64 | `PKHeX-Avalonia-win-x64.zip` | `PKHeX-Avalonia-Setup-unsigned.exe` |
| Linux x64 and ARM64 | — | [Flathub](https://flathub.org/apps/io.github.realgarit.PKHeX-Avalonia) |
| Linux x64 | `PKHeX-Avalonia-linux-x64.zip` | `PKHeX-Avalonia-<version>-x86_64.AppImage` or `PKHeX-Avalonia-linux-x86_64.flatpak` |
| macOS Apple Silicon | `PKHeX-Avalonia-osx-arm64.zip` | `PKHeX-Avalonia-osx-arm64-selfsigned.dmg` |
| macOS Intel | `PKHeX-Avalonia-osx-x64.zip` | `PKHeX-Avalonia-osx-x64-selfsigned.dmg` |

Signing suffixes may change; always check the release's asset list. Expand your platform for setup instructions.

<details>
<summary><strong>Windows — installer or portable ZIP</strong></summary>

Run the installer, or extract the **complete** Windows ZIP before launching `PKHeX.Avalonia.exe`. Keep the extracted files together. The `unsigned` installer is not code-signed; only download it from the official release page.

See the [packaging guide](docs/packaging.md#windows-installer--code-signing) for installer and signing details.

</details>

<details>
<summary><strong>macOS — Apple Silicon or Intel</strong></summary>

Choose `osx-arm64` for Apple Silicon or `osx-x64` for Intel. Open the DMG and copy the app to Applications, or extract the ZIP. A self-signed build is not Apple-notarized and may require first-launch approval.

See [macOS signing and first launch](docs/packaging.md#macos-stable-self-signed-identity-the-tertius-pattern) for details.

</details>

<details>
<summary><strong>Linux — Flathub (recommended)</strong></summary>

Available on [Flathub](https://flathub.org/apps/io.github.realgarit.PKHeX-Avalonia) for x86_64 and ARM64. Install from your software center, or run:

```bash
flatpak install flathub io.github.realgarit.PKHeX-Avalonia
flatpak run io.github.realgarit.PKHeX-Avalonia
```

Updates arrive through `flatpak update` (Flathub builds can trail a GitHub release by a few hours). Use **File → Open** and **Save As** to grant portal file access. See the [Flatpak guide](docs/packaging.md#linux-flatpak) for permissions, data paths, and migrating from the standalone bundle.

</details>

<details>
<summary><strong>Linux — portable AppImage or ZIP</strong></summary>

Both portable packages are for **x86_64** (not ARM). Download and run the AppImage:

```bash
chmod +x "PKHeX-Avalonia-<version>-x86_64.AppImage"
./"PKHeX-Avalonia-<version>-x86_64.AppImage"
```

Or install into `~/.local/opt/PKHeX-Avalonia` with a menu entry (no root required):

```bash
curl -fsSL https://raw.githubusercontent.com/realgarit/PKHeX-Avalonia/main/Scripts/install.sh | bash
```

Pass `bash -s -- --version <x.y.z>` for a specific release, or `bash -s -- --uninstall` to remove the AppImage and menu entry while keeping saves, settings, and backups. Alternatively, extract the Linux ZIP and run its executable.

See [AppImage requirements and updates](docs/packaging.md#appimage-catalog-metadata-and-updates) for FUSE fallback (`--appimage-extract-and-run`), `.zsync` delta updates, and in-app desktop integration.

</details>

<details>
<summary><strong>Linux — FlatPark or the standalone Flatpak bundle</strong></summary>

**FlatPark** (independently maintained community repo; see [details](docs/packaging.md#community-flatpark-repository)):

```bash
flatpak remote-add --if-not-exists --user flatpark https://dl.flatpark.org/flatpark.flatpakrepo
flatpak install --user flatpark io.github.realgarit.PKHeX-Avalonia
```

**Standalone `.flatpak` bundle** (x86_64 release asset; no update remote — reinstall newer bundles to update):

```bash
flatpak remote-add --user --if-not-exists flathub https://dl.flathub.org/repo/flathub.flatpakrepo
flatpak install --user ./PKHeX-Avalonia-linux-x86_64.flatpak
flatpak run io.github.realgarit.PKHeX-Avalonia
```

Flathub, FlatPark, and the bundle share the same app ID, so install only one.

</details>

<details>
<summary><strong>Updates, signing, and package-manager availability</strong></summary>

The app checks GitHub Releases for updates and can display release notes. Use **Help → About → Check for Updates** for a manual check. Available installation actions depend on the package; Flatpak updates are managed outside the app.

The Homebrew and winget files under `packaging/` are distribution templates. They do not establish that a public package-manager listing is available. See the [packaging guide](docs/packaging.md) for signing and distribution details.

</details>

## Getting started

1. Keep an untouched backup of your exported game save.
2. Use **File → Open**, or drop the save onto the window where your desktop supports it. If a drop is ignored, use **File → Open**; Flatpak may need a portal file-access grant.
3. Select a box slot and double-click it to load its Pokémon into the editor.
4. Edit Main, Stats, Met, Moves, or OT/Misc fields. Use **More** for additional sections, then the slot's **Set** action to place the edited Pokémon back into a slot.
5. Use **File → Save As** for a separate copy, or **Save** to update the loaded file.

You can also edit standalone Pokémon files without a save via **File → Open Pokémon File…** or **File → New Pokémon Workspace…**. Available fields and tools depend on the save and Pokémon format. Legality results describe the checks supported by the current engine; they do not guarantee acceptance by online services.

## Features

<a id="pokémon-and-save-editing"></a>
<details>
<summary><strong>Pokémon and save editing</strong></summary>

- Save support across Generations 1–9, including Let's Go, Legends: Arceus, BDSP, and Legends: Z-A, as supported by the bundled Core engine.
- Edit species, forms, abilities, held items, stats, IVs/EVs, moves, met data, trainer identities, ribbons, and memories where the format supports them.
- Live legality reports, derived characteristics alongside stats, numeric Met Location tooltips, and generation-aware trainer IDs.
- Box and party navigation, slot moves/copies, file drag-and-drop, and detached Box, Party, and Pokémon Editor windows. Undo/redo covers supported slot operations.
- Alpha, Shiny, Gigantamax, held-item, egg, legality, and storage markers where supported. Multiple states can appear together; the separate Box Viewer keeps its own box and selection.
- Pokémon-file and Showdown import/export, with format conversion where Core supports it.
- Trainer, inventory, Pokédex, batch, Hall of Fame, Secret Base, and other game-specific editors.
- Received Switch Mystery Gift records for Sword/Shield, BDSP, Legends: Arceus, and Scarlet/Violet. This edits save-side gift history; it does not deliver or redeem BCAT gifts.
- Optional **PKHaX** mode for editing beyond normal constraints. Enable it in **Settings → Editor Behavior**, then restart.

</details>

<a id="tools-for-larger-workflows"></a>
<details>
<summary><strong>Advanced workflows — databases, batch editing, Auto-Legality and LiveHeX</strong></summary>

- **PKM, Mystery Gift, and Encounter databases:** search and inspect Pokémon and encounter data.
- **Legality Audit and Box Report:** review occupied slots across a save.
- **Batch Editor:** apply instructions to multiple Pokémon.
- **Auto-Legality Mod:** generate Pokémon from Showdown sets using the bundled legalization engine. Results depend on supported encounters and constraints; generation can fail.
- **Living Dex generator:** generate entries into available box space, with progress and cancellation.
- **Backup Manager and save diff:** manage automatic backups, restore saves, and compare slot contents.
- **LiveHeX:** read and write supported running Switch games over the local network using [sys-botbase](https://github.com/olliz0r/sys-botbase). Requires a compatible console setup and game version; see the [support matrix](PKHeX.Infrastructure/LiveHex/NOTICE.LiveHeX.md).

Use **Tools**, or **Ctrl+K** to search the tool launcher. The tool catalog reflects the loaded save's capabilities. See the [feature guide](docs/features.md) for details.

</details>

<a id="desktop-experience"></a>
<details>
<summary><strong>Desktop features — themes, languages and accessibility</strong></summary>

- Light and Dark themes, switchable at runtime from the top bar or Settings.
- Ten interface languages: English, German, Spanish, French, Italian, Japanese, Korean, Simplified Chinese, Traditional Chinese, and Brazilian Portuguese (interface only; game data such as species and move names stays in English). Switch through **Help → Language**.
- Compact and comfortable density settings, a resizable shell, and Pokémon, Save, and Reports workspaces.
- Keyboard navigation, customizable shortcuts (**Help → Keyboard Shortcuts…**), contextual accessible control names, and visible focus. See [accessibility and shortcuts](docs/accessibility.md).
- Platform-specific settings/data directories, update notifications, and release notes.

</details>

## Screenshots

Expand any section to browse the app, then click its heading again to collapse it. Click an image for the full-size capture.

<details>
<summary><strong>Pokémon editor — dark and light themes</strong></summary>

The compact editor keeps Pokémon fields, box navigation, and the party together. The selected Machamp shows Alpha and Shiny markers together in the box and editor preview.

![Dark Pokémon editor with combined Alpha and Shiny markers](docs/screenshots/pokemon-editor-dark.png)
![Light Pokémon editor with combined Alpha and Shiny markers](docs/screenshots/pokemon-editor-light.png)

</details>

<details>
<summary><strong>Save editing — Trainer and Inventory</strong></summary>

Trainer identity and staged actions, followed by Z-A key items with their individual artwork.

![Trainer editor for Legends Z-A](docs/screenshots/gallery-trainer.png)
![Z-A key-item inventory with Shiny Charm, Elevator Key, Prison Bottle, Zygarde Cube and Rotom Catalog artwork](docs/screenshots/gallery-inventory.png)

</details>

<details>
<summary><strong>Search &amp; Reports and the tool launcher</strong></summary>

Access save reports and databases, or find an available tool with Ctrl+K.

![Search and Reports workspace](docs/screenshots/gallery-reports.png)
![Searchable tool launcher](docs/screenshots/gallery-launcher.png)

</details>

<details>
<summary><strong>BDSP editors — Pokédex and Seal Stickers</strong></summary>

Pokédex species, language, and form flags; sticker names, counts, totals, and obtained state.

![BDSP Pokedex editor with species list and entry flags](docs/screenshots/gallery-pokedex.png)
![BDSP Seal Stickers editor with Count Total and Obtained columns](docs/screenshots/gallery-stickers.png)

</details>

<details>
<summary><strong>Technical Records</strong></summary>

Inspect record flags, current moves, and permission indicators, with staged bulk actions and Save/Cancel.

![Technical Records editor with move list and permission columns](docs/screenshots/gallery-records.png)

</details>

Headless renders of the real Avalonia views using public/synthetic fixtures (no private save data). See the [screenshot guide](docs/screenshots/README.md) for provenance and how to regenerate them.

## Building from source

<details>
<summary><strong>Developers — build, run, and test</strong></summary>

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and Git:

```bash
git clone https://github.com/realgarit/PKHeX-Avalonia.git
cd PKHeX-Avalonia
dotnet build PKHeX.sln -c Release
dotnet run --project PKHeX.Avalonia/PKHeX.Avalonia.csproj -c Release --no-build
dotnet test PKHeX.sln -c Release --no-build
```

See the [development guide](docs/development.md) for architecture, test suites, and publishing, and the [packaging guide](docs/packaging.md) for installers, DMGs, AppImages, and Flatpaks.

</details>

## Contributing

The solution uses a six-project Clean Architecture split around the byte-for-byte `PKHeX.Core` mirror and vendored `PKHeX.AutoMod` engine. Contributions go through feature branches and pull requests (CI owns `<UIVersion>`; never edit it in a PR).

- [CONTRIBUTING.md](CONTRIBUTING.md) — UI translations across all ten language catalogs.
- [Development guide](docs/development.md#clean-architecture-layer-map) — project layering, tests, upstream sync, and release conventions.
- [AGENTS.md](AGENTS.md) — shared repository instructions and guardrails.

## Community

Join the [PKHeX-Avalonia Discord](https://discord.gg/DY2SWKsV75) for support, testing, and feedback, or [open a GitHub issue](https://github.com/realgarit/PKHeX-Avalonia/issues).

Include the app version, operating system, game/save format, reproduction steps, and expected versus actual behavior in bug reports. Screenshots help explain UI problems. Avoid posting private save files or trainer information publicly.

## Documentation

- [Feature guide](docs/features.md): editing workflows, Auto-Legality Mod, Living Dex, LiveHeX, backups, and updates.
- [Development guide](docs/development.md): architecture, builds, tests, upstream synchronization, and releases.
- [Accessibility](docs/accessibility.md): keyboard shortcuts and screen-reader notes.
- [Packaging](docs/packaging.md): platform artifacts, installers, and signing.
- [Screenshot generation](docs/screenshots/README.md): reproducible headless captures.
- [Documentation index](docs/README.md): all project guides.

## Credits and license

Built on the work of the [PKHeX team](https://github.com/kwsch/PKHeX) and its research contributors.

- **Save and legality engine:** [PKHeX](https://github.com/kwsch/PKHeX).
- **Auto-Legality Mod:** [PKHeX-Plugins](https://github.com/santacrab2/PKHeX-Plugins), by architdate, santacrab2, and contributors. See the [vendoring notice](PKHeX.AutoMod/VENDORED.md).
- **UI framework:** [Avalonia](https://github.com/AvaloniaUI/Avalonia).
- **LiveHeX protocol:** [sys-botbase](https://github.com/olliz0r/sys-botbase), by olliz0r.
- **QR codes:** [QRCoder](https://github.com/codebude/QRCoder).
- **Sprites:** [pokesprite](https://github.com/msikma/pokesprite), plus the National Pokédex Icon Dex project and contributors for Arceus sprites.

Distributed under [GNU GPL v3](LICENSE). Third-party components retain their respective licenses and notices. Pokémon names and artwork belong to their respective owners.

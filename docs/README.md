# Documentation

Start with [downloads and setup](../README.md#download) or the [five-step editing workflow](../README.md#getting-started). Expand the section that matches what you want to do.

<details>
<summary><strong>Use the app — editing, tools and shortcuts</strong></summary>

- [Feature guide](features.md): Auto-Legality Mod, Living Dex, reports, LiveHeX, backups, languages, and updates.
- [Accessibility and shortcuts](accessibility.md): keyboard navigation and screen-reader notes.
- [Screenshots](../README.md#screenshots): browse the editor, save tools, and reports.
- [Support and bug reports](../README.md#community): what to include and how to protect private save data.

</details>

<details>
<summary><strong>Install or update — choose your operating system</strong></summary>

- [Windows, macOS, and Linux setup](../README.md#download): release packages and platform-specific instructions.
- [Linux AppImage](packaging.md#appimage-catalog-metadata-and-updates): requirements, update metadata, and FUSE fallback.
- [Linux Flatpak](packaging.md#linux-flatpak): runtimes, sandbox file access, and updating the standalone bundle.
- [Signing and distribution](packaging.md): signed, self-signed, and unsigned artifacts; package-manager templates.
- [Settings and backup locations](features.md#platform-configdata-directories): find application data separately from the executable.

</details>

<details>
<summary><strong>Contribute — translations, code and screenshots</strong></summary>

- [Contributing](../CONTRIBUTING.md): translation format, placeholders, and contribution checks.
- [Development guide](development.md): build/test/run, architecture, upstream Core synchronization, vendored AutoMod, and releases.
- [Icon system](icons.md): vector icon grid, theme tokens, and guardrail test.
- [Visual regression baselines](visual-regression.md): 24-frame Skia acceptance matrix and baseline regeneration.
- [Headless UI harness](../Tests/PKHeX.Avalonia.Tests/Harness/README.md): full-app headless testing and capability matrix.
- [Gen 3 ticket state mappings](gen3-ticket-state-mappings.md): Emerald/FRLG/RS ticket flag and item ID reference.
- [Screenshot generation](screenshots/README.md): reproduce the real-view headless captures and understand their fixture provenance.
- [Repository instructions](../AGENTS.md): protected source, localization, versioning, and branch/PR conventions.

</details>

<details>
<summary><strong>Maintain releases — packaging, CI and distribution</strong></summary>

- [Packaging guide](packaging.md): installer builds, signing configuration, AppImage, and Flatpak.
- [Development guide](development.md): CI gates and the CI-owned application version bump.
- [Distribution templates](../packaging/): Homebrew and winget templates; their presence does not imply a public listing.

</details>

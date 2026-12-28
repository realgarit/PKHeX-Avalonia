# PKHeX-Avalonia

Native Avalonia 12.x port of [PKHeX](https://github.com/kwsch/PKHeX) on .NET 10 + CommunityToolkit.MVVM (Windows/macOS/Linux). `CLAUDE.md` and `.github/copilot-instructions.md` point here — do not duplicate instructions into them. Domain skills live in [`.agents/skills/`](.agents/skills/).

## Hard Rules

- **`PKHeX.Core/` is a byte-for-byte upstream mirror** of `kwsch/PKHeX`. Never edit it manually — fix consumer layers instead. Only `chore/sync-pkhex-core-*` PRs via [`sync-upstream-core`](.agents/skills/sync-upstream-core/SKILL.md) touch it.
- **`PKHeX.AutoMod/` is vendored** from `santacrab2/PKHeX-Plugins` ([`VENDORED.md`](PKHeX.AutoMod/VENDORED.md)) — no `.cs` edits under `AutoMod/` or `Enhancements/`.
- **No direct pushes to `main`.** Use a feature branch + PR.
- **Never edit `<UIVersion>`** in `Directory.Build.props`. `.github/workflows/release.yml` derives it from the highest `v*` git tag. **PR title prefix drives the bump:** `feat:` → minor, `fix`/`chore`/`deps`/`refactor`/`docs`/`test`/`ci`/`sync:` → patch, `!` or `breaking` label → major. `<Version>` tracks upstream `PKHeX.Core` (sync PRs only).
- **One release per round.** Merging does not release; `release.yml` runs daily at 19:00 UTC or manually after the round's merges (`gh workflow run release.yml -f dry_run=false`).

## Architecture

6-project Clean Architecture (enforced by [`LayerDependencyTests.cs`](Tests/PKHeX.Architecture.Tests/LayerDependencyTests.cs)):

```text
PKHeX.Core            no refs (upstream 1:1 mirror)
PKHeX.AutoMod         -> Core (vendored ALM)
PKHeX.Application     -> Core (ports/abstractions; no UI/IO/Avalonia/Skia/MVVM)
PKHeX.Infrastructure  -> Application, Core, AutoMod (no Avalonia/Skia/MVVM)
PKHeX.Presentation    -> Application, Core (Avalonia-free ViewModels)
PKHeX.Avalonia        -> Core, Application, Infrastructure, Presentation (host)
```

- `ViewLocator` ([`PKHeX.Avalonia/ViewLocator.cs`](PKHeX.Avalonia/ViewLocator.cs)) maps ViewModels to Views.
- Modeless tool windows use `IWindowService.ShowTool` / `CloseAllTools()`; modals use `IDialogService` / `ShowDialogAsync`.
- Menus, tool launcher, and shortcuts share descriptors in `MainWindowViewModel.Workspaces.cs` and `SaveEditorCapabilities.cs`.
- `ISpriteRenderer` returns PNG `byte[]` (`PngBytesToBitmapConverter` materializes in Views). `GameInfo.*` statics are read-only outside `LanguageService`.

## Build, Test & CI

```bash
dotnet build PKHeX.sln -c Release   # must have 0 warnings
dotnet test PKHeX.sln -c Release
```

- **CI is hosting-only:** `.github/workflows/ci.yml` runs a single Ubuntu build **without tests** (skips markdown-only PRs). Run tests locally before opening a PR. The full 3-OS test/visual matrix is manual in `.github/workflows/full-check.yml`.
- **Guardrail tests** (in `Tests/`):
  - `AccessibilityAuditTests.cs` — `AutomationProperties.Name` on icon-only controls (`accessibility-allowlist.txt`).
  - `LocalizationAuditTests.cs` — no hardcoded user-facing strings in `.axaml`/ViewModels.
  - `IconSystemTests.cs` — no emoji/raw glyphs in `.axaml`; use `PathIcon` from `Styles/Icons.axaml` ([`docs/icons.md`](docs/icons.md)).
  - `LayerDependencyTests.cs` — Clean Architecture reference direction.
  - `VisualAcceptanceMatrixTests.cs` — Skia 24-frame baselines enforced on Windows; regenerate with `PKHEX_VISUAL_UPDATE=1 dotnet test Tests/PKHeX.Avalonia.Render.Tests -c Release --filter "FullyQualifiedName~VisualRegression"` ([`docs/visual-regression.md`](docs/visual-regression.md)).

## PR, Release Notes & Upstream Sync

- **PR body:** Include `## Release note` (1–2 short ASD-STE100 user-facing sentences, no links/PR numbers, or `none` for CI/docs/tests/internal changes). `release.yml` posts it to Discord `#downloads-and-updates` via `.github/scripts/announce-release.py`.
- **Merge strategy:** Wait for green checks (`gh pr checks <n> --watch`), then merge commit (`gh pr merge <n> --merge --delete-branch`).
- **Localization:** 10 flat JSON files in `PKHeX.Presentation/Localization/Strings/` (`de`, `en`, `es`, `fr`, `it`, `ja`, `ko`, `pt-BR`, `zh-Hans`, `zh-Hant`). Add every new UI key to all 10 (`pt-BR` is UI-only; maps to English for Core game data). Group new keys next to their prefix to avoid end-of-file merge conflicts.
- **Themes:** `Dark` and `Light` (`HighContrast`/`System` stay readable for legacy settings).
- **Dependencies:** One major version per PR (Avalonia/SkiaSharp); SkiaSharp follows `Avalonia.Skia`. Keep `xunit.v3` on 3.x (4.x breaks `Avalonia.Headless.XUnit` discovery). Dependabot auto-merges minor/patch.
- **Upstream sync:** Daily check compares `.github/upstream-sync/last-synced-sha.txt` against `kwsch/PKHeX`. Follow [`.agents/skills/sync-upstream-core/SKILL.md`](.agents/skills/sync-upstream-core/SKILL.md).

## Non-Obvious Gotchas

- `Screen.WorkingArea` is in desktop units — divide by `WindowBase.DesktopScaling`, never `TopLevel.RenderScaling` (differs on macOS Retina).
- `EntityImportSettings.None` is `Verbatim` and skips checksum refresh; use `EntityImportSettings.SlotTransition` in tests. Core sets `State.Edited = true` on slot writes, so reset it when seeding a "freshly loaded" save fixture.
- `GameInfo.FilteredSources` is process-wide — unit tests needing real move/species lists must set and restore it.
- macOS CJK text is taller than Windows: views at minimum size need scrolling regions, not fixed `Auto` rows.

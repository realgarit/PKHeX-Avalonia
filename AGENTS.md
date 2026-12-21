# PKHeX-Avalonia

> Canonical instructions for all coding agents (Claude Code, Codex, GitHub Copilot). Codex reads this directly; `CLAUDE.md` and `.github/copilot-instructions.md` are pointers to it — never edit or duplicate content into them.

A native Avalonia (12.x) port of [PKHeX](https://github.com/kwsch/PKHeX), the Pokémon save editor — cross-platform (Windows/macOS/Linux) built on .NET 10 + Avalonia 12.x with CommunityToolkit.MVVM.

The `.claude/` and `.codex/` directories contain project automation (hooks, subagents). Shared repository skills live in [`.agents/skills/`](.agents/skills/) (`.claude/skills/` is a symlink/junction bridge).

## Hard Rules

1. **`PKHeX.Core/` is a byte-for-byte upstream mirror** of kwsch/PKHeX. Never edit it manually to make something compile — port the fix into the consumer layers (`PKHeX.Application`, `PKHeX.Infrastructure`, `PKHeX.Presentation`, `PKHeX.Avalonia`) instead. The only exception is a `chore/sync-pkhex-core-*` branch produced by [`sync-upstream-core`](.agents/skills/sync-upstream-core/SKILL.md).
2. **`PKHeX.AutoMod/` is vendored** from santacrab2/PKHeX-Plugins. See [`PKHeX.AutoMod/VENDORED.md`](PKHeX.AutoMod/VENDORED.md) for the re-sync procedure — no `.cs` source edits under `AutoMod/` or `Enhancements/`.
3. **No direct pushes to `main`.** Every change goes through a feature branch + PR (enforced by `.claude/hooks/block-main-writes.sh` and `.codex/hooks/block-main-writes.sh`).
4. **Never touch `<UIVersion>` in a PR — CI owns the version bump.** `.github/workflows/release.yml` derives the next version from the highest existing `v*` git tag (never from `Directory.Build.props`), writes `<UIVersion>`, commits, tags, and publishes in one run. [`.agents/skills/pr-checklist`](.agents/skills/pr-checklist/SKILL.md) flags a hand-edited `<UIVersion>` as an error. **Your PR title prefix is the version input**: `feat:` → minor, `fix`/`chore`/`deps`/`refactor`/`docs`/`test`/`ci`/`sync:` → patch, `breaking` label or `!` in the prefix → major, unclassified → patch. Top-level `<Version>` tracks upstream `PKHeX.Core` and is updated only by a sync PR.
5. **One release per round, never one per merge.** Merging to `main` does not publish a release. `release.yml` runs daily at 19:00 UTC and skips when nothing releasable changed (only app changes or package-shaping scripts `prepare-appdir.sh`, `prepare-flatpak.py`, `update-flatpak-nuget.py`, `publish-flathub.py` ship a release; docs, automation, workflows, and check scripts do not). At the end of a work round with user-visible changes, merge all PRs first, then dispatch ONE release: `gh workflow run release.yml -f dry_run=false`. Never dispatch a release per PR or per fix.

## Architecture

Six-project Clean Architecture split (enforced by [`Tests/PKHeX.Architecture.Tests/LayerDependencyTests.cs`](Tests/PKHeX.Architecture.Tests/LayerDependencyTests.cs)):

```text
PKHeX.Core            no project references (upstream 1:1 mirror)
PKHeX.AutoMod         -> Core (vendored ALM engine)
PKHeX.Application     -> Core (ports/abstractions, no UI/IO deps)
PKHeX.Infrastructure  -> Application, Core, AutoMod (implementations)
PKHeX.Presentation    -> Application, Core (Avalonia-free ViewModels)
PKHeX.Avalonia        -> Core, Application, Infrastructure, Presentation (host/composition root)
```

Key patterns and constraints (see [docs/development.md](docs/development.md) for details):

- **Layering:** `PKHeX.Application` and `PKHeX.Infrastructure` stay free of Avalonia, Skia, and CommunityToolkit.Mvvm (plain events/POCOs). `PKHeX.Presentation` must not reference `PKHeX.Infrastructure` or Avalonia.
- **`ViewLocator`** ([`PKHeX.Avalonia/ViewLocator.cs`](PKHeX.Avalonia/ViewLocator.cs)) — compile-checked ViewModel → View dictionary in the host.
- **Modeless tool windows:** [`IWindowService.ShowTool`](PKHeX.Application/Abstractions/IWindowService.cs) + `CloseAllTools()` (singleton per VM, remembers session bounds, closed on save change). Modals use `IDialogService` + `IWindowService.ShowDialogAsync`.
- **Capability registry:** Menus, tool launcher, and configurable shortcuts share descriptors in [`MainWindowViewModel.Workspaces.cs`](PKHeX.Presentation/ViewModels/MainWindowViewModel.Workspaces.cs) and [`SaveEditorCapabilities.cs`](PKHeX.Presentation/ViewModels/SaveEditorCapabilities.cs).
- **Sprites & data:** `ISpriteRenderer` returns PNG `byte[]` (`PngBytesToBitmapConverter` materializes bitmaps in Views). Thin per-gen editors access Core blocks directly; stateless workflow use cases are `new`'d at call sites; `GameInfo.*` statics are read-only outside `LanguageService`.

## Workflow

- **Branch + PR + auto-merge:** Branch off `main`, run `dotnet build PKHeX.sln -c Release` and `dotnet test PKHeX.sln -c Release` locally (`.github/workflows/ci.yml` is a single Ubuntu build without tests; the full 3-platform test/catalog/visual-regression matrix lives in `.github/workflows/full-check.yml` for manual dispatch), verify with [`.agents/skills/pr-checklist/SKILL.md`](.agents/skills/pr-checklist/SKILL.md), push, and open a PR. Agent-created PRs auto-merge once CI passes (`gh pr checks <n> --watch`, then `gh pr merge <n> --merge --delete-branch`), then switch back to `main`. Markdown-only PRs skip the build in `ci.yml`.
- **Worktree shipping:** `block-main-writes.sh` checks the shell's cwd branch — run commit/push/PR commands from a session whose cwd is inside the feature worktree. Stage bulk temp files inside the worktree on real disk, never tmpfs.
- **Release notes & Discord:** `.github/workflows/release.yml` (`discord-announce` job) automatically posts text-only release updates to Discord `#downloads-and-updates` via `.github/scripts/announce-release.py`. Every PR body must include a `## Release note` section (see [`.github/pull_request_template.md`](.github/pull_request_template.md)): 1–2 short ASD-STE100 sentences for users (no links, PR/issue numbers, download instructions, or private save data), or `none` for CI/docs/tests/tooling/internal refactors. For contributor PRs, edit/adopt the note before merging (the script trusts notes only when author and last editor have push access). Do not post release updates manually unless `discord-announce` failed or was skipped (`gh workflow run discord-announce.yml -f tag=vX.Y.Z`).

## Build / Test & Guardrails

```bash
dotnet build PKHeX.sln -c Release
dotnet test PKHeX.sln -c Release
```

A clean build must produce **0 warnings**. Test projects under `Tests/`: `PKHeX.Core.Tests`, `PKHeX.Avalonia.Tests`, `PKHeX.Avalonia.Render.Tests`, `PKHeX.Architecture.Tests` (see [docs/development.md](docs/development.md#test-suite-overview) and [Harness/README.md](Tests/PKHeX.Avalonia.Tests/Harness/README.md)).

Guardrail tests that fail locally (and in `full-check.yml`) if ignored:

- [`AccessibilityAuditTests.cs`](Tests/PKHeX.Avalonia.Tests/AccessibilityAuditTests.cs) — requires `AutomationProperties.Name` on icon-only interactive controls (`accessibility-allowlist.txt` for justified exceptions).
- [`LocalizationAuditTests.cs`](Tests/PKHeX.Avalonia.Tests/LocalizationAuditTests.cs) — rejects hardcoded user-facing literals in `.axaml` and ViewModels (`localization-allowlist.txt` is empty; all editors are migrated).
- [`IconSystemTests.cs`](Tests/PKHeX.Avalonia.Tests/IconSystemTests.cs) — rejects emoji/raw glyph characters in `.axaml`; use vector `PathIcon` entries from `Styles/Icons.axaml` (see [docs/icons.md](docs/icons.md)).
- [`LayerDependencyTests.cs`](Tests/PKHeX.Architecture.Tests/LayerDependencyTests.cs) — enforces Clean Architecture reference direction.
- [`VisualAcceptanceMatrixTests.cs`](Tests/PKHeX.Avalonia.Render.Tests/VisualRegression/VisualAcceptanceMatrixTests.cs) — real-Skia 24-frame visual baselines enforced on Windows (regenerate on Windows after intended UI changes; see [docs/visual-regression.md](docs/visual-regression.md)).

## Localization & Theming

- **Localization:** 10 flat JSON catalogs in `PKHeX.Presentation/Localization/Strings/` (`de`, `en`, `es`, `fr`, `it`, `ja`, `ko`, `pt-BR`, `zh-Hans`, `zh-Hant`). Add every new UI string to **all 10** files (`pt-BR` is UI-only; `LanguageService.GetDataLanguage` maps it to English for Core game data). See [CONTRIBUTING.md](CONTRIBUTING.md).
- **Theming:** User-facing themes are **Dark** and **Light** (`IThemeService` / `ThemeService.cs` / `Styles/Theme.axaml`). `HighContrast` and `System` remain readable legacy `AppTheme` enum values for older settings files.

## Dependency Policy & Upstream Sync

- **Dependencies:** Take new major versions (including Avalonia and SkiaSharp) as focused, UI-tested PRs — one major per PR, never bundled into routine sweeps. SkiaSharp follows `Avalonia.Skia`. `PKHeX.Avalonia.Tests` and `PKHeX.Avalonia.Render.Tests` stay on the `xunit.v3` major that `Avalonia.Headless.XUnit` targets (3.x; 4.x fails discovery). Dependabot auto-merges minor and patch updates; major updates wait for manual review.
- **Upstream sync:** A daily workflow compares `.github/upstream-sync/last-synced-sha.txt` against `kwsch/PKHeX` and opens a `sync` issue when upstream moves. Follow [`.agents/skills/sync-upstream-core/SKILL.md`](.agents/skills/sync-upstream-core/SKILL.md): branch `chore/sync-pkhex-core-<short7>`, mirror `PKHeX.Core/` 1:1 (`diff -rq` = 0), fix consumer call sites only, update `last-synced-sha.txt` (and `<Version>` if upstream's moved, never `<UIVersion>`), open `frontend-parity` issues for genuine WinForms UI gaps, verify 0 warnings + all tests, and auto-merge once green.

## Style, Testing & Tooling Conventions

- **Clean architecture over shims:** Prefer the architecture-correct design over expedient hacks.
- **No planning docs in repo:** Never commit AI planning artifacts (specs/plans) to git history. **Explicit exception (2026-09-18):** keep the approved handoff in [`docs/ui/compact-redesign/`](docs/ui/compact-redesign/) versioned.
- **UI testing (computer-use on macOS):** Publish a real `.app` bundle (`dotnet publish PKHeX.Avalonia/PKHeX.Avalonia.csproj -c Debug -r osx-arm64 --self-contained -o <dir>`), launch `open <dir>/PKHeX.Avalonia.app`, grant accessibility to `io.pkhex.avalonia`, open saves via **File → Open** (defaults to `Tests/savefiles/`, no CLI path arg), and re-screenshot before each click.
- **Automation tooling:** `.claude/` hooks/agents and `.codex/` hooks/agents are committed tooling (changes go via branch + PR). Keep `.claude/worktrees/`, `.claude/settings.local.json`, and `.claude/scheduled_tasks.lock` gitignored.
- **Session continuity:** Before ending substantial work in any agent tool, record durable context (decisions, gotchas, resumable state) under Working notes below; move older entries to [docs/working-notes-archive.md](docs/working-notes-archive.md) when needed so `AGENTS.md` stays concise.

<!-- agent-hybridization: v2 -->
## Cross-agent conventions

- This file (`AGENTS.md`) is the single source of truth for always-on agent instructions in this repo (AAIF open standard). Tool-specific pointer files (`CLAUDE.md`, `.github/copilot-instructions.md`, `GEMINI.md` if present) are pointers only — never duplicate content into them. Keep this file focused on **non-discoverable** facts and well under 24 KB (Antigravity per-file budget) / 32 KiB (Codex default cap).
- Shared repository skills live in `.agents/skills/` (one folder per skill with a `SKILL.md` per the `agentskills.io` open standard). Codex, GitHub Copilot, Cursor, Google Antigravity, and Gemini CLI scan `.agents/skills/`. Claude Code scans `.claude/skills/` natively — keep any `.claude/skills/` compatibility bridge pointer-only or generated from `.agents/skills/`; never maintain two independent sources. New shared skills always go in `.agents/skills/`.
- Path-scoped rules (e.g., `.claude/rules/`, `.agents/rules/`, `.github/instructions/`, `.cursor/rules/`) stay scoped to their file globs rather than being flattened into root `AGENTS.md`.
- Local/personal overrides (`AGENTS.override.md`, `CLAUDE.local.md`, `.claude/settings.local.json`) belong outside shared instructions.
- MCP server configs vary by tool (`.mcp.json`, `.cursor/mcp.json`, `.github/mcp.json`/`.vscode/mcp.json`, `.codex/config.toml`, `.gemini/settings.json`). Keep server definitions aligned when modifying them.
- Session continuity across tools: before ending substantial work in ANY tool, record durable context (decisions, gotchas, resumable state) in "Working notes" below or fold it into the relevant section above.

## Working notes

<!-- Any agent: keep at most 5–10 short dated bullets (YYYY-MM-DD — note). Prune stale notes, fold durable rules into sections above, or spill longer logs to .agents/notes/ or docs/ so AGENTS.md stays lean. -->

- 2026-12-13 — Code & doc cleanup rally: archived pre-November 2026 working notes to `docs/working-notes-archive.md`, removed obsolete `docs/superpowers/` density docs, corrected outdated doc/skill/reviewer references (`Options → Language` → `Help → Language`, 10 locale files, Dark/Light themes, capability-registry menu wiring, 6-project diagram with `PKHeX.AutoMod`, 2026-12-10 CI split), removed 7 superseded editor stubs (`AccessorEditor`, `BoxExporter`, `BoxListEditor`, `DatabaseEditor`, `EncountersEditor`, `EventWorkEditor`, `ReportViewModel`), their 31 orphan locale keys across all 10 JSON catalogs (keeping `EventWorkEditor_WorkValueLabel` used by `CategorizedEventEditor.axaml`), and 25 unreferenced legacy style selectors in `Theme.axaml`/`ControlSystem.axaml`.
- 2026-12-10: CI is hosting only (owner's decision for all his repositories). `ci.yml` is one Ubuntu build without tests, the Flatpak build runs in the release and by hand, and the old matrix is `full-check.yml`. Run the checks on your machine before a PR. CI will not catch a failing test. Dependabot merges every minor and patch update by itself now; major updates wait for a person.
- 2026-11-30 — Round: Core sync to `ab1e177` (#581), legal moves listed first in the move pickers (#579, issue #577), QRCoder 1.9.0 (#578), and seven contributor PRs from SanteeMarcel (#560-#566) merged after maintainer review fixes. Core changes that affect consumers: `EntityImportSettings.None` is now `Verbatim` and does NOT refresh the checksum, so a test that seeds a slot with `None` can leave an entity that reads as invalid; use `EntityImportSettings.SlotTransition` for "valid entity, no dex/record/handler updates". `UndoRedoService` keeps `None` on purpose (exact byte restore). Core now sets `State.Edited = true` on every slot write, so a test save that is seeded with `SetBoxSlotAtIndex` must reset `State.Edited` before it stands for a freshly loaded file (the unsaved-changes prompt otherwise blocks Close). `SaveFile.SetUpdate*` became `SaveFile.DefaultImportFlags` (`SlotWriteSettings.GetImportFlags()`), the Virtual Console sources moved to `EntityConverter.Bank`, and the Dream World tables are reached through `Encounters5Dream.GetAll`. New upstream options without Avalonia controls are tracked in #580 (low priority). Fork PRs from a first-time contributor show NO checks until a maintainer approves each run: list them with `gh api "repos/realgarit/PKHeX-Avalonia/actions/runs?status=action_required"` and approve with `gh api -X POST .../actions/runs/<id>/approve` after checking that the diff touches no workflow, script, project or vendored path; every new push needs a new approval. Parallel PRs that append locale keys at the end of the catalogs conflict with each other; moving each PR's new keys after the last existing key with the same prefix (line-based, values untouched) makes them merge in any order, which a trial merge of all branches confirmed. `GameInfo.FilteredSources` is process-wide and is NOT the loaded save's list in plain unit tests: a test that needs real move/species lists must set it and restore it. Declined: #567 (Let's Go party strip; upstream hides it and box slots carry party markers) and #568 (two saves side by side; two windows with cross-window drag cover it). Discord: a bad-egg report for Moon could not be reproduced (480 Encounter Database entities round-trip with valid checksums on the Sun and Ultra Sun fixtures).
- 2026-11-07 (second round) — All open issues closed: #542 Battle Box/Team unlock (Gen 6 got a small staged Battle Box session; SWSH no-op Apply no longer rewrites a 255 badge count to 8), #541 HG/SS Safari Zone editor, #316 standalone Pokémon workspace (in-memory blank save, never written; Save/Save As disabled, unsaved-changes prompt skipped), #260 Block Editor dump/compare parity, #255/#247 exact per-save editor capabilities (`SaveEditorCapabilities.cs`, 18-save matrix test) and detachable Box/Party/Pokémon editor windows, #249/#245 styled-before-measure dialog sizing (`Controls/DialogSize.cs`) plus `Styles/Icons.axaml` (provenance in docs/icons.md), #244 slot hover card, #248 visual baselines, #355 umbrella. Guardrails added: `IconSystemTests` rejects emoji/raw glyphs (★ ✕ ◀ ▶ 🔍 →) in views — use a PathIcon from Styles/Icons.axaml; visual baselines (Tests/PKHeX.Avalonia.Render.Tests/VisualRegression) fail only on Windows, so after any UI change regenerate on Windows with `PKHEX_VISUAL_UPDATE=1 dotnet test Tests/PKHeX.Avalonia.Render.Tests -c Release --filter "FullyQualifiedName~VisualRegression"` and review the PNGs (see docs/visual-regression.md). macOS CJK text is taller than on Windows: views at their minimum size need scrolling regions, not fixed Auto rows (the Block Editor detail pane failed macOS ja 620x440 until it scrolled). Parallel feature PRs all append localization keys at the end of the 10 catalogs, so each merge conflicts there; resolve by keeping both blocks and checking for valid JSON with no duplicate keys. Verification was headless only.
- 2026-11-07 — Screen sizes: `Screen.WorkingArea` is in desktop units, so divide by `WindowBase.DesktopScaling`, never `TopLevel.RenderScaling`. They match on Windows/X11, but macOS desktops are in points (DesktopScaling 1) while Retina renders at 2x, so the old division capped every dialog at about half the screen (Discord report, #537: PKM Database opened ~690 wide, below its 800 minimum, and Avalonia clipped both edges). Measured modal dialogs now also run `ConstrainToolBounds` (view minimum + scroll fallback). Linux interface scale (#534): `AppSettings.Linux.InterfaceScalePercent` (0 = desktop) is exported by `Program.Main` as `AVALONIA_GLOBAL_SCALE_FACTOR` before the X11 backend starts, unless the user exported one; Avalonia's X11 backend honours it (also `AVALONIA_SCREEN_SCALE_FACTORS`, `Xft.dpi`), the Wayland backend ignores it and follows the compositor. Neither fix is verified on native macOS/GNOME; headless/unit tests only.

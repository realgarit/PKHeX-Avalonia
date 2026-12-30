# Feature guide

Short, practical guide to the tools that go beyond a straight WinForms-to-Avalonia port. For
keyboard/screen-reader behavior see [accessibility.md](accessibility.md); for build artifacts see
[packaging.md](packaging.md).

## Auto-Legality Mod (Showdown → legal Pokémon)

Paste a [Pokémon Showdown](https://pokemonshowdown.com/) export-format set and get back a legal,
ready-to-inject `PKM` — same engine as the original Windows Auto Legality Mod plugin.

- **Open it:** **Tools → Pokémon** includes **Import Set from Clipboard**, **Import Team from Clipboard**, **Export Set to Clipboard**, **Export Box to Clipboard**, and **Export All Boxes to Clipboard** (or search **Showdown** in the `Ctrl+K` tool launcher; see [accessibility.md](accessibility.md) for customizable shortcuts).
- **Under the hood:** the legalization engine lives in `PKHeX.AutoMod` (vendored from
  [santacrab2/PKHeX-Plugins](https://github.com/santacrab2/PKHeX-Plugins), see
  [`PKHeX.AutoMod/VENDORED.md`](../PKHeX.AutoMod/VENDORED.md)) and picks an encounter, ball,
  moves, EVs/IVs, and any other detail needed to satisfy `PKHeX.Core`'s legality checker.
- **Caveats:** if no legal encounter exists for the requested species/form/game combination, the
  import fails with an error rather than producing an illegal mon. Nicknames, OT, and language are
  filled with sensible defaults when the Showdown text doesn't specify them.

## Living Dex generator

Fills an entire Pokédex's worth of boxes with legal Pokémon, one per species (and, where relevant,
per form), using the same Auto-Legality engine as the Showdown importer.

- **Open it:** **Tools → Save Editors → Generate Living Dex…** (or `Ctrl+K` launcher).
- **What it does:** walks the currently loaded save's Pokédex, generates a legal encounter for
  each missing entry, and places it into open box slots. It reports which species it couldn't
  place (no free slot, no legal encounter for that game) rather than silently skipping them.
- **Caveats:** it needs enough free box space for the full dex; run it on a save with room to
  spare, or clear boxes first.

## Whole-save legality audit

A tool window that runs the legality checker over every Pokémon in the save at once, instead of
one slot at a time in the main editor.

- **Open it:** Tools → Data → Legality Audit.
- **What it shows:** one row per occupied slot (box + party) with its legality verdict, so you can
  find every illegal or flagged entry in a save without clicking through each box individually.

## LiveHeX (live console box editing over Wi-Fi)

Reads and writes Pokémon directly on a running Nintendo Switch game over the local network,
instead of editing an exported save file.

- **Open it:** **Tools → Save Editors → LiveHeX…** (or `Ctrl+K` launcher).
- **Requires:** the console must be running
  [**sys-botbase**](https://github.com/olliz0r/sys-botbase) (a homebrew sysmodule — requires a
  hackable/CFW Switch) and be reachable over Wi-Fi; enter its IP address in the LiveHeX window to
  connect. USB connections are out of scope for v1.
- **Supported games:** Sword/Shield, Brilliant Diamond/Shining Pearl, Legends: Arceus, and
  Scarlet/Violet (see the firmware-version matrix in
  [`PKHeX.Infrastructure/LiveHex/NOTICE.LiveHeX.md`](../PKHeX.Infrastructure/LiveHex/NOTICE.LiveHeX.md)).
- **Implementation note:** unlike the vendored Auto-Legality engine, LiveHeX's connectivity is a
  **clean-room** re-implementation of the small, public sys-botbase TCP protocol
  (`PKHeX.Infrastructure/LiveHex/`) — it does not vendor upstream's USB/3DS-capable injection
  code. See the NOTICE file linked above for why.
- **Caveats:** this edits the console's live memory. A bad write can corrupt your in-game save;
  keep a backup (see the backup manager below) before making changes you're not sure about.

## Save backup manager & save diff

Automatic backups of every save you open or write, plus a tool to compare two saves slot-by-slot.

- **Open it:** **Tools → Save Editors → Backup Manager…** (and **Compare Saves…** in the same menu).
- **What it does:** `SaveBackupService` (`PKHeX.Infrastructure/SaveBackupService.cs`) snapshots a
  save before it's overwritten, timestamped and kept in the app's per-platform data directory (see
  Platform config/data directories below). The Backup Manager window lists all backups for the
  current save, lets you restore one, and opens the diff view to compare two saves and see which
  boxes/slots changed.

## Theme system

Dark and Light themes, switchable at runtime from the top bar or Settings with no restart.

- **Change it:** top-bar theme selector, or **Help → Settings → Appearance → Theme**.
- **Implementation:** `PKHeX.Avalonia/Services/ThemeService.cs` applies the selection via
  Avalonia's `ThemeVariant`; resource dictionaries live in `PKHeX.Avalonia/Styles/Theme.axaml`.
  `HighContrast` and `System` remain readable legacy `AppTheme` enum values for older settings
  files, and the `HighContrast` dictionary stays in `Theme.axaml` for compatibility. Your choice
  persists in app settings across restarts.

## Localization (10 languages)

The app shell — menus, dialogs, settings, status messages — is localized into English, Japanese,
Korean, French, Italian, German, Spanish, Simplified Chinese, and Traditional Chinese (the same
nine languages `PKHeX.Core` uses for game data), plus Brazilian Portuguese. `PKHeX.Core` has no
Portuguese game data, so with Portuguese selected the shell is translated and species, moves, items
and locations show in English.

- **Change it:** Help → Language, or Settings → Appearance → Language. Switching applies
  immediately across the whole UI, no restart required.
- **Where strings live:** `PKHeX.Presentation/Localization/Strings/*.json`, one flat JSON file per
  language; `en.json` is the source of truth and any missing key in another language falls back to
  English rather than showing blank text or a raw key.
- **Contributing a translation or fixing one:** see [CONTRIBUTING.md](../CONTRIBUTING.md), which
  covers the file format, placeholders, menu-mnemonic conventions, and the guardrail tests.
- **Status:** all application shell views and editor ViewModels are localized (`Tests/PKHeX.Avalonia.Tests/localization-allowlist.txt` is currently empty).

## In-app update checker

Checks GitHub Releases for a newer version and shows what changed. Use **Help → About → Check for Updates**, or the update check in Settings.

- **Startup:** automatic checks and the once-per-upgrade changelog are configurable in Settings. A failed background check stays quiet; a manual check reports its result.
- **Installation:** supported packages offer an in-app download/install flow. Available actions depend on the running package and installation location. Release assets are also available from the [official release page](https://github.com/realgarit/PKHeX-Avalonia/releases).
- **Flatpak:** release notes remain available, but Flatpak owns installation. For the standalone GitHub bundle, download the newer bundle and install it with the same command as the original. There is no application update remote for that bundle. See the [Flatpak guide](packaging.md#linux-flatpak).
- **Implementation:** `UpdateCheckCoordinator` in Presentation coordinates notifications and manual checks; `GitHubUpdateCheckService` and `GitHubUpdateInstaller` in Infrastructure handle release data and installation.

## OS drag-and-drop

- **Drag out (box/party slot → desktop):** writes a decrypted entity file (e.g. `.pk9`) to a temp
  location and hands the OS a real file reference via Avalonia's `IStorageProvider`. This is
  desktop-backed: availability depends on the desktop backend and file-access permissions. If the
  backend cannot resolve a real file path for the temp file, drag-out falls back to in-app-only
  dragging (box ↔ party).
- **Drag in** accepts `.pk1`–`.pk9`, `.pb7`/`.pb8`, `.pa8`, encrypted `.ek*`, and Mystery Gift
  files, reusing the same detection/conversion/legality pipeline as the folder import feature.
  Incompatible or unreadable files are rejected with a message dialog rather than crashing or
  silently corrupting a slot.
- **Set (verbatim)** in the box or party slot menu, or `Ctrl+Shift+Click`, writes the
  current editor Pokémon without automatic slot changes or format conversion. Hold `Ctrl`
  when dropping the editor sprite or copying between slots in the same save to use the
  same write mode. Settings also lets you make verbatim writes the default, or turn off
  slot adjustments and checksum recalculation individually.
- **Drag a save file** onto any part of the main window (a slot, the editor panel, or elsewhere)
  to open it, where the desktop backend permits the drop. If an external drop is ignored, use
  **File → Open**. In Flatpak, opening through the portal may be needed to grant file access.

In **Settings → Virtual Console transfer**, add trainer profiles for Generation 1 or 2
Pokémon. The converter uses these profiles to identify the original game and language
when possible. Select the fallback games to use when no profile matches.

## Platform config/data directories

Settings, backups, and caches live in the OS-standard location instead of next to the executable:

| OS | Config | Data (backups, caches) |
|---|---|---|
| Windows | `%APPDATA%\PKHeX-Avalonia` | `%LOCALAPPDATA%\PKHeX-Avalonia` |
| macOS | `~/Library/Application Support/PKHeX-Avalonia` | same as config |
| Linux | `$XDG_CONFIG_HOME/PKHeX-Avalonia` (falls back to `~/.config/PKHeX-Avalonia`) | `$XDG_DATA_HOME/PKHeX-Avalonia` (falls back to `~/.local/share/PKHeX-Avalonia`) |

Resolution logic is pure and unit-tested for all three platforms regardless of host OS — see
`PKHeX.Infrastructure/Configuration/AppPathResolver.cs`. Settings from the legacy
next-to-executable location are migrated automatically the first time the app starts with the new
version; nothing is lost, and the old location is left in place rather than deleted.

## Accessibility

Keyboard-first navigation for the box/party grids, accessible names on icon-only buttons, and
visible focus in every theme. Full shortcut reference and screen-reader notes in
[accessibility.md](accessibility.md).

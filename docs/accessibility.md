# Accessibility

PKHeX-Avalonia aims to be usable entirely with the keyboard and to expose a
meaningful structure to screen readers (VoiceOver on macOS, NVDA/Narrator on
Windows, Orca/AT-SPI on Linux X11). This document covers default keyboard
shortcuts, navigation, and screen-reader behavior.

## Global shortcuts (main window)

Shortcuts below use `Primary` (`Ctrl` on Windows/Linux, `Cmd` on macOS) and can
be customized in **Help → Keyboard Shortcuts…** or **Settings → Keyboard
Shortcuts**.

| Shortcut | Action |
|---|---|
| `Primary+O` | Open a save file |
| `Primary+S` | Save |
| `Primary+Shift+S` | Save As… |
| `Primary+Z` | Undo |
| `Ctrl+Y` / `Cmd+Shift+Z` | Redo |
| `Primary+K` | Open the searchable tool launcher |
| `Primary+1` / `Primary+2` / `Primary+3` | Switch to Pokémon / Save / Search & Reports workspace |
| `Primary+N` | Encounter Database |
| `Primary+D` | PKM Database |
| `Primary+G` | Mystery Gift Database |
| `Primary+R` | Box Data Report |
| `Ctrl+M` (Windows/Linux) | Batch Editor |
| `Alt` | Open the menu bar (standard Avalonia/OS behavior) |
| `Tab` / `Shift+Tab` | Move focus forward/backward through the window |

The main window follows its visual layout: menu bar and top controls →
workspace navigation strip (`Pokémon`, `Trainer`, `Inventory`, `Save`,
`Search & Reports`) → persistent Pokémon editor panel (left) → Box/Party or
save-editor workspace (right) → status bar (and update bar, when shown).

## Box grid (Box tab)

The box grid is a 6×5 grid of slot buttons. It behaves like a single
keyboard-navigable region rather than 30 separate tab stops — press `Tab`
once to enter it, then use:

| Shortcut | Action |
|---|---|
| Arrow keys | Move the selection cursor one slot in that direction |
| `Home` / `End` | Jump to the first / last slot in the box |
| `PageUp` / `PageDown` | Switch to the previous / next box |
| `Enter` / `Space` | Activate the selected slot (loads it into the Pokémon editor) |
| `Ctrl+C` | View: load the selected slot's Pokémon into the editor (same as Ctrl+Click) |
| `Ctrl+V` | Set: write the Pokémon currently in the editor into the selected slot (same as Shift+Click) |
| `Delete` | Clear the selected slot (same as Alt/Option+Click) |
| `Ctrl+F` | Open the Search & Seek tool |
| `F3` / `Shift+F3` | Seek to the next / previous match |

Each slot announces a concise, non-generic name to screen readers — for
example "Slot 12: Pikachu, Lv. 25, shiny" or "Slot 3: Empty" — instead of
just "button". The currently loaded species, level, shiny/egg status, and
legality are all reflected in the announcement.

## Party grid (Party tab)

Same slot model as the box grid, condensed to a 2×3 grid of six slots:

| Shortcut | Action |
|---|---|
| `↑` / `↓` | Move the selection cursor |
| `Enter` / `Space` | Edit the selected slot |
| `Ctrl+C` / `Ctrl+V` / `Delete` | View / Set / Clear, same semantics as the box grid |

Party slots announce e.g. "Party slot 2: Pikachu, Lv. 25, shiny, fainted" or
"Party slot 4: Empty".

## Dialogs

Modal dialogs (Settings, About, editor windows opened from the Tools menu,
etc.) follow standard conventions:

- `Esc` cancels/closes the dialog without applying changes.
- `Enter` confirms the dialog's default action (where one exists).
- Focus lands on the first meaningful control when the dialog opens, and
  returns to the control that opened it once the dialog closes.

## Screen reader structure

- The menu bar, all menu items, and dialog buttons expose their visible
  text as the accessible name automatically.
- Icon-only buttons use shared vector `PathIcon` glyphs from
  `PKHeX.Avalonia/Styles/Icons.axaml` (see [icons.md](icons.md)) and carry a
  localized `AutomationProperties.Name` and tooltip so they announce e.g.
  "Previous Box" or "Close" instead of "button".
- Focus is always visible: the active control shows a focus ring in both
  Dark and Light themes (and in the legacy High Contrast palette).
- **Linux note:** screen-reader (AT-SPI) support in Avalonia 12 requires the
  default X11 backend. Enabling **Settings → Linux display → Use native Wayland
  (experimental)** disables screen-reader support (see
  [X11 and native Wayland](packaging.md#x11-and-native-wayland)).

## Verification status

- **Automated guardrails:** [`AccessibilityAuditTests.cs`](../Tests/PKHeX.Avalonia.Tests/AccessibilityAuditTests.cs)
  scans every `.axaml` view for icon-only interactive controls missing
  `AutomationProperties.Name`, and keyboard-navigation/shortcut behavior is
  tested headlessly.
- **Manual check recommended:** a full live screen-reader pass (VoiceOver on
  macOS, NVDA/Narrator on Windows, Orca on Linux X11) has not been run
  against every dialog. Test menu navigation, box-slot announcements, legality
  readout, and dialog focus return with a screen reader when verifying major
  UI changes.

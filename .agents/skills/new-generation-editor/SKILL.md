---
name: new-generation-editor
description: Use when adding a new generation-specific save-data editor (a "Misc Editor"-style dialog scoped to one SAV<N> type, e.g. coins/BP/flags/records) to PKHeX-Avalonia — scaffolds the View, ViewModel, ViewLocator entry, open-command, localization, and capability-registry menu wiring across the Clean Architecture layers.
---

# New Generation Editor

## Overview

PKHeX-Avalonia's generation-specific editors (`Misc3Editor`, `Misc4Editor`, `Misc7Editor`, `PokeathlonEditor`, etc.) follow one wiring pattern across the Clean Architecture split. Tools menus, the `Ctrl+K` tool launcher, and configurable keyboard shortcuts all share one capability registry in `MainWindowViewModel.Workspaces.cs`.

## When to Use

- Adding a dialog that edits fields specific to one generation/game family (e.g. "Gen 10 Ribbons", "Misc (Gen 10)").
- NOT for fields that already have a cross-gen editor (Pokédex, Trainer Card, Box tools) — extend those instead.

## The 6 Steps

1. **ViewModel** — `PKHeX.Presentation/ViewModels/Misc<N>EditorViewModel.cs`
   - `partial class`, inherits `ViewModelBase`, constructor takes the concrete save type (`SAV<N>`, not the base `SaveFile`).
   - Read/write fields directly through `PKHeX.Core` APIs on that save object — no repository/service indirection needed for simple field editors.
   - Use `[ObservableProperty]` for bound fields and `[RelayCommand]` for actions (CommunityToolkit.Mvvm source generators).
   - Reference: [Misc4EditorViewModel.cs](../../../PKHeX.Presentation/ViewModels/Misc4EditorViewModel.cs)

2. **View** — `PKHeX.Avalonia/Views/Misc<N>Editor.axaml` + `.axaml.cs`
   - Set `x:DataType="vm:Misc<N>EditorViewModel"` for compiled bindings; keep code-behind to `InitializeComponent()`.
   - Use `{loc:Loc Key}` for all user-facing strings, `AutomationProperties.Name` on icon-only controls, and vector `PathIcon` glyphs from `PKHeX.Avalonia/Styles/Icons.axaml` (no emoji/raw glyphs).
   - Reference: [Misc4Editor.axaml.cs](../../../PKHeX.Avalonia/Views/Misc4Editor.axaml.cs)

3. **ViewLocator entry** — `PKHeX.Avalonia/ViewLocator.cs`
   - Add `[typeof(Misc<N>EditorViewModel)] = () => new Misc<N>Editor(),` to the `Map` dictionary (alphabetical by key).
   - This is the *only* place Views and ViewModels are coupled — Presentation never references Avalonia.

4. **Open command** — `PKHeX.Presentation/ViewModels/MainWindowViewModel.EditorDialogs.cs`
   ```csharp
   [RelayCommand(CanExecute = nameof(HasSave))]
   private async Task OpenMisc<N>Async()
   {
       if (CurrentSave is not SAV<N> sav) return;
       await _windowService.ShowDialogAsync(
           new Misc<N>EditorViewModel(sav),
           T("Dialog_Misc<N>Editor"));
   }
   ```
   The generation type-check (`CurrentSave is not SAV<N> sav`) is the guard — it makes the command safely bindable everywhere while only opening for the right save type.

5. **Capability-registry & menu wiring** — `PKHeX.Presentation/ViewModels/MainWindowViewModel.Workspaces.cs`
   - Register the command inside `InitializeToolLauncherItems()` using `RegisterMenuCapability` (or `RegisterConditionalMenuCapability` / a shared predicate in [`SaveEditorCapabilities.cs`](../../../PKHeX.Presentation/ViewModels/SaveEditorCapabilities.cs) when multiple save types qualify):
     ```csharp
     RegisterMenuCapability("Menu_Gen<N>_Misc", OpenMisc<N>Command, "Menu_Gen<N>",
         applies: static s => s is SAV<N>);
     ```
   - `MainWindow.axaml` binds the **Tools** menu directly to `AvailableToolMenuGroups`, so do **not** add hardcoded `<MenuItem Header="Gen <N>">` items in `MainWindow.axaml`.
   - Adding a command to the capability registry automatically derives a shortcut action ID from the command name (`OpenMisc<N>`). Update `Tests/PKHeX.Avalonia.Tests/Shortcuts/shortcut-action-ids.txt` (see `CapabilityMatrixTests` / shortcut tests).

6. **Localization** — `PKHeX.Presentation/Localization/Strings/*.json`
   - Add every new UI key (including the menu label and dialog title) to **all 10** language JSON files (`de`, `en`, `es`, `fr`, `it`, `ja`, `ko`, `pt-BR`, `zh-Hans`, `zh-Hant`).

## Verifying

- Build & test: `dotnet build PKHeX.sln -c Release` (0 warnings) and `dotnet test PKHeX.sln -c Release` (checks `LocalizationAuditTests`, `AccessibilityAuditTests`, `IconSystemTests`, `CapabilityMatrixTests`, and shortcut IDs).
- Launch the app, load a save of the target generation, open the new item from **Tools → Gen \<N\>** (or `Ctrl+K`), confirm the dialog appears and fields round-trip (edit → save → reload).
- Add unit/workflow tests in `Tests/PKHeX.Avalonia.Tests/` alongside existing `Misc*EditorTests.cs` files when the editor has non-trivial field logic.

## Common Mistakes

| Mistake | Fix |
|---|---|
| ViewModel constructor takes `SaveFile` instead of `SAV<N>` | Use the concrete type — the whole point is generation-specific fields only that type exposes |
| Hardcoding `<MenuItem>` in `MainWindow.axaml` or skipping `InitializeToolLauncherItems` | Register in `MainWindowViewModel.Workspaces.cs` via `RegisterMenuCapability` |
| Hardcoding English strings or dialog titles | Add keys to all 10 JSON files and use `{loc:Loc ...}` / `T("...")` |
| Forgetting `ViewLocator.cs` or `shortcut-action-ids.txt` | Register in `ViewLocator.Map` and update the golden shortcut action ID list if tests fail |
| Editing `PKHeX.Core` to add a helper | Don't — `PKHeX.Core` must stay 1:1 with upstream. Put helpers in `PKHeX.Application`/`PKHeX.Presentation` instead |

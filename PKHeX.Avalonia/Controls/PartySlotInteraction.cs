using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using PKHeX.Avalonia.Services;
using PKHeX.Avalonia.Views;
using PKHeX.Presentation.Models;
using PKHeX.Presentation.ViewModels;

namespace PKHeX.Avalonia.Controls;

/// <summary>
/// Shared view-layer routing for party slots. Both the detached PartyViewer and the compact inline
/// PartyStrip use this helper so modifier clicks, drag/drop and double-click activation keep exactly
/// the same meaning in either presentation.
/// </summary>
internal static class PartySlotInteraction
{
    private sealed class InteractionState
    {
        public Point DragStartPoint;
        // Avalonia 12 starts every platform drag from the press that began the gesture (Wayland needs
        // its input serial, macOS its position), so the press is kept until the move threshold is met.
        public PointerPressedEventArgs? DragTrigger;
        public bool IsDragging;
        public Button? DragSourceButton;
    }

    private static readonly ConditionalWeakTable<UserControl, InteractionState> States = new();

    public static void Attach(UserControl owner)
    {
        _ = States.GetValue(owner, static _ => new InteractionState());
        owner.AddHandler(InputElement.PointerPressedEvent,
            (sender, args) => OnSlotPointerPressed(owner, args),
            RoutingStrategies.Tunnel,
            handledEventsToo: true);
        // The inline strip must not steal initial keyboard focus from the box grid.
        if (owner is PartyViewer)
            owner.AttachedToVisualTree += (_, _) => owner.Focus();
    }

    public static void OnSlotPointerPressed(UserControl owner, PointerPressedEventArgs e)
    {
        var state = States.GetValue(owner, static _ => new InteractionState());
        state.DragTrigger = null;
        var button = FindSlotButton(e.Source as Visual);
        if (button?.Tag is not PartySlotData slot || owner.DataContext is not PartyViewerViewModel vm)
            return;

        state.DragStartPoint = e.GetPosition(owner);
        state.DragTrigger = e;

        // Only modifier actions consume the pointer press. A normal click is left to Button.Click so
        // the existing selection command remains the single source of ordinary click semantics.
        if (!e.GetCurrentPoint(null).Properties.IsLeftButtonPressed)
            return;

        switch (SlotClickActionResolver.Resolve(e.KeyModifiers))
        {
            case SlotClickAction.View:
                vm.ViewSlotCommand.Execute(slot);
                break;
            case SlotClickAction.Set:
                vm.SetSlotCommand.Execute(slot);
                break;
            case SlotClickAction.SetVerbatim:
                vm.SetSlotVerbatimCommand.Execute(slot);
                break;
            case SlotClickAction.Delete:
                vm.DeleteSlotCommand.Execute(slot);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    public static async void OnSlotPointerMoved(UserControl owner, object? sender, PointerEventArgs e)
    {
        if (sender is not Button button || !e.GetCurrentPoint(owner).Properties.IsLeftButtonPressed)
            return;

        var state = States.GetValue(owner, static _ => new InteractionState());
        var currentPoint = e.GetPosition(owner);
        var delta = currentPoint - state.DragStartPoint;
        if (Math.Abs(delta.X) < 5 && Math.Abs(delta.Y) < 5)
            return;

        if (state.IsDragging || state.DragTrigger is not { } trigger || button.Tag is not PartySlotData slot || slot.IsEmpty || owner.DataContext is not PartyViewerViewModel vm)
            return;

        state.IsDragging = true;
        state.DragSourceButton = button;
        button.Classes.Add("drag-source");
        try
        {
            // Keep payload creation synchronous until DoDragDropAsync starts. Native macOS drag
            // sessions require the call to happen in the live pointer-moved frame.
            var pk = vm.GetSlotPKM(slot.Slot);
            var storageProvider = TopLevel.GetTopLevel(owner)?.StorageProvider;
            var data = SlotDragTransfer.Create(vm.CreateDragData(slot.Slot), pk, storageProvider);

            await DragDrop.DoDragDropAsync(trigger, data, DragDropEffects.Move | DragDropEffects.Copy);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning($"Party slot drag failed: {ex.Message}");
        }
        finally
        {
            state.IsDragging = false;
            state.DragTrigger = null;
            button.Classes.Remove("drag-source");
            state.DragSourceButton = null;
        }
    }

    public static void OnSlotDragOver(UserControl owner, object? sender, DragEventArgs e)
    {
        if (sender is not Button button || button.Tag is not PartySlotData destSlot || owner.DataContext is not PartyViewerViewModel vm)
            return;

        var data = SlotDragTransfer.TryGet(e.DataTransfer, vm.SessionId);
        if (SlotDragTransfer.IsEditorPayload(e.DataTransfer, vm.SessionId))
        {
            // The editor sprite writes its Pokémon into the slot, the same as Set (Shift+Click).
            e.DragEffects = DragDropEffects.Copy;
        }
        else if (data != null)
        {
            e.DragEffects = SlotDragTransfer.GetDropEffect(data, destSlot.Location, e.KeyModifiers);
        }
        else if (SlotDragTransfer.HasCustomPayload(e.DataTransfer))
        {
            // A stale in-app payload may also carry an exported file. The session token wins.
            e.DragEffects = DragDropEffects.None;
        }
        else if (e.DataTransfer.TryGetFiles() is { Length: > 0 })
        {
            e.DragEffects = DragDropEffects.Copy;
        }
        else
        {
            e.DragEffects = DragDropEffects.None;
        }

        button.Classes.Remove("drop-valid");
        button.Classes.Remove("drop-invalid");
        button.Classes.Add(e.DragEffects == DragDropEffects.None ? "drop-invalid" : "drop-valid");

        e.Handled = true;
    }

    public static void OnSlotDragLeave(UserControl owner, object? sender, DragEventArgs e)
    {
        if (sender is Button button)
        {
            button.Classes.Remove("drop-valid");
            button.Classes.Remove("drop-invalid");
        }
    }

    public static async void OnSlotDrop(UserControl owner, object? sender, DragEventArgs e)
    {
        if (sender is not Button button || button.Tag is not PartySlotData destSlot || owner.DataContext is not PartyViewerViewModel vm)
            return;

        button.Classes.Remove("drop-valid");
        button.Classes.Remove("drop-invalid");

        var verbatim = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        if (SlotDragTransfer.IsEditorPayload(e.DataTransfer, vm.SessionId))
        {
            if (verbatim)
                vm.SetSlotVerbatimCommand.Execute(destSlot);
            else
                vm.SetSlotCommand.Execute(destSlot);
            e.Handled = true;
            return;
        }

        var data = SlotDragTransfer.TryGet(e.DataTransfer, vm.SessionId);
        if (data != null)
        {
            vm.RequestSlotDrop(data, destSlot, clone: verbatim, verbatim: verbatim);
            e.Handled = true;
            return;
        }

        if (SlotDragTransfer.HasCustomPayload(e.DataTransfer))
        {
            // Ignore stale or invalid in-app payloads, including payloads that also carry a file.
            e.Handled = true;
            return;
        }

        var files = e.DataTransfer.TryGetFiles();
        if (files is not { Length: > 0 })
            return;

        e.Handled = true;
        var paths = files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
        if (paths.Count == 0)
            return;

        await vm.HandleFileDropAsync(paths, destSlot.Slot);
    }

    public static void OnSlotClicked(UserControl owner, object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: PartySlotData slot } || owner.DataContext is not PartyViewerViewModel vm)
            return;

        // Normal click = Select. Modifier clicks were handled during tunneling.
        vm.SelectSlotByClickCommand.Execute(slot);
    }

    public static void OnSlotDoubleTapped(UserControl owner, object? sender, TappedEventArgs e)
    {
        if (sender is Button { Tag: PartySlotData slot } && owner.DataContext is PartyViewerViewModel vm)
        {
            vm.SelectSlotByClickCommand.Execute(slot);
            vm.ActivateSlotCommand.Execute(null);
        }
    }

    private static Button? FindSlotButton(Visual? source)
    {
        for (var visual = source; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is Button button)
                return button;
        }

        return null;
    }
}

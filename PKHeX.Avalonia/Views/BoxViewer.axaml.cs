using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using PKHeX.Avalonia.Services;
using PKHeX.Presentation.Models;
using PKHeX.Presentation.ViewModels;

namespace PKHeX.Avalonia.Views;

public partial class BoxViewer : UserControl
{
    public BoxViewer()
    {
        InitializeComponent();

        // Button handles PointerPressed internally before normal handlers see it. Listen during the
        // tunnel phase so modifier actions run before Button consumes the press and raises Click.
        AddHandler(InputElement.PointerPressedEvent, OnSlotPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);

        // Focus the control when it becomes visible for keyboard navigation
        AttachedToVisualTree += (_, _) => Focus();
    }

    private Point _dragStartPoint;
    // Avalonia 12 starts every platform drag from the press that began the gesture (Wayland needs
    // its input serial, macOS its position), so the press is kept until the move threshold is met.
    private PointerPressedEventArgs? _dragTrigger;
    private bool _isDragging;

    private void OnSlotPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _dragTrigger = null;
        var button = FindSlotButton(e.Source as Visual);
        if (button?.Tag is not SlotData slot || DataContext is not BoxViewerViewModel vm)
            return;
        
        _dragStartPoint = e.GetPosition(this);
        _dragTrigger = e;

        // Only handle left-click for modifier actions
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
        // Normal click without modifiers - let Click event handle it for selection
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

    private async void OnSlotPointerMoved(object? sender, PointerEventArgs e)
    {
        if (sender is not Button button || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        var currentPoint = e.GetPosition(this);
        var delta = currentPoint - _dragStartPoint;
        if (Math.Abs(delta.X) < 5 && Math.Abs(delta.Y) < 5)
            return;

        if (_isDragging || _dragTrigger is not { } trigger || button.Tag is not SlotData slot || slot.IsEmpty || DataContext is not BoxViewerViewModel vm)
            return;

        _isDragging = true;
        button.Classes.Add("drag-source");
        try
        {
            // No await between here and DoDragDropAsync: on macOS, yielding the pointer-moved
            // frame means AppKit's [NSApp currentEvent] is no longer the live mouse-down event
            // and the native drag session fails to start. Payload preparation must be synchronous.
            var pk = vm.GetSlotPKM(slot.Slot);
            var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;
            var data = SlotDragTransfer.Create(vm.CreateDragData(slot.Slot), pk, storageProvider);

            await DragDrop.DoDragDropAsync(trigger, data, DragDropEffects.Move | DragDropEffects.Copy);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning($"Box slot drag failed: {ex.Message}");
        }
        finally
        {
            _isDragging = false;
            _dragTrigger = null;
            button.Classes.Remove("drag-source");
        }
    }

    private void OnSlotDragOver(object? sender, DragEventArgs e)
    {
        if (sender is not Button button || button.Tag is not SlotData destSlot || DataContext is not BoxViewerViewModel vm)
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
            // A different save session may fall through to the exported Pokémon file, which the
            // destination then validates and converts through the regular file-import pipeline.
            e.DragEffects = SlotDragTransfer.HasCrossSessionEntityFile(e.DataTransfer, vm.SessionId)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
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

    private void OnSlotDragLeave(object? sender, DragEventArgs e)
    {
        if (sender is Button button)
        {
            button.Classes.Remove("drop-valid");
            button.Classes.Remove("drop-invalid");
        }
    }

    private async void OnSlotDrop(object? sender, DragEventArgs e)
    {
        if (sender is not Button button || button.Tag is not SlotData destSlot || DataContext is not BoxViewerViewModel vm)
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

        if (SlotDragTransfer.HasCustomPayload(e.DataTransfer)
            && !SlotDragTransfer.HasCrossSessionEntityFile(e.DataTransfer, vm.SessionId))
        {
            // Ignore stale/invalid in-app payloads unless they carry one exported entity file
            // from another save session (handled below as a normal import).
            e.Handled = true;
            return;
        }

        // OS file(s) dropped from Finder/Explorer/desktop.
        var files = e.DataTransfer.TryGetFiles();
        if (files is not { Length: > 0 })
            return;

        e.Handled = true;
        var paths = files.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
        if (paths.Count == 0)
            return;

        await vm.HandleFileDropAsync(paths, destSlot.Slot);
    }

    private void OnSlotClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SlotData slot } || DataContext is not BoxViewerViewModel vm)
            return;
        
        // Normal click = Select (modifier clicks are handled by PointerPressed)
        vm.SelectSlotByClickCommand.Execute(slot);
    }

    private void OnSlotDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Button { Tag: SlotData slot } && DataContext is BoxViewerViewModel vm)
        {
            // Select the slot first
            vm.SelectSlotByClickCommand.Execute(slot);
            // Then activate it
            vm.ActivateSlotCommand.Execute(null);
        }
    }
}

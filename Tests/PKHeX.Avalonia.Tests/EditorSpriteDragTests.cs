using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Moq;
using PKHeX.Application.Abstractions;
using PKHeX.Avalonia.Services;
using PKHeX.Avalonia.Tests.Fixtures;
using PKHeX.Avalonia.Tests.Harness;
using PKHeX.Avalonia.Views;
using PKHeX.Core;
using PKHeX.Infrastructure;
using PKHeX.Presentation.Models;
using PKHeX.Presentation.ViewModels;

namespace PKHeX.Avalonia.Tests;

/// <summary>
/// Issue #529: dragging the Pokémon editor sprite onto a box or party slot sets that slot from
/// the editor, the same as Shift+Click, and only for the save session the viewer shows.
/// </summary>
public class EditorSpriteDragTests
{
    [Fact]
    public void EditorPayloadMatchesOnlyItsOwnSession()
    {
        var session = Guid.NewGuid();
        var transfer = SlotDragTransfer.CreateEditor(session, null, null);

        Assert.True(SlotDragTransfer.IsEditorPayload(transfer, session));
        Assert.False(SlotDragTransfer.IsEditorPayload(transfer, Guid.NewGuid()));
        Assert.True(SlotDragTransfer.HasEditorPayload(transfer));
        Assert.True(SlotDragTransfer.HasCustomPayload(transfer));
        Assert.Null(SlotDragTransfer.TryGet(transfer));
        Assert.False(SlotDragTransfer.HasCrossSessionEntityFile(transfer, Guid.NewGuid()));
    }

    [Fact]
    public void EmptySessionNeverMatches()
    {
        var transfer = SlotDragTransfer.CreateEditor(Guid.Empty, null, null);

        Assert.False(SlotDragTransfer.IsEditorPayload(transfer, Guid.Empty));
    }

    [Fact]
    public void SlotPayloadIsNotAnEditorPayload()
    {
        var session = Guid.NewGuid();
        var transfer = SlotDragTransfer.Create(new SlotDragData(SlotLocation.FromBox(0, 1), session));

        Assert.False(SlotDragTransfer.HasEditorPayload(transfer));
        Assert.False(SlotDragTransfer.IsEditorPayload(transfer, session));
    }

    [AvaloniaFact]
    public void DroppingEditorSpriteOnBoxSlotRequestsSet()
    {
        using var app = new HeadlessAppFixture();
        var save = new SAV6XY();
        var service = new SlotService();
        var vm = new BoxViewerViewModel(save, Mock.Of<ISpriteRenderer>(), service);
        var view = new BoxViewer { DataContext = vm };
        var window = new Window { Content = view, Width = 520, Height = 480 };
        try
        {
            window.Show(); Pump(window);
            var requests = new List<SlotLocation>();
            service.SetRequested += (location, _) => requests.Add(location);
            var button = view.GetVisualDescendants().OfType<Button>().First(b => b.Tag is SlotData { Slot: 3 });

            var stale = SlotDragTransfer.CreateEditor(Guid.NewGuid(), null, null);
            var staleOver = new DragEventArgs(DragDrop.DragOverEvent, stale, button, default, KeyModifiers.None);
            button.RaiseEvent(staleOver);
            Assert.Equal(DragDropEffects.None, staleOver.DragEffects);
            button.RaiseEvent(new DragEventArgs(DragDrop.DropEvent, stale, button, default, KeyModifiers.None));
            Assert.Empty(requests);

            var transfer = SlotDragTransfer.CreateEditor(vm.SessionId, null, null);
            var over = new DragEventArgs(DragDrop.DragOverEvent, transfer, button, default, KeyModifiers.None);
            button.RaiseEvent(over);
            Assert.True(over.Handled);
            Assert.Equal(DragDropEffects.Copy, over.DragEffects);

            button.RaiseEvent(new DragEventArgs(DragDrop.DropEvent, transfer, button, default, KeyModifiers.None));
            var request = Assert.Single(requests);
            Assert.Equal(SlotLocation.FromBox(vm.CurrentBox, 3), request);
        }
        finally
        {
            window.Content = null;
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void DroppingHgssEditorSpriteWithOnlyNatureEditedPersistsNature(bool shiny)
    {
        using var app = new HeadlessAppFixture();
        app.LoadSave(Path.Combine(SaveFileFixture.FindSaveFilesPath()!, "gen4_heartgold.sav"));
        var save = Assert.IsType<SAV4HGSS>(app.Save);
        var editor = Assert.IsType<PokemonEditorViewModel>(app.ViewModel.CurrentPokemonEditor);
        var pk = new PK4 { Species = (ushort)Species.Eevee, Version = GameVersion.HG, Gender = 0, PID = 0x12345679 };
        pk.RefreshAbility(1);
        if (shiny)
            pk.SetShiny();
        pk.RefreshChecksum();
        editor.LoadPKM(pk);
        var target = pk.Nature == Nature.Adamant ? Nature.Jolly : Nature.Adamant;
        editor.Nature = (int)target;

        var viewer = Assert.IsType<BoxViewerViewModel>(app.ViewModel.BoxViewer);
        var box = app.Window.GetVisualDescendants().OfType<BoxViewer>().First(v => v.DataContext == viewer);
        var button = box.GetVisualDescendants().OfType<Button>().First(b => b.Tag is SlotData { Slot: 3 });
        var transfer = SlotDragTransfer.CreateEditor(viewer.SessionId, null, null);
        button.RaiseEvent(new DragEventArgs(DragDrop.DropEvent, transfer, button, default, KeyModifiers.None));

        var reloaded = new SAV4HGSS(save.Write().ToArray()).GetBoxSlotAtIndex(viewer.CurrentBox, 3);
        Assert.Equal(target, reloaded.Nature);
        Assert.Equal(pk.Gender, reloaded.Gender);
        Assert.Equal(pk.AbilityNumber, reloaded.AbilityNumber);
        Assert.Equal(pk.Ability, reloaded.Ability);
        Assert.Equal(shiny, reloaded.IsShiny);
    }

    [AvaloniaFact]
    public void DroppingEditorSpriteOnPartySlotRequestsSet()
    {
        using var app = new HeadlessAppFixture();
        var save = new SAV6XY();
        save.SetPartySlotAtIndex(new PK6 { Species = 25 }, 0);
        var service = new SlotService();
        var vm = new PartyViewerViewModel(save, Mock.Of<ISpriteRenderer>(), service);
        var view = new PartyViewer { DataContext = vm };
        var window = new Window { Content = view, Width = 520, Height = 480 };
        try
        {
            window.Show(); Pump(window);
            var requests = new List<SlotLocation>();
            service.SetRequested += (location, _) => requests.Add(location);
            var button = view.GetVisualDescendants().OfType<Button>().First(b => b.Tag is PartySlotData { Slot: 0 });

            var transfer = SlotDragTransfer.CreateEditor(vm.SessionId, null, null);
            var over = new DragEventArgs(DragDrop.DragOverEvent, transfer, button, default, KeyModifiers.None);
            button.RaiseEvent(over);
            Assert.Equal(DragDropEffects.Copy, over.DragEffects);

            button.RaiseEvent(new DragEventArgs(DragDrop.DropEvent, transfer, button, default, KeyModifiers.None));
            var request = Assert.Single(requests);
            Assert.Equal(SlotLocation.FromParty(0), request);
        }
        finally
        {
            window.Content = null;
            window.Close();
        }
    }

    private static void Pump(Window window)
    { Dispatcher.UIThread.RunJobs(); window.UpdateLayout(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); }
}

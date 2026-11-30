using PKHeX.Avalonia.Tests.Harness;
using PKHeX.Core;
using PKHeX.Presentation.ViewModels;

namespace PKHeX.Avalonia.Tests;

/// <summary>
/// Black/White's Entralink missions-completed counter and the Entrée Forest Delete All action.
/// Both stage on the editor's clone and reach the save only on Save.
/// </summary>
public class EntralinkExtrasTests
{
    private const int Pikachu = (int)Species.Pikachu;

    private static T LoadFixture<T>(string fixture) where T : SAV5
    {
        var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../savefiles", fixture));
        return Assert.IsType<T>(FileUtil.GetSupportedFile(path));
    }

    private static SAV5BW LoadBlack() => LoadFixture<SAV5BW>("gen5_black.sav");

    private static IEnumerable<int> ForestSpecies(EntralinkEditorViewModel vm) =>
        vm.Areas.SelectMany(a => a.Slots).Select(slot => slot.Species);

    [Fact]
    public void BlackWhite_MissionsComplete_RoundTripsOnSave()
    {
        var sav = new SAV5BW();
        sav.Entralink.MissionsComplete = 7;
        var vm = new EntralinkEditorViewModel(sav);

        Assert.True(vm.IsBW);
        Assert.Equal(7, vm.MissionsComplete);

        vm.MissionsComplete = 42;
        Assert.Equal(7, sav.Entralink.MissionsComplete); // staged only
        vm.SaveCommand.Execute(null);

        Assert.Equal(42, sav.Entralink.MissionsComplete);
    }

    [Fact]
    public void OpenAndSave_WithoutEdits_LeavesABlackSaveByteIdentical()
    {
        var sav = LoadBlack();
        var originalBytes = sav.Data.ToArray();
        var edited = sav.State.Edited;

        var vm = new EntralinkEditorViewModel(sav, dialogService: new RecordingDialogService());
        Assert.True(vm.IsBW);
        Assert.False(vm.IsB2W2);
        vm.SaveCommand.Execute(null);

        Assert.Equal(originalBytes, sav.Data.ToArray());
        Assert.Equal(edited, sav.State.Edited);
    }

    [Fact]
    public void Black2White2_HidesTheMissionsField_AndNeverWritesIt()
    {
        var sav = LoadFixture<SAV5B2W2>("gen5_white2.sav");
        var originalBytes = sav.Data.ToArray();
        var edited = sav.State.Edited;

        var vm = new EntralinkEditorViewModel(sav);
        Assert.False(vm.IsBW); // the view binds the missions row's IsVisible to IsBW
        Assert.True(vm.IsB2W2);
        Assert.Equal(0, vm.MissionsComplete);

        vm.MissionsComplete = 42;
        vm.SaveCommand.Execute(null);

        Assert.Equal(originalBytes, sav.Data.ToArray());
        Assert.Equal(edited, sav.State.Edited);
    }

    [Fact]
    public void DeleteAllSlots_IsUnavailableWithoutADialogService()
    {
        var vm = new EntralinkEditorViewModel(LoadBlack());
        Assert.False(vm.DeleteAllSlotsCommand.CanExecute(null));
    }

    [Fact]
    public async Task DeleteAllSlots_ConfirmDeclined_ChangesNothing()
    {
        var sav = LoadBlack();
        var originalBytes = sav.Data.ToArray();
        var dialogs = new RecordingDialogService { ConfirmResult = false };
        var vm = new EntralinkEditorViewModel(sav, dialogService: dialogs);
        vm.SelectedEntreeSlot!.Species = Pikachu;
        var before = ForestSpecies(vm).ToArray();

        await vm.DeleteAllSlotsCommand.ExecuteAsync(null);

        Assert.Single(dialogs.Confirmations);
        Assert.Equal(before, ForestSpecies(vm).ToArray());
        Assert.Equal(Pikachu, vm.SelectedEntreeSlot!.Species);
        Assert.False(vm.UndoRandomizeForestCommand.CanExecute(null));
        Assert.Equal(originalBytes, sav.Data.ToArray());
    }

    [Fact]
    public async Task DeleteAllSlots_CanBeUndoneBeforeSave()
    {
        var sav = LoadBlack();
        var originalBytes = sav.Data.ToArray();
        var dialogs = new RecordingDialogService { ConfirmResult = true };
        var vm = new EntralinkEditorViewModel(sav, dialogService: dialogs);
        vm.SelectedEntreeSlot!.Species = Pikachu;
        var before = ForestSpecies(vm).ToArray();

        await vm.DeleteAllSlotsCommand.ExecuteAsync(null);
        Assert.Single(dialogs.Confirmations);
        Assert.All(ForestSpecies(vm), species => Assert.Equal(0, species));
        Assert.True(vm.UndoRandomizeForestCommand.CanExecute(null));

        vm.UndoRandomizeForestCommand.Execute(null);
        Assert.Equal(before, ForestSpecies(vm).ToArray());
        Assert.Equal(Pikachu, vm.SelectedEntreeSlot!.Species);
        Assert.False(vm.UndoRandomizeForestCommand.CanExecute(null));
        Assert.Equal(originalBytes, sav.Data.ToArray()); // staged only
    }

    [Fact]
    public async Task Undo_AfterRandomizeThenDeleteAll_RestoresTheRandomizedForest()
    {
        var dialogs = new RecordingDialogService { ConfirmResult = true };
        var vm = new EntralinkEditorViewModel(LoadBlack(), dialogService: dialogs, random: new Random(17));

        await vm.RandomizeForestCommand.ExecuteAsync(null);
        var randomized = ForestSpecies(vm).ToArray();
        Assert.Contains(randomized, species => species != 0);

        await vm.DeleteAllSlotsCommand.ExecuteAsync(null);
        Assert.All(ForestSpecies(vm), species => Assert.Equal(0, species));

        // Undo steps back over the last bulk action only.
        vm.UndoRandomizeForestCommand.Execute(null);
        Assert.Equal(randomized, ForestSpecies(vm).ToArray());
        Assert.False(vm.UndoRandomizeForestCommand.CanExecute(null));
    }

    [Fact]
    public async Task DeleteAllSlots_ThenCancel_LeavesTheSaveByteIdentical()
    {
        var sav = LoadBlack();
        var originalBytes = sav.Data.ToArray();
        var edited = sav.State.Edited;
        var vm = new EntralinkEditorViewModel(sav, dialogService: new RecordingDialogService { ConfirmResult = true });
        vm.SelectedEntreeSlot!.Species = Pikachu;

        await vm.DeleteAllSlotsCommand.ExecuteAsync(null);
        vm.CancelCommand.Execute(null);

        Assert.Equal(originalBytes, sav.Data.ToArray());
        Assert.Equal(edited, sav.State.Edited);
    }

    [Fact]
    public async Task DeleteAllSlots_EmptiesTheForestOnSave()
    {
        var sav = LoadBlack();
        var dialogs = new RecordingDialogService { ConfirmResult = true };
        var seed = new EntralinkEditorViewModel(sav, dialogService: dialogs);
        seed.SelectedEntreeSlot!.Species = Pikachu;
        seed.SaveCommand.Execute(null);
        Assert.Contains(ForestSpecies(new EntralinkEditorViewModel(sav)), species => species == Pikachu);

        var vm = new EntralinkEditorViewModel(sav, dialogService: dialogs);
        await vm.DeleteAllSlotsCommand.ExecuteAsync(null);
        vm.SaveCommand.Execute(null);

        Assert.True(sav.State.Edited);
        var reloaded = new SAV5BW(sav.Write().ToArray());
        var forest = reloaded.EntreeForest;
        forest.StartAccess();
        Assert.All(forest.Slots, slot => Assert.Equal(0, slot.Species));
        forest.EndAccess();
    }
}

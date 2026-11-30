using Moq;
using PKHeX.Core;
using PKHeX.Presentation.ViewModels;

namespace PKHeX.Avalonia.Tests;

/// <summary>
/// Gen 6 Hall of Fame editing: edits land in a clone, Save copies them to the save, Cancel discards
/// them, and Delete Entry shifts later entries down like the game.
/// </summary>
public class HallOfFame6EditorTests
{
    private static SAV6XY CreateSaveWithEntries(params ushort[] firstSpeciesPerEntry)
    {
        var sav = new SAV6XY();
        var fame = sav.HallOfFame;
        for (int i = 0; i < firstSpeciesPerEntry.Length; i++)
        {
            var index = new HallFame6Index(fame.GetEntry(i)[^HallFame6Index.SIZE..]);
            index.ClearIndex = (uint)(i + 1);
            index.Year = 14;
            index.Month = 10;
            index.Day = 12;
            index.HasData = true;

            var member = new HallFame6Entity(fame.GetEntity(i, 0), sav.Language);
            member.Species = firstSpeciesPerEntry[i];
            member.Level = 50;
        }
        return sav;
    }

    private static HallOfFameEditorViewModel CreateViewModel(SaveFile sav)
        => new(sav, Mock.Of<ISpriteRenderer>());

    private static HallFame6Entity ReadMember(SAV6XY sav, int entry, int member)
        => new(sav.HallOfFame.GetEntity(entry, member), sav.Language);

    [Fact]
    public void LoadsEntriesWithDataAndTheirMembers()
    {
        var sav = CreateSaveWithEntries((ushort)Species.Chespin, (ushort)Species.Froakie);
        var vm = CreateViewModel(sav);

        Assert.Equal(2, vm.Entries.Count);
        var entry = Assert.Single(vm.Entries, e => e.Index == 0);
        Assert.Equal(1, entry.ClearNumber);
        Assert.Equal(new DateTime(2014, 10, 12), entry.Date?.Date);
        var member = Assert.Single(entry.Members);
        Assert.Equal((int)Species.Chespin, member.Species);
        Assert.Equal(50, member.Level);
    }

    [Fact]
    public void Save_WritesMemberAndEntryEditsToTheSave()
    {
        var sav = CreateSaveWithEntries((ushort)Species.Chespin);
        var vm = CreateViewModel(sav);
        var entry = vm.Entries[0];
        var member = entry.Members[0];

        member.Level = 64;
        member.IsShiny = true;
        member.Move1 = (int)Move.Tackle;
        member.EncryptionConstant = "12345678";
        entry.ClearNumber = 7;
        vm.SaveCommand.Execute(null);

        var written = ReadMember(sav, 0, 0);
        Assert.Equal(64u, written.Level);
        Assert.True(written.IsShiny);
        Assert.Equal((ushort)Move.Tackle, written.Move1);
        Assert.Equal(0x12345678u, written.EncryptionConstant);
        Assert.Equal(7u, new HallFame6Index(sav.HallOfFame.GetEntry(0)[^HallFame6Index.SIZE..]).ClearIndex);
    }

    [Fact]
    public void Cancel_LeavesTheSaveUnchanged()
    {
        var sav = CreateSaveWithEntries((ushort)Species.Chespin);
        var vm = CreateViewModel(sav);

        vm.Entries[0].Members[0].Level = 99;
        vm.CancelCommand.Execute(null);

        Assert.Equal(50u, ReadMember(sav, 0, 0).Level);
    }

    [Fact]
    public void DeleteEntry_ShiftsLaterEntriesDown()
    {
        var sav = CreateSaveWithEntries((ushort)Species.Chespin, (ushort)Species.Froakie, (ushort)Species.Fennekin);
        var vm = CreateViewModel(sav);

        vm.SelectedEntry = vm.Entries[1];
        vm.DeleteEntryCommand.Execute(null);

        Assert.Equal(2, vm.Entries.Count);
        Assert.Equal((int)Species.Chespin, vm.Entries[0].Members[0].Species);
        Assert.Equal(1, vm.Entries[1].Index);
        Assert.Equal((int)Species.Fennekin, vm.Entries[1].Members[0].Species);
    }

    [Fact]
    public void DeleteEntry_IsUnavailableForTheFirstClearEntry()
    {
        var sav = CreateSaveWithEntries((ushort)Species.Chespin, (ushort)Species.Froakie);
        var vm = CreateViewModel(sav);

        vm.SelectedEntry = vm.Entries[0];
        Assert.False(vm.DeleteEntryCommand.CanExecute(null));
        vm.DeleteEntryCommand.Execute(null);

        Assert.Equal(2, vm.Entries.Count);
        Assert.Equal((int)Species.Chespin, vm.Entries[0].Members[0].Species);

        vm.SelectedEntry = vm.Entries[1];
        Assert.True(vm.DeleteEntryCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(0u, 16383u)]
    [InlineData(127u, 12000u)]
    public void OpenAndSave_PreservesStoredOutOfRangeValues(uint level, uint clearNumber)
    {
        var sav = CreateSaveWithEntries((ushort)Species.Chespin);
        new HallFame6Entity(sav.HallOfFame.GetEntity(0, 0), sav.Language).Level = level;
        new HallFame6Index(sav.HallOfFame.GetEntry(0)[^HallFame6Index.SIZE..]).ClearIndex = clearNumber;
        var before = sav.Data.ToArray();

        var vm = CreateViewModel(sav);
        var entry = vm.Entries[0];
        var member = entry.Members[0];

        // The bound controls span the whole stored field, so they have nothing to coerce.
        Assert.Equal((int)level, member.Level);
        Assert.Equal((int)clearNumber, entry.ClearNumber);
        Assert.InRange(member.Level, 0, member.MaxLevel);
        Assert.InRange(entry.ClearNumber, 0, entry.MaxClearNumber);
        vm.SelectedEntry = entry;
        entry.SelectedMember = member;
        vm.SaveCommand.Execute(null);

        Assert.Equal(before, sav.Data.ToArray());
    }

    [Fact]
    public void Save_WithoutEdits_LeavesTheSaveUntouchedAndUnedited()
    {
        var sav = CreateSaveWithEntries((ushort)Species.Chespin, (ushort)Species.Froakie);
        var before = sav.Data.ToArray();
        var edited = sav.State.Edited;

        var vm = CreateViewModel(sav);
        vm.SaveCommand.Execute(null);

        Assert.Equal(before, sav.Data.ToArray());
        Assert.Equal(edited, sav.State.Edited);
    }

    [Fact]
    public void Save_AfterEditAndRevert_DoesNotMarkTheSaveEdited()
    {
        var sav = CreateSaveWithEntries((ushort)Species.Chespin);
        var before = sav.Data.ToArray();
        var edited = sav.State.Edited;

        var vm = CreateViewModel(sav);
        var member = vm.Entries[0].Members[0];
        member.Level = 64;
        member.Level = 50;
        vm.SaveCommand.Execute(null);

        Assert.Equal(before, sav.Data.ToArray());
        Assert.Equal(edited, sav.State.Edited);
    }
}

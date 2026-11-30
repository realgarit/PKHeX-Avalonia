using System.Buffers.Binary;
using PKHeX.Application.UseCases;
using PKHeX.Core;

namespace PKHeX.Avalonia.Tests;

/// <summary>
/// Let's Go stores its boxes as one packed list. A Pokémon placed after the end of the list must be
/// moved up and counted before the save is written, the same as WinForms' pre-export cleanup.
/// </summary>
public class CompactStorageUseCaseTests
{
    private static PB7 CreatePikachu() => new() { Species = (ushort)Species.Pikachu, CurrentLevel = 5 };

    [Fact]
    public void Execute_LetsGoEntityAfterGap_MovesItToListStartAndCountsIt()
    {
        var sav = new SAV7b();
        sav.SetBoxSlotAtIndex(CreatePikachu(), 1, 0); // box 2, slot 1: 25 empty slots before it

        Assert.True(new CompactStorageUseCase().Execute(sav));

        Assert.Equal((ushort)Species.Pikachu, sav.GetBoxSlotAtIndex(0, 0).Species);
        Assert.Equal(0, sav.GetBoxSlotAtIndex(1, 0).Species);
        Assert.Equal(1, sav.Blocks.Storage.Count);
    }

    [Fact]
    public void Execute_LetsGoListAlreadyPacked_ReportsNoMove()
    {
        var sav = new SAV7b();
        sav.SetBoxSlotAtIndex(CreatePikachu(), 0, 0);

        Assert.False(new CompactStorageUseCase().Execute(sav));
        Assert.Equal((ushort)Species.Pikachu, sav.GetBoxSlotAtIndex(0, 0).Species);
        Assert.Equal(1, sav.Blocks.Storage.Count);
    }

    [Fact]
    public void Execute_FormatWithoutStorageCleanup_DoesNothing()
    {
        var sav = new SAV6XY();
        Assert.False(new CompactStorageUseCase().Execute(sav));
    }

    [Fact]
    public void Execute_LetsGoGapBeforePartyMember_RepointsThePartyPointer()
    {
        // Build a save whose first party pointer is list slot 3. The header is parsed when the save
        // is constructed, so the pointer is written to the block and the save is reloaded.
        var seed = LgpeTrainerWorkflowTests.CreateSave();
        for (int i = 0; i < 3; i++)
            seed.SetBoxSlotAtIndex(CreatePikachu(), i);
        seed.SetBoxSlotAtIndex(new PB7 { Species = (ushort)Species.Eevee, CurrentLevel = 7 }, 3);
        BinaryPrimitives.WriteUInt16LittleEndian(seed.Blocks.Storage.Data, 3);
        var sav = new SAV7b(seed.Write());
        Assert.True(sav.GetBoxSlotFlags(3).HasFlag(StorageSlotSource.Party1));
        Assert.Equal((ushort)Species.Eevee, sav.GetPartySlotAtIndex(0).Species);

        sav.SetBoxSlotAtIndex(sav.BlankPKM, 1); // a gap before the party member

        Assert.True(new CompactStorageUseCase().Execute(sav));

        // The party member moved up one list slot and its pointer followed it.
        Assert.True(sav.GetBoxSlotFlags(2).HasFlag(StorageSlotSource.Party1));
        Assert.False(sav.GetBoxSlotFlags(3).HasFlag(StorageSlotSource.Party1));
        Assert.Equal((ushort)Species.Eevee, sav.GetBoxSlotAtIndex(2).Species);
        var member = sav.GetPartySlotAtIndex(0);
        Assert.Equal((ushort)Species.Eevee, member.Species);
        Assert.Equal(7, member.CurrentLevel);
    }
}

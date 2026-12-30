using PKHeX.Core;

namespace PKHeX.Avalonia.Tests;

public sealed class BoxedStatsTests
{
    [Theory]
    [InlineData("gen1_red.sav")]
    [InlineData("gen2_crystal.sav")]
    [InlineData("gen3_firered.sav")]
    [InlineData("gen4_heartgold.sav")]
    [InlineData("gen5_black.sav")]
    [InlineData("gen6_x.main")]
    [InlineData("gen7_sun.main")]
    [InlineData("gen8_sword_ct_public.main")]
    [InlineData("gen9_scarlet.main")]
    public void LoadingBoxedPokemonShowsCalculatedStats(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(dir!.FullName, "Tests", "savefiles")))
            dir = dir.Parent;
        Assert.True(SaveUtil.TryGetSaveFile(Path.Combine(dir.FullName, "Tests", "savefiles", file), out var sav));
        var pk = Enumerable.Range(0, sav!.SlotCount).Select(i => sav.GetBoxSlotAtIndex(i)).First(p => p.Species != 0);
        var expected = pk.Clone();
        expected.ResetPartyStats();

        var vm = TestHelpers.CreateTestViewModel(sav.BlankPKM, sav).VM;
        var displayedHp = -1;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.Stat_HP))
                displayedHp = vm.Stat_HP;
        };
        vm.LoadPKM(pk);

        Assert.Equal(expected.Stat_HPMax, displayedHp);
        Assert.Equal(expected.Stat_SPE, vm.Stat_SPE);
    }

    [Fact]
    public void LoadingPartyPokemonKeepsStoredStatsAndStatus()
    {
        var pk = new PK4 { Species = (ushort)Species.Eevee, CurrentLevel = 20 };
        pk.ResetPartyStats();
        pk.Stat_HPCurrent = 1;
        pk.Status_Condition = 8;
        var vm = TestHelpers.CreateTestViewModel(new PK4(), new SAV4HGSS()).VM;
        vm.LoadPKM(pk);

        Assert.Equal(1, vm.StatHPCurrent);
        Assert.Equal(8, vm.StatusCondition);
    }
}

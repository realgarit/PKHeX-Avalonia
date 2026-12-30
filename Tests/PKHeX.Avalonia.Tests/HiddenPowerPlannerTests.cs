using PKHeX.Core;

namespace PKHeX.Avalonia.Tests;

public sealed class HiddenPowerPlannerTests
{
    [Fact]
    public void HeartGold_IvPlanPreservesNonPerfectSpeedAndProducesTargetType()
    {
        var pk = new PK4 { Species = (ushort)Species.Eevee, Version = GameVersion.HG };
        pk.SetIVs([31, 31, 31, 0, 31, 31]);
        var vm = TestHelpers.CreateTestViewModel(pk, new SAV4HGSS()).VM;
        vm.TargetHiddenPowerType = 0;

        Assert.True(vm.ApplyHiddenPowerCommand.CanExecute(null));
        vm.ApplyHiddenPowerCommand.Execute(null);

        var prepared = vm.PreparePKM();
        Assert.Equal(0, prepared.HPType);
        Assert.Equal(0, prepared.IV_SPE);
        Assert.Equal(0, vm.HpType);
    }

    [Fact]
    public void HeartGold_IncompatibleIvsAreNotChanged()
    {
        var pk = new PK4 { Species = (ushort)Species.Eevee, Version = GameVersion.HG };
        pk.SetIVs([30, 30, 30, 30, 30, 30]);
        var vm = TestHelpers.CreateTestViewModel(pk, new SAV4HGSS()).VM;
        vm.TargetHiddenPowerType = 15;

        Assert.True(vm.ShowsIncompatibleHiddenPower);
        Assert.False(vm.ApplyHiddenPowerCommand.CanExecute(null));
        vm.ApplyHiddenPowerCommand.Execute(null);
        Assert.Equal(0, vm.PreparePKM().HPType);
        Assert.Equal(180, vm.IVTotal);
    }

    [Theory]
    [InlineData(0xFFFF, 0, true)]
    [InlineData(0xAAAA, 15, false)]
    public void Crystal_DvPlanUsesGen2RulesAndPreservesShinyState(ushort dvs, int target, bool expected)
    {
        var pk = new PK2 { Species = (ushort)Species.Eevee, DV16 = dvs };
        var vm = TestHelpers.CreateTestViewModel(pk, new SAV2()).VM;
        vm.TargetHiddenPowerType = target;

        Assert.Equal(expected, vm.ApplyHiddenPowerCommand.CanExecute(null));
        vm.ApplyHiddenPowerCommand.Execute(null);

        var prepared = Assert.IsType<PK2>(vm.PreparePKM());
        Assert.Equal(expected ? target : pk.HPType, prepared.HPType);
        Assert.Equal(pk.IsShiny, prepared.IsShiny);
        Assert.Equal(pk.Gender, prepared.Gender);
    }
}

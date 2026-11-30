using System.IO;
using PKHeX.Core;

namespace PKHeX.Avalonia.Tests;

/// <summary>
/// Let's Go Pokémon (PB7) have no EVs; their stat bonus is the six 0-200 Awakening Values. The
/// editor must load and write AVs for them and leave the EV inputs out.
/// </summary>
public class AwakeningValuesEditorTests
{
    private static PB7 CreatePikachu()
    {
        var pk = new PB7 { Species = (ushort)Species.Pikachu, CurrentLevel = 50 };
        pk.AV_HP = 10;
        pk.AV_ATK = 20;
        pk.AV_DEF = 30;
        pk.AV_SPA = 40;
        pk.AV_SPD = 50;
        pk.AV_SPE = 60;
        return pk;
    }

    [Fact]
    public void LetsGoEntity_LoadsAwakeningValues()
    {
        var (vm, _, _) = TestHelpers.CreateTestViewModel(CreatePikachu(), new SAV7b());

        Assert.True(vm.HasAwakeningValues);
        Assert.Equal(AwakeningUtil.AwakeningMax, vm.MaxAV);
        Assert.Equal(new[] { 10, 20, 30, 40, 50, 60 }, new[] { vm.AvHP, vm.AvATK, vm.AvDEF, vm.AvSPA, vm.AvSPD, vm.AvSPE });
        Assert.Equal(210, vm.AVTotal);
    }

    [Fact]
    public void LetsGoEntity_EditedAwakeningValues_AreWrittenAndClamped()
    {
        var (vm, _, _) = TestHelpers.CreateTestViewModel(CreatePikachu(), new SAV7b());

        vm.AvHP = 200;
        vm.AvSPE = 999;
        var pk = (PB7)vm.PreparePKM();

        Assert.Equal(200, pk.AV_HP);
        Assert.Equal(AwakeningUtil.AwakeningMax, pk.AV_SPE);
        Assert.Equal(0, pk.EV_HP);
    }

    [Fact]
    public void LetsGoEntity_ClearAVs_ZeroesAllAwakeningValues()
    {
        var (vm, _, _) = TestHelpers.CreateTestViewModel(CreatePikachu(), new SAV7b());

        vm.ClearAVsCommand.Execute(null);
        var pk = (PB7)vm.PreparePKM();

        Assert.Equal(0, vm.AVTotal);
        Assert.Equal(0, pk.AV_HP + pk.AV_ATK + pk.AV_DEF + pk.AV_SPA + pk.AV_SPD + pk.AV_SPE);
    }

    [Fact]
    public void EvFormat_HasNoAwakeningValues()
    {
        var (vm, _, _) = TestHelpers.CreateTestViewModel(new PK7 { Species = (ushort)Species.Pikachu }, new SAV7SM());

        Assert.False(vm.HasAwakeningValues);
    }

    private static PB7 LoadLegalLapras()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "PKHeX.sln")))
            root = root.Parent;
        Assert.NotNull(root);
        var path = Path.Combine(root.FullName, "Tests", "PKHeX.Core.Tests", "Legality", "Legal",
            "Generation 7 Wild", "131 - Lapras - 967A2886F5BC.pb7");
        return new PB7(File.ReadAllBytes(path));
    }

    [Fact]
    public void LetsGoEntity_EditedAwakeningValue_KeepsStoredCpInStepAndTheFixtureLegal()
    {
        var source = LoadLegalLapras();
        Assert.True(new LegalityAnalysis(source).Valid);
        var (vm, _, _) = TestHelpers.CreateTestViewModel(source.Clone(), new SAV7b());

        var hpBefore = vm.Stat_HP;
        vm.AvHP = vm.AvHP == 0 ? 50 : 0;
        var pk = (PB7)vm.PreparePKM();

        Assert.NotEqual(source.AV_HP, pk.AV_HP);
        Assert.NotEqual(hpBefore, vm.Stat_HP);
        Assert.NotEqual(source.Stat_HPMax, pk.Stat_HPMax);
        Assert.NotEqual(source.Stat_CP, pk.Stat_CP);
        Assert.Equal(pk.CalcCP, pk.Stat_CP);
        var la = new LegalityAnalysis(pk);
        Assert.True(la.Valid, la.Report());
    }

    [Fact]
    public void LetsGoEntity_EditedAwakeningValue_ChangesTheHpStat()
    {
        var (vm, _, _) = TestHelpers.CreateTestViewModel(CreatePikachu(), new SAV7b());
        var before = vm.Stat_HP;

        vm.AvHP = 110;
        var pk = (PB7)vm.PreparePKM();

        Assert.Equal(before + 100, vm.Stat_HP);
        Assert.Equal(vm.Stat_HP, pk.Stat_HPMax);
    }

    [Fact]
    public void LetsGoEntity_StoredValueAboveTheLegalMaximum_SurvivesLoadAndNoOpPrepare()
    {
        var source = LoadLegalLapras();
        source.AV_ATK = 250;
        source.ResetPartyStats(); // the stored CP stays as it was; a no-op must not rewrite it
        source.RefreshChecksum();
        var storedCp = source.Stat_CP;
        Assert.NotEqual(source.CalcCP, storedCp);
        var expected = source.Data.ToArray();
        var (vm, _, _) = TestHelpers.CreateTestViewModel(source.Clone(), new SAV7b());

        Assert.Equal(250, vm.MaxAV);
        Assert.Equal(250, vm.AvATK);
        var pk = (PB7)vm.PreparePKM();

        Assert.Equal(250, pk.AV_ATK);
        Assert.Equal(storedCp, pk.Stat_CP);
        Assert.Equal(expected, pk.Data.ToArray());
    }

    [Fact]
    public void LetsGoEntity_WritesAreLimitedToTheWidenedMaximum()
    {
        var source = CreatePikachu();
        source.AV_ATK = 250;
        var (vm, _, _) = TestHelpers.CreateTestViewModel(source, new SAV7b());

        vm.AvHP = 999;
        var pk = (PB7)vm.PreparePKM();

        Assert.Equal(250, pk.AV_HP);
        Assert.Equal(250, pk.AV_ATK);
    }

    [Fact]
    public void HaXMode_AllowsTheFullByteRange()
    {
        var (vm, _, _) = TestHelpers.CreateTestViewModel(CreatePikachu(), new SAV7b(), haXMode: true);

        Assert.Equal(byte.MaxValue, vm.MaxAV);
    }

    [Fact]
    public void LetsGoEntity_WithStoredEvs_KeepsClearEvsAvailableUntilTheyAreCleared()
    {
        var source = CreatePikachu();
        source.EV_HP = 4;
        var (vm, _, _) = TestHelpers.CreateTestViewModel(source, new SAV7b());
        Assert.True(vm.ShowClearEVs);

        vm.ClearEVsCommand.Execute(null);

        Assert.False(vm.ShowClearEVs);
        Assert.Equal(0, vm.PreparePKM().EV_HP);
    }

    [Fact]
    public void ClearEvs_IsHiddenForCleanLetsGoEntityAndShownForEvFormats()
    {
        var (letsGo, _, _) = TestHelpers.CreateTestViewModel(CreatePikachu(), new SAV7b());
        var (gen7, _, _) = TestHelpers.CreateTestViewModel(new PK7 { Species = (ushort)Species.Pikachu }, new SAV7SM());

        Assert.False(letsGo.ShowClearEVs);
        Assert.True(gen7.ShowClearEVs);
    }

    private static PK7 CreateGen7Pikachu() => new() { Species = (ushort)Species.Pikachu, CurrentLevel = 50, EV_HP = 252, EV_SPE = 252 };

    [Fact]
    public void LetsGoEditor_LoadingLetsGoThenGen7ThenLetsGo_KeepsValuesRight()
    {
        // A Let's Go editor adapts every loaded entity to PB7, so the PK7 arrives converted.
        var wide = CreatePikachu();
        wide.AV_ATK = 250;
        var (vm, _, _) = TestHelpers.CreateTestViewModel(wide, new SAV7b());
        Assert.Equal(250, vm.MaxAV);

        Assert.True(vm.LoadPKM(CreateGen7Pikachu()));
        Assert.True(vm.HasAwakeningValues);
        Assert.Equal(AwakeningUtil.AwakeningMax, vm.MaxAV);
        Assert.Equal(0, vm.AVTotal);
        Assert.Equal(vm.EVTotal > 0, vm.ShowClearEVs);
        var converted = Assert.IsType<PB7>(vm.PreparePKM());
        Assert.Equal(0, converted.AwakeningSum());
        Assert.Equal(vm.EVTotal, converted.EVTotal);

        Assert.True(vm.LoadPKM(CreatePikachu()));
        Assert.True(vm.HasAwakeningValues);
        Assert.False(vm.ShowClearEVs);
        Assert.Equal(AwakeningUtil.AwakeningMax, vm.MaxAV);
        Assert.Equal(new[] { 10, 20, 30, 40, 50, 60 }, new[] { vm.AvHP, vm.AvATK, vm.AvDEF, vm.AvSPA, vm.AvSPD, vm.AvSPE });
        var prepared = Assert.IsType<PB7>(vm.PreparePKM());
        Assert.Equal(0, prepared.EVTotal);
        Assert.Equal(210, prepared.AwakeningSum());
    }

    [Fact]
    public void Gen7Editor_SwitchingFromLetsGoEntityToGen7Entity_DropsTheAwakeningState()
    {
        // The constructor takes the entity as it is; LoadPKM then adapts to the save's format.
        var wide = CreatePikachu();
        wide.AV_ATK = 250;
        var (vm, _, _) = TestHelpers.CreateTestViewModel(wide, new SAV7SM());
        Assert.True(vm.HasAwakeningValues);
        Assert.Equal(250, vm.MaxAV);

        Assert.True(vm.LoadPKM(CreateGen7Pikachu()));
        Assert.False(vm.HasAwakeningValues);
        Assert.True(vm.ShowClearEVs);
        Assert.Equal(AwakeningUtil.AwakeningMax, vm.MaxAV);
        Assert.Equal(0, vm.AVTotal);
        Assert.Equal(504, vm.EVTotal);

        // A PB7 has no transfer route to PK7: the load is refused and the PK7 stays as it was.
        Assert.False(vm.LoadPKM(CreatePikachu()));
        Assert.False(vm.HasAwakeningValues);
        Assert.Equal(0, vm.AVTotal);
        var prepared = Assert.IsType<PK7>(vm.PreparePKM());
        Assert.Equal(252, prepared.EV_HP);
        Assert.Equal(252, prepared.EV_SPE);
    }
}

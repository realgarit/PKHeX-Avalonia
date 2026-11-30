using PKHeX.Core;
using PKHeX.Presentation.ViewModels;

namespace PKHeX.Avalonia.Tests;

/// <summary>
/// Super Training fields beyond bags, regular stages and record times: distribution stages, the
/// counter, the tutorial tracker, and clearing one record.
/// </summary>
public class SuperTrainingExtrasTests
{
    [Fact]
    public void Distributions_LoadAndWriteThrough()
    {
        var sav = new SAV6XY();
        var vm = new SuperTrainingEditorViewModel(sav);

        Assert.Equal(SuperTrainDistributionViewModel.Count, vm.Distributions.Count);
        vm.Distributions[2].IsUnlocked = true;

        Assert.True(sav.SuperTrain.GetIsDistributionUnlocked(2));
    }

    [Fact]
    public void UnlockAll_RefreshesDistributions()
    {
        var vm = new SuperTrainingEditorViewModel(new SAV6AO());

        vm.UnlockAllCommand.Execute(null);

        Assert.All(vm.Distributions, d => Assert.True(d.IsUnlocked));
    }

    [Fact]
    public void CounterAndTutorial_AreClampedAndWritten()
    {
        var sav = new SAV6XY();
        var vm = new SuperTrainingEditorViewModel(sav);

        vm.Counter = 50;
        vm.TutorialIndex = 4;

        Assert.Equal(10, sav.SuperTrain.Counter);
        Assert.Equal(4u, sav.SuperTrain.TutorialIndex);
    }

    [Fact]
    public void ClearRecord1_ZeroesOnlyTheFirstRecord()
    {
        var sav = new SAV6XY();
        var block = sav.SuperTrain;
        block.SetTime1(0, 12.5f);
        block.SetTime2(0, 20f);
        block.GetHolder1(0).Species = (ushort)Species.Pikachu;
        var vm = new SuperTrainingEditorViewModel(sav);

        vm.Records[0].ClearRecord1Command.Execute(null);

        Assert.Equal(0f, block.GetTime1(0));
        Assert.Equal(0, block.GetHolder1(0).Species);
        Assert.Equal(20f, block.GetTime2(0));
        Assert.Equal(0f, vm.Records[0].Time1);
    }

    [Fact]
    public void Open_PreservesOutOfRangeCounterAndTutorialIndex()
    {
        var sav = new SAV6XY();
        // The Core Counter setter clamps to 10, so the out-of-range byte is planted directly.
        sav.SuperTrain.Data[7] = 200;
        sav.SuperTrain.TutorialIndex = 99;
        var before = sav.Data.ToArray();
        var edited = sav.State.Edited;

        var vm = new SuperTrainingEditorViewModel(sav);

        // Shown clamped, so the bound controls have nothing to coerce and write back.
        Assert.Equal(vm.CounterMaximum, vm.Counter);
        Assert.Equal(vm.TutorialIndexMaximum, vm.TutorialIndex);
        Assert.Equal(200, sav.SuperTrain.Data[7]);
        Assert.Equal(99u, sav.SuperTrain.TutorialIndex);
        Assert.Equal(before, sav.Data.ToArray());
        Assert.Equal(edited, sav.State.Edited);
    }

    [Fact]
    public void Counter_SetToTheStoredValue_DoesNotWriteOrMarkEdited()
    {
        var sav = new SAV6XY();
        var vm = new SuperTrainingEditorViewModel(sav);

        vm.Counter = 7;
        sav.SuperTrain.Counter = 4;
        sav.State.Edited = false;
        vm.Counter = 4;

        Assert.Equal(4, sav.SuperTrain.Counter);
        Assert.False(sav.State.Edited);
    }

    [Fact]
    public void NewControls_MarkTheSaveEditedOnlyWhenTheyWrite()
    {
        static SAV6XY Fresh()
        {
            var sav = new SAV6XY();
            sav.State.Edited = false;
            return sav;
        }

        var sav = Fresh();
        var vm = new SuperTrainingEditorViewModel(sav);
        Assert.False(sav.State.Edited);

        vm.Counter = 3;
        Assert.True(sav.State.Edited);

        sav = Fresh();
        new SuperTrainingEditorViewModel(sav).TutorialIndex = 2;
        Assert.True(sav.State.Edited);

        sav = Fresh();
        new SuperTrainingEditorViewModel(sav).Distributions[1].IsUnlocked = true;
        Assert.True(sav.State.Edited);

        sav = Fresh();
        new SuperTrainingEditorViewModel(sav).Records[0].ClearRecord2Command.Execute(null);
        Assert.True(sav.State.Edited);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using PKHeX.Core;
using Xunit;

namespace PKHeX.Avalonia.Tests;

/// <summary>Issue #577: moves the Pokémon can legally learn are listed before all other moves.</summary>
public sealed class PokemonEditorMoveOrderTests : IDisposable
{
    private readonly FilteredGameDataSource _original = GameInfo.FilteredSources;

    // The editor reads the move list of the loaded save from this process-wide source.
    public PokemonEditorMoveOrderTests() => GameInfo.FilteredSources = new FilteredGameDataSource(new SAV9SV(), GameInfo.Sources);

    public void Dispose() => GameInfo.FilteredSources = _original;

    private static PK9 CreatePikachu() => new()
    {
        Species = (ushort)Species.Pikachu,
        CurrentLevel = 50,
        Version = GameVersion.SL,
        Move1 = (ushort)Move.ThunderShock,
    };

    [Fact]
    public void LegalMovesComeFirstAndBothGroupsKeepTheSourceOrder()
    {
        var (vm, _, _) = TestHelpers.CreateTestViewModel(CreatePikachu(), new SAV9SV());

        var values = vm.MoveList.Select(z => z.Value).ToList();
        var thunderbolt = values.IndexOf((int)Move.Thunderbolt);
        var hydroPump = values.IndexOf((int)Move.HydroPump);
        Assert.True(thunderbolt >= 0 && hydroPump >= 0);
        Assert.True(thunderbolt < hydroPump, "A learnable move must be listed before a move the species cannot learn.");

        // The empty entry stays on top, and the list is a reordering of the source: nothing is lost or repeated.
        Assert.Equal(0, values[0]);
        var source = GameInfo.FilteredSources.Moves;
        Assert.Equal(source.Count, values.Count);
        Assert.Equal(source.Select(z => z.Value).Order(), values.Order());

        // Each group keeps the relative (alphabetical) order of the source list.
        var sourceIndex = source.Select((z, i) => (z.Value, i)).ToDictionary(z => z.Value, z => z.i);
        var boundary = values.IndexOf((int)Move.HydroPump);
        var firstUnlearnable = Enumerable.Range(1, values.Count - 2)
            .First(i => sourceIndex[values[i + 1]] < sourceIndex[values[i]]) + 1;
        Assert.True(firstUnlearnable <= boundary);
        AssertAscending(values.Skip(1).Take(firstUnlearnable - 1).Select(v => sourceIndex[v]));
        AssertAscending(values.Skip(firstUnlearnable).Select(v => sourceIndex[v]));
    }

    [Fact]
    public void ChangingTheSpeciesReordersTheList()
    {
        var (vm, _, _) = TestHelpers.CreateTestViewModel(CreatePikachu(), new SAV9SV());
        var before = vm.MoveList;

        vm.Species = (int)Species.Quaxly;

        var values = vm.MoveList.Select(z => z.Value).ToList();
        Assert.NotSame(before, vm.MoveList);
        Assert.True(values.IndexOf((int)Move.HydroPump) < values.IndexOf((int)Move.Thunderbolt));
    }

    [Fact]
    public void ReorderingKeepsTheSelectedMovesAndThePreparedBytes()
    {
        var pk = CreatePikachu();
        var (vm, _, _) = TestHelpers.CreateTestViewModel(pk, new SAV9SV());
        var prepared = vm.PreparePKM().Data.ToArray();
        var list = vm.MoveList;

        // An edit that does not touch the legality inputs must not replace the list instance,
        // so the open pickers keep their items.
        vm.Nickname = vm.Nickname;
        Assert.Same(list, vm.MoveList);

        // A move edit can match another encounter and so change the learnable set. The list may
        // then be replaced, but the selected moves and the prepared entity must not change.
        vm.Move2 = (int)Move.Thunderbolt;
        vm.Move2 = 0;

        Assert.Equal((int)Move.ThunderShock, vm.Move1);
        Assert.Equal(prepared, vm.PreparePKM().Data.ToArray());
    }

    [Fact]
    public void LanguageRefreshKeepsLegalMovesFirst()
    {
        var (vm, _, _) = TestHelpers.CreateTestViewModel(CreatePikachu(), new SAV9SV());

        vm.RefreshLanguage();

        var values = vm.MoveList.Select(z => z.Value).ToList();
        Assert.True(values.IndexOf((int)Move.Thunderbolt) < values.IndexOf((int)Move.HydroPump));
    }

    private static void AssertAscending(IEnumerable<int> indexes)
    {
        var previous = -1;
        foreach (var index in indexes)
        {
            Assert.True(index > previous);
            previous = index;
        }
    }
}

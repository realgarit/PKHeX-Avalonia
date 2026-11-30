
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;
using PKHeX.Presentation.Localization;

namespace PKHeX.Presentation.ViewModels;

public partial class PokemonEditorViewModel
{
    public string SpriteAccessibleName => $"{Title}: {PKHeX.Presentation.Models.SpriteStateDescription.Describe(_pk, default)}";
    public bool ShowLegalityStatus => Species != 0 && !IsHaXMode;
    [ObservableProperty]
    private bool _isLegal;

    [ObservableProperty]
    private string _legalityReport = string.Empty;

    private void Validate()
    {
        var pk = PreparePKM();
        var la = new LegalityAnalysis(pk, _sav.Personal);
        IsLegal = _haXMode || la.Valid;
        LegalityReport = la.Report();
        UpdateMoveOrder(la);
        Sprite = _spriteRenderer.GetSprite(pk);
        OnPropertyChanged(nameof(SpriteAccessibleName));
    }

    private readonly LegalMoveInfo _legalMoves = new();
    private IReadOnlyList<ComboItem> _moveSource = [];
    private IReadOnlyList<ComboItem>? _moveOrderSource;

    /// <summary>Sets the unordered move list. The next validation orders it again.</summary>
    private void SetMoveSource(IReadOnlyList<ComboItem> moves)
    {
        MoveList = _moveSource = moves;
        _moveOrderSource = null;
    }

    /// <summary>
    /// Lists the moves the current Pokémon can legally learn before all other moves, like the original PKHeX.
    /// Both groups keep the order of the source list. The list is replaced only when the order changes.
    /// </summary>
    private void UpdateMoveOrder(LegalityAnalysis la)
    {
        var learnsetChanged = _legalMoves.ReloadMoves(la);
        if (!learnsetChanged && ReferenceEquals(_moveOrderSource, _moveSource))
            return;
        _moveOrderSource = _moveSource;

        var ordered = new List<ComboItem>(_moveSource.Count);
        var others = new List<ComboItem>(_moveSource.Count);
        foreach (var item in _moveSource)
        {
            // The empty entry stays first so a move slot can always be cleared from the top of the list.
            if (item.Value == 0)
                ordered.Insert(0, item);
            else if (item.Value is > 0 and <= (int)Move.MAX_COUNT && _legalMoves.CanLearn((ushort)item.Value))
                ordered.Add(item);
            else
                others.Add(item);
        }
        ordered.AddRange(others);
        if (!ordered.SequenceEqual(MoveList))
            MoveList = ordered;
    }

    [RelayCommand]
    private async Task ShowLegalityAsync()
    {
        Validate();
        await _windowService.ShowDialogAsync(new LegalityViewModel(LegalityReport), LocalizedStrings.Instance["PokemonEditor_LegalityAnalysisTitle"]);
    }
}

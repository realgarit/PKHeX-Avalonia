using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Presentation.Models;
using PKHeX.Presentation.Localization;
using PKHeX.Core;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace PKHeX.Presentation.ViewModels;

public partial class PartyViewerViewModel : ViewModelBase, ISlotPreviewSource
{
    private readonly SaveFile _sav;
    private readonly ISpriteRenderer _spriteRenderer;
    private readonly ISlotService? _slotService;
    private readonly Guid _sessionId;
    private readonly IWindowService? _windowService;
    private readonly IDialogService? _dialogService;
    private readonly Func<int> _getCurrentBox;
    private readonly bool _haXMode;

    [ObservableProperty]
    private int _selectedIndex;

    [ObservableProperty]
    private ObservableCollection<PartySlotData> _slots = [];

    /// <summary>
    /// The slot under the current keyboard/selection cursor, used to drive
    /// keyboard-only Ctrl+C/Ctrl+V/Delete slot operations (no mouse required).
    /// </summary>
    public PartySlotData? SelectedSlot => SelectedIndex >= 0 && SelectedIndex < Slots.Count ? Slots[SelectedIndex] : null;

    public event Action<int>? SlotActivated;
    public event Action<int>? ViewSlotRequested;
    public event Action<int>? SetSlotRequested;
    public event Action<int>? DeleteSlotRequested;
    public bool CanMoveToBox => _sav.HasBox;
    public bool HasParty => _sav.HasParty;
    /// <summary>
    /// The immutable save-session identity captured when this viewer was created. A viewer from a
    /// previous save must keep its original token so its detached drag payloads cannot become valid
    /// again after the shared slot service starts a new session.
    /// </summary>
    public Guid SessionId => _sessionId;

    /// <inheritdoc />
    public AppSettings.SlotHoverSettings HoverSettings { get; init; } = new();

    /// <inheritdoc />
    public SlotPreviewViewModel? GetSlotPreview(SlotLocation location)
    {
        if (!location.IsParty || location.Slot < 0 || location.Slot >= _sav.PartyCount)
            return null;
        PKM pk;
        try { pk = _sav.GetPartySlotAtIndex(location.Slot); }
        catch { return null; }
        return SlotPreviewViewModel.Create(pk, _sav, StorageSlotType.Party, _spriteRenderer, _haXMode, HoverSettings.ShowEncounter);
    }

    public PartyViewerViewModel(SaveFile sav, ISpriteRenderer spriteRenderer, ISlotService? slotService = null, IDialogService? dialogService = null, bool haXMode = false, Func<int>? getCurrentBox = null, IWindowService? windowService = null)
    {
        _sav = sav;
        _spriteRenderer = spriteRenderer;
        _slotService = slotService;
        var sessionId = slotService?.SessionId ?? Guid.Empty;
        _sessionId = sessionId == Guid.Empty ? Guid.NewGuid() : sessionId;
        _windowService = windowService;
        _dialogService = dialogService;
        _getCurrentBox = getCurrentBox ?? (() => 0);
        _haXMode = haXMode;
        LoadParty();
    }

    private bool IsSessionCurrent() => _slotService is null
        || (_sessionId != Guid.Empty && _slotService.IsCurrentSession(_sessionId));

    partial void OnSelectedIndexChanged(int value)
    {
        for (int i = 0; i < Slots.Count; i++)
            Slots[i].IsSelected = i == value;
        OnPropertyChanged(nameof(SelectedSlot));
    }

    private void LoadParty()
    {
        var previousIndex = SelectedIndex;
        Slots.Clear();
        
        var partyCount = _sav.PartyCount;
        
        for (int i = 0; i < 6; i++)
        {
            // LGPE stores party in a PokeList structure inside boxes.
            // On blank saves GetPartySlotAtIndex throws if the list is empty.
            PKM pk;
            try { pk = _sav.GetPartySlotAtIndex(i); }
            catch { pk = _sav.BlankPKM; }
            var isEmpty = pk.Species == 0 || i >= partyCount;
            var state = isEmpty ? default : PKHeX.Application.Models.SpriteSlotState.Create(pk, _sav, StorageSlotType.Party, (StorageSlotSource)((int)StorageSlotSource.Party1 << i), _haXMode);
            
            Slots.Add(new PartySlotData
            {
                Slot = i,
                Species = pk.Species,
                Sprite = isEmpty ? _spriteRenderer.GetEmptySlot() : _spriteRenderer.GetSlotSprite(pk, state),
                SemanticSummary = isEmpty ? string.Empty : SpriteStateDescription.Describe(pk, state),
                IsEmpty = isEmpty,
                IsShiny = !isEmpty && pk.IsShiny,
                Nickname = isEmpty ? string.Empty : pk.Nickname,
                SpeciesName = isEmpty ? string.Empty : StringResourceLookup.Species(pk.Species),
                Level = pk.CurrentLevel,
                Gender = (byte)pk.Gender,
                HeldItem = (ushort)pk.HeldItem,
                HeldItemName = StringResourceLookup.HeldItem(pk),
                IsEgg = pk.IsEgg,
                CurrentHp = (ushort)pk.Stat_HPCurrent,
                MaxHp = (ushort)pk.Stat_HPMax,
                ShowdownSummary = isEmpty ? string.Empty : new ShowdownSet(pk).Text,
                IsLegal = !state.Illegal,
                IsSelected = false
            });
        }
        
        // Restore selection position (clamped to valid range)
        SelectedIndex = Math.Clamp(previousIndex, 0, Slots.Count - 1);
        OnSelectedIndexChanged(SelectedIndex);
    }

    [RelayCommand]
    private void SelectSlotByClick(PartySlotData? slot)
    {
        if (slot is null)
            return;

        SelectedIndex = slot.Slot;
    }

    [RelayCommand]
    private void ActivateSlot()
    {
        if (!IsSessionCurrent() || SelectedIndex < 0 || SelectedIndex >= Slots.Count)
            return;

        var slot = Slots[SelectedIndex];
        SlotActivated?.Invoke(slot.Slot);
    }

    [RelayCommand]
    private void MoveSelection(string direction)
    {
        if (Slots.Count == 0) return;

        int newIndex = direction switch
        {
            "Up" => SelectedIndex > 0 ? SelectedIndex - 1 : SelectedIndex,
            "Down" => SelectedIndex < Slots.Count - 1 ? SelectedIndex + 1 : SelectedIndex,
            _ => SelectedIndex
        };

        SelectedIndex = newIndex;
    }

    public void RefreshParty() => LoadParty();

    /// <summary>Opens (or focuses) this Party viewer as a modeless workspace.</summary>
    [RelayCommand]
    private void OpenDetachedTool()
    {
        if (!IsSessionCurrent() || _windowService is null)
            return;
        IsDetachedWindowOpen = true;
        _windowService.ShowTool(this, LocalizedStrings.Instance["Tab_Party"], () => IsDetachedWindowOpen = false);
    }

    /// <summary>
    /// True while this Party viewer is also shown in its modeless window. The embedded and detached
    /// views share this ViewModel, so the view swaps its pop-out action for a dock-back action.
    /// </summary>
    [ObservableProperty] private bool _isDetachedWindowOpen;

    /// <summary>Raised when the detached Party window asks to return to the main window.</summary>
    public event Action? ReturnToMainWindowRequested;

    /// <summary>Dock-back: closes the Party window and asks the main window to show the Party view.</summary>
    [RelayCommand]
    private void ReturnToMainWindow()
    {
        _windowService?.CloseTool(this);
        IsDetachedWindowOpen = false;
        if (IsSessionCurrent())
            ReturnToMainWindowRequested?.Invoke();
    }
    
    [RelayCommand]
    private void ViewSlot(PartySlotData? slot)
    {
        if (slot is null || slot.IsEmpty || !IsSessionCurrent())
            return;
        
        if (_slotService is not null)
            _slotService.RequestView(_sessionId, SlotLocation.FromParty(slot.Slot));
        else
            ViewSlotRequested?.Invoke(slot.Slot);
    }
    
    [RelayCommand]
    private void SetSlot(PartySlotData? slot)
    {
        if (slot is null || !IsSessionCurrent())
            return;
        
        if (_slotService is not null)
            _slotService.RequestSet(_sessionId, SlotLocation.FromParty(slot.Slot));
        else
            SetSlotRequested?.Invoke(slot.Slot);
    }
    
    [RelayCommand]
    private void SetSlotVerbatim(PartySlotData? slot)
    {
        if (slot is not null && IsSessionCurrent())
            _slotService?.RequestSet(_sessionId, slot.Location, verbatim: true);
    }

    [RelayCommand]
    private void DeleteSlot(PartySlotData? slot)
    {
        if (slot is null || slot.IsEmpty || !IsSessionCurrent())
            return;
        
        if (_slotService is not null)
            _slotService.RequestDelete(_sessionId, SlotLocation.FromParty(slot.Slot));
        else
            DeleteSlotRequested?.Invoke(slot.Slot);
    }

    /// <summary>
    /// Moves a Party Pokémon into the first empty slot in the currently displayed Box. This is
    /// the inverse of the Box viewer's cross-tab move action.
    /// </summary>
    [RelayCommand]
    private async Task MoveToBox(PartySlotData? slot)
    {
        if (slot is null || slot.IsEmpty || _slotService is null || !_sav.HasBox || _sav.BoxCount <= 0 || !IsSessionCurrent())
            return;

        var currentBox = Math.Clamp(_getCurrentBox(), 0, _sav.BoxCount - 1);
        var destination = -1;
        for (var i = 0; i < _sav.BoxSlotCount; i++)
        {
            if (_sav.GetBoxSlotAtIndex(currentBox, i).Species == 0)
            {
                destination = i;
                break;
            }
        }

        if (destination < 0)
        {
            if (_dialogService is not null)
                await _dialogService.ShowErrorAsync(
                    LocalizedStrings.Instance["Slot_NoEmptyBoxTitle"],
                    LocalizedStrings.Instance["Slot_NoEmptyBoxMessage"]);
            return;
        }

        _slotService.RequestMove(_sessionId, SlotLocation.FromParty(slot.Slot), SlotLocation.FromBox(currentBox, destination), clone: false);
    }

    /// <summary>
    /// Gets the PKM at the specified slot.
    /// </summary>
    public PKM GetSlotPKM(int slot) => _sav.GetPartySlotAtIndex(slot);

    /// <summary>Creates a session-bound payload for a slot in the current party.</summary>
    public SlotDragData CreateDragData(int slot) => new(SlotLocation.FromParty(slot), SessionId);

    /// <summary>
    /// Sets the PKM at the specified party slot and refreshes the display.
    /// </summary>
    public void SetSlotPKM(int slot, PKM pk)
    {
        if (!IsSessionCurrent())
            return;

        _sav.SetPartySlotAtIndex(pk, slot);
        _sav.State.Edited = true;
        RefreshParty();
    }

    [RelayCommand]
    private void RequestMove((SlotDragData data, PartySlotData dest, bool clone) param)
        => RequestSlotDrop(param.data, param.dest, param.clone, verbatim: false);

    public void RequestSlotDrop(SlotDragData data, PartySlotData dest, bool clone, bool verbatim)
    {
        if (_slotService is null || !IsSessionCurrent() || data.SessionId != SessionId)
            return;

        _slotService.RequestMove(data.SessionId, data.Source, dest.Location, clone, verbatim);
    }

    /// <summary>Raised when a dropped OS file turns out to be a save file, so the host can open it.</summary>
    public event Action<string>? SaveFileDropRequested;

    /// <summary>
    /// Handles one or more OS files dropped onto a party slot. A single file replaces the target
    /// slot (subject to format compatibility); multiple files are placed into the party's next
    /// empty slots in order. Reuses the same detection/conversion pipeline as folder import.
    /// </summary>
    public async Task HandleFileDropAsync(IReadOnlyList<string> paths, int targetSlot)
    {
        if (paths.Count == 0 || !IsSessionCurrent())
            return;

        if (paths.Count == 1)
        {
            var result = new ImportEntityFileUseCase().Execute(_sav, paths[0]);
            switch (result.Kind)
            {
                case EntityFileDropKind.SaveFile:
                    if (IsSessionCurrent())
                        SaveFileDropRequested?.Invoke(paths[0]);
                    return;
                case EntityFileDropKind.Entity:
                    if (_slotService is not null)
                        await _slotService.RequestReplaceAsync(_sessionId, SlotLocation.FromParty(targetSlot), result.Entity!);
                    else
                        SetSlotPKM(targetSlot, result.Entity!);
                    return;
                default:
                    if (_dialogService is not null)
                        await _dialogService.ShowErrorAsync(LocalizedStrings.Instance["PartyViewer_ImportFailedTitle"], result.Message ?? LocalizedStrings.Instance["PartyViewer_FileCouldNotBeImported"]);
                    return;
            }
        }

        var candidates = new List<PKM>();
        foreach (var path in paths)
        {
            var result = new ImportEntityFileUseCase().Execute(_sav, path);
            if (result.Kind == EntityFileDropKind.Entity)
                candidates.Add(result.Entity!);
        }

        var placed = 0;
        var slot = 0;
        foreach (var pk in candidates)
        {
            if (!IsSessionCurrent())
                break;

            while (slot < Slots.Count && !Slots[slot].IsEmpty)
                slot++;
            if (slot >= Slots.Count)
                break;

            SetSlotPKM(slot, pk);
            placed++;
            slot++;
        }

        if (_dialogService is not null)
        {
            var message = LocalizedStrings.Instance.Format("PartyViewer_PlacedPokemonIntoParty", placed, paths.Count);
            var skipped = paths.Count - placed;
            if (skipped > 0)
                message += "\n" + LocalizedStrings.Instance.Format("PartyViewer_FilesSkipped", skipped);
            await _dialogService.ShowInformationAsync(LocalizedStrings.Instance["PartyViewer_ImportFilesTitle"], message);
        }
    }
}

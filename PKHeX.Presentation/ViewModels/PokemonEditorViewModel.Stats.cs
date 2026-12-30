
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;

namespace PKHeX.Presentation.ViewModels;

public partial class PokemonEditorViewModel
{
    // Group 2: Health & Status
    [ObservableProperty]
    private int _statHPCurrent;

    [ObservableProperty]
    private int _statHPMax;

    // PKHaX exposes the six stored battle stats directly. These values are kept separate from
    // the normal calculated-stat properties so the standard editor remains read-only.
    [ObservableProperty] private int _haXStatHP;
    [ObservableProperty] private int _haXStatATK;
    [ObservableProperty] private int _haXStatDEF;
    [ObservableProperty] private int _haXStatSPA;
    [ObservableProperty] private int _haXStatSPD;
    [ObservableProperty] private int _haXStatSPE;

    [ObservableProperty]
    private int _statAlignment;

    [ObservableProperty]
    private int _hpType;

    public bool ShowHiddenPowerPlanner => _pk.Context is EntityContext.Gen2 or EntityContext.Gen3
        or EntityContext.Gen4 or EntityContext.Gen5 or EntityContext.Gen6 or EntityContext.Gen7;
    public IReadOnlyList<ComboItem> HiddenPowerTypes => GameInfo.Strings.HiddenPowerTypes.ToArray()
        .Select((name, index) => new ComboItem(name, index)).ToArray();
    public string CurrentHiddenPowerType => GameInfo.Strings.HiddenPowerTypes[HpType];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanApplyHiddenPower), nameof(ShowsIncompatibleHiddenPower))]
    [NotifyCanExecuteChangedFor(nameof(ApplyHiddenPowerCommand))]
    private int _targetHiddenPowerType = -1;

    public bool CanApplyHiddenPower => TryPlanHiddenPower(stackalloc int[6]);
    public bool ShowsIncompatibleHiddenPower => ShowHiddenPowerPlanner
        && !HiddenPower.IsInvalidType(TargetHiddenPowerType) && !CanApplyHiddenPower;

    private bool TryPlanHiddenPower(Span<int> result)
    {
        if (!ShowHiddenPowerPlanner || HiddenPower.IsInvalidType(TargetHiddenPowerType))
            return false;

        Span<int> current = [IvHP, IvATK, IvDEF, IvSPE, IvSPA, IvSPD];
        foreach (var iv in current)
        {
            if ((uint)iv > _pk.MaxIV)
                return false;
        }

        if (_pk is GBPKM gb)
        {
            var candidate = (GBPKM)gb.Clone();
            candidate.HPType = TargetHiddenPowerType;
            if (candidate.IsShiny != gb.IsShiny || candidate.Gender != gb.Gender || candidate.Form != gb.Form)
                return false;
            candidate.GetIVs(result);
            return true;
        }

        // Only lower perfect IVs; retain values set deliberately (for example, 0 Speed).
        var bestChanges = 7;
        Span<int> candidateIvs = stackalloc int[6];
        for (var mask = 0; mask < 64; mask++)
        {
            var changes = System.Numerics.BitOperations.PopCount((uint)mask);
            if (changes >= bestChanges)
                continue;
            current.CopyTo(candidateIvs);
            var possible = true;
            for (var i = 0; i < candidateIvs.Length; i++)
            {
                if ((mask & (1 << i)) == 0)
                    continue;
                if (candidateIvs[i] != 31)
                {
                    possible = false;
                    break;
                }
                candidateIvs[i] = 30;
            }
            if (!possible || HiddenPower.GetType(candidateIvs) != TargetHiddenPowerType)
                continue;
            candidateIvs.CopyTo(result);
            bestChanges = changes;
        }
        return bestChanges < 7;
    }

    [RelayCommand(CanExecute = nameof(CanApplyHiddenPower))]
    private void ApplyHiddenPower()
    {
        Span<int> ivs = stackalloc int[6];
        if (!TryPlanHiddenPower(ivs))
            return;

        _isLoading = true;
        try
        {
            IvHP = ivs[0];
            IvATK = ivs[1];
            IvDEF = ivs[2];
            IvSPE = ivs[3];
            IvSPA = ivs[4];
            IvSPD = ivs[5];
        }
        finally { _isLoading = false; }
        RecalculateStats();
        Validate();
        RefreshHiddenPowerPlanner();
        foreach (var name in StatValuePropertyNames)
            OnPropertyChanged(name);
    }

    private static readonly string[] StatValuePropertyNames =
        [nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE)];

    private void RefreshHiddenPowerPlanner()
    {
        HpType = _pk.HPType;
        OnPropertyChanged(nameof(CurrentHiddenPowerType));
        OnPropertyChanged(nameof(CanApplyHiddenPower));
        OnPropertyChanged(nameof(ShowsIncompatibleHiddenPower));
        ApplyHiddenPowerCommand.NotifyCanExecuteChanged();
    }

    // IVs
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(IVTotal), nameof(CharacteristicText))]
    private int _ivHP;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(IVTotal), nameof(CharacteristicText))]
    private int _ivATK;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(IVTotal), nameof(CharacteristicText))]
    private int _ivDEF;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(IVTotal), nameof(CharacteristicText))]
    private int _ivSPA;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(IVTotal), nameof(CharacteristicText))]
    private int _ivSPD;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(IVTotal), nameof(CharacteristicText))]
    private int _ivSPE;

    // EVs
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(EVTotal), nameof(ShowClearEVs))]
    private int _evHP;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(EVTotal), nameof(ShowClearEVs))]
    private int _evATK;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(EVTotal), nameof(ShowClearEVs))]
    private int _evDEF;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(EVTotal), nameof(ShowClearEVs))]
    private int _evSPA;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(EVTotal), nameof(ShowClearEVs))]
    private int _evSPD;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(EVTotal), nameof(ShowClearEVs))]
    private int _evSPE;

    // Awakening Values: Let's Go (PB7) has no EVs; its stat bonus comes from 0-200 AVs instead.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(AVTotal))]
    private int _avHP;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(AVTotal))]
    private int _avATK;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(AVTotal))]
    private int _avDEF;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(AVTotal))]
    private int _avSPA;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(AVTotal))]
    private int _avSPD;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Stat_HP), nameof(Stat_ATK), nameof(Stat_DEF), nameof(Stat_SPA), nameof(Stat_SPD), nameof(Stat_SPE), nameof(AVTotal))]
    private int _avSPE;

    // Hyper Training
    [ObservableProperty]
    private bool _hyperTrainedHP;

    [ObservableProperty]
    private bool _hyperTrainedATK;

    [ObservableProperty]
    private bool _hyperTrainedDEF;

    [ObservableProperty]
    private bool _hyperTrainedSPA;

    [ObservableProperty]
    private bool _hyperTrainedSPD;

    [ObservableProperty]
    private bool _hyperTrainedSPE;

    // Computed Stats — RecalculateStats() is called in the OnChanged hooks before
    // PropertyChanged fires, so _pk is already up-to-date by the time these are read.
    public int Stat_HP => _pk.Stat_HPMax;
    public int Stat_ATK => _pk.Stat_ATK;
    public int Stat_DEF => _pk.Stat_DEF;
    public int Stat_SPA => _pk.Stat_SPA;
    public int Stat_SPD => _pk.Stat_SPD;
    public int Stat_SPE => _pk.Stat_SPE;

    // Base Stats
    public int Base_HP => _pk.PersonalInfo.HP;
    public int Base_ATK => _pk.PersonalInfo.ATK;
    public int Base_DEF => _pk.PersonalInfo.DEF;
    public int Base_SPA => _pk.PersonalInfo.SPA;
    public int Base_SPD => _pk.PersonalInfo.SPD;
    public int Base_SPE => _pk.PersonalInfo.SPE;

    public int IVTotal => IvHP + IvATK + IvDEF + IvSPA + IvSPD + IvSPE;
    public int MaxEV => _pk.MaxEV;
    public int EVTotal => EvHP + EvATK + EvDEF + EvSPA + EvSPE + (_pk is GBPKM ? 0 : EvSPD);

    /// <summary>
    /// Let's Go (<see cref="IAwakened"/>) replaces the EV column with Awakening Values. Its EVs must
    /// stay 0 to be legal, so the EV inputs are hidden rather than shown next to the AVs.
    /// </summary>
    public bool HasAwakeningValues => _pk is IAwakened;
    /// <summary>Legal maximum is 200; HaX or an already-stored larger value widens it so loading never clamps data.</summary>
    public int MaxAV => IsHaXMode ? byte.MaxValue : Math.Max(AwakeningUtil.AwakeningMax, _loadedAwakeningMaximum);
    private byte _loadedAwakeningMaximum;
    /// <summary>
    /// The EV column is hidden for Awakening Value formats, but stored EVs make such a Pokémon
    /// illegal. Clear EVs stays available while any are stored, so the Pokémon can be repaired.
    /// </summary>
    public bool ShowClearEVs => !HasAwakeningValues || EVTotal > 0;
    public int AVTotal => AvHP + AvATK + AvDEF + AvSPA + AvSPD + AvSPE;

    public bool HasCharacteristic => _pk.Characteristic >= 0 && _pk.Characteristic < GameInfo.Strings.characteristics.Length;
    public string CharacteristicText => HasCharacteristic ? GameInfo.Strings.characteristics[_pk.Characteristic] : string.Empty;

    /// <summary>
    /// Gen7+ formats store Hyper Training flags per stat; <see cref="IHyperTrain"/> gates access.
    /// </summary>
    public bool HasHyperTraining => _pk is IHyperTrain;

    /// <summary>
    /// Hyper Training requires the current level to be at or above the format's minimum.
    /// </summary>
    public bool CanHyperTrain => _pk is IHyperTrain t && t.IsHyperTrainingAvailable() && _pk.Context.IsHyperTrainingAvailable(_pk.CurrentLevel);

    /// <summary>
    /// Gen8+ formats store the displayed-stat alignment independently of <see cref="PKM.Nature"/>.
    /// </summary>
    public bool ShowStatAlignment => _pk.Format >= 8;

    private void ApplyHaXStats()
    {
        _pk.Stat_HPMax = Math.Clamp(HaXStatHP, 0, ushort.MaxValue);
        _pk.Stat_ATK = Math.Clamp(HaXStatATK, 0, ushort.MaxValue);
        _pk.Stat_DEF = Math.Clamp(HaXStatDEF, 0, ushort.MaxValue);
        _pk.Stat_SPA = Math.Clamp(HaXStatSPA, 0, ushort.MaxValue);
        _pk.Stat_SPD = Math.Clamp(HaXStatSPD, 0, ushort.MaxValue);
        _pk.Stat_SPE = Math.Clamp(HaXStatSPE, 0, ushort.MaxValue);
    }

    private void RecalculateStats()
    {
        if (_isLoading) return; // Don't overwrite _pk during loading

        _pk.Stat_Level = (byte)Level;
        _pk.IV_HP = IvHP;
        _pk.IV_ATK = IvATK;
        _pk.IV_DEF = IvDEF;
        _pk.IV_SPA = IvSPA;
        _pk.IV_SPD = IvSPD;
        _pk.IV_SPE = IvSPE;
        _pk.EV_HP = EvHP;
        _pk.EV_ATK = EvATK;
        _pk.EV_DEF = EvDEF;
        _pk.EV_SPA = EvSPA;
        _pk.EV_SPD = EvSPD;
        _pk.EV_SPE = EvSPE;
        if (_pk is IAwakened awakened)
        {
            awakened.AV_HP = ClampAwakening(AvHP);
            awakened.AV_ATK = ClampAwakening(AvATK);
            awakened.AV_DEF = ClampAwakening(AvDEF);
            awakened.AV_SPA = ClampAwakening(AvSPA);
            awakened.AV_SPD = ClampAwakening(AvSPD);
            awakened.AV_SPE = ClampAwakening(AvSPE);
        }
        if (_pk is IHyperTrain ht)
        {
            ht.HT_HP = HyperTrainedHP;
            ht.HT_ATK = HyperTrainedATK;
            ht.HT_DEF = HyperTrainedDEF;
            ht.HT_SPA = HyperTrainedSPA;
            ht.HT_SPD = HyperTrainedSPD;
            ht.HT_SPE = HyperTrainedSPE;
        }
        if (_haXMode)
        {
            ApplyHaXStats();
            return;
        }

        _pk.ResetPartyStats();
        // Let's Go stores its CP; it depends on level, IVs, nature and AVs, so keep it in step.
        if (_pk is PB7 pb)
            pb.ResetCP();
    }

    [RelayCommand]
    private void SetMaxIVs()
    {
        IvHP = 31;
        IvATK = 31;
        IvDEF = 31;
        IvSPA = 31;
        IvSPD = 31;
        IvSPE = 31;
    }

    [RelayCommand]
    private void ClearEVs()
    {
        EvHP = 0;
        EvATK = 0;
        EvDEF = 0;
        EvSPA = 0;
        EvSPD = 0;
        EvSPE = 0;
    }

    [RelayCommand]
    private void ClearAVs()
    {
        AvHP = 0;
        AvATK = 0;
        AvDEF = 0;
        AvSPA = 0;
        AvSPD = 0;
        AvSPE = 0;
    }

    // Writes are limited to the current input maximum, which never falls below a loaded value.
    private byte ClampAwakening(int value) => (byte)Math.Clamp(value, 0, MaxAV);

    // Stat Alignment changes the displayed stats (gen8+ stores it independently of Nature).
    partial void OnStatAlignmentChanged(int value) { if (!_isLoading) { _pk.StatAlignment = (Nature)value; RecalculateStats(); Validate(); } }

    partial void OnHaXStatHPChanged(int value) { if (!_isLoading && _haXMode) { ApplyHaXStats(); OnPropertyChanged(nameof(Stat_HP)); Validate(); } }
    partial void OnHaXStatATKChanged(int value) { if (!_isLoading && _haXMode) { ApplyHaXStats(); OnPropertyChanged(nameof(Stat_ATK)); Validate(); } }
    partial void OnHaXStatDEFChanged(int value) { if (!_isLoading && _haXMode) { ApplyHaXStats(); OnPropertyChanged(nameof(Stat_DEF)); Validate(); } }
    partial void OnHaXStatSPAChanged(int value) { if (!_isLoading && _haXMode) { ApplyHaXStats(); OnPropertyChanged(nameof(Stat_SPA)); Validate(); } }
    partial void OnHaXStatSPDChanged(int value) { if (!_isLoading && _haXMode) { ApplyHaXStats(); OnPropertyChanged(nameof(Stat_SPD)); Validate(); } }
    partial void OnHaXStatSPEChanged(int value) { if (!_isLoading && _haXMode) { ApplyHaXStats(); OnPropertyChanged(nameof(Stat_SPE)); Validate(); } }

    // Recalculate once per change, then let NotifyPropertyChangedFor push the new values to the UI.
    partial void OnIvHPChanged(int value) => OnIvChanged();
    partial void OnIvATKChanged(int value) => OnIvChanged();
    partial void OnIvDEFChanged(int value) => OnIvChanged();
    partial void OnIvSPAChanged(int value) => OnIvChanged();
    partial void OnIvSPDChanged(int value) => OnIvChanged();
    partial void OnIvSPEChanged(int value) => OnIvChanged();

    private void OnIvChanged()
    {
        if (_isLoading)
            return;
        RecalculateStats();
        Validate();
        if (ShowHiddenPowerPlanner)
            RefreshHiddenPowerPlanner();
    }
    partial void OnEvHPChanged(int value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnEvATKChanged(int value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnEvDEFChanged(int value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnEvSPAChanged(int value)
    {
        if (_isLoading) return;
        // Gen 1/2 store one Special effort value; both displayed stats must edit that value.
        if (_pk is GBPKM && EvSPD != value) { EvSPD = value; return; }
        RecalculateStats();
        Validate();
    }
    partial void OnEvSPDChanged(int value)
    {
        if (_isLoading) return;
        if (_pk is GBPKM && EvSPA != value) { EvSPA = value; return; }
        RecalculateStats();
        Validate();
    }
    partial void OnEvSPEChanged(int value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnAvHPChanged(int value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnAvATKChanged(int value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnAvDEFChanged(int value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnAvSPAChanged(int value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnAvSPDChanged(int value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnAvSPEChanged(int value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnHyperTrainedHPChanged(bool value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnHyperTrainedATKChanged(bool value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnHyperTrainedDEFChanged(bool value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnHyperTrainedSPAChanged(bool value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnHyperTrainedSPDChanged(bool value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
    partial void OnHyperTrainedSPEChanged(bool value) { if (!_isLoading) { RecalculateStats(); Validate(); } }
}

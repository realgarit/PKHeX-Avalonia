using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PKHeX.Core;
using PKHeX.Presentation.Localization;

namespace PKHeX.Presentation.ViewModels;

public partial class SettingsViewModel
{
    public ObservableCollection<VirtualConsoleTrainerRow> BankTrainers { get; } = [];
    [ObservableProperty] private int _virtualConsoleSourceGen1;
    [ObservableProperty] private int _virtualConsoleSourceGen2;

    public IReadOnlyList<ComboItem> VirtualConsoleGamesGen1 { get; } = GameOptions(GameVersion.RD, GameVersion.GN, GameVersion.BU, GameVersion.YW);
    public IReadOnlyList<ComboItem> VirtualConsoleGamesGen2 { get; } = GameOptions(GameVersion.GD, GameVersion.SI, GameVersion.C);

    private static ComboItem[] GameOptions(params GameVersion[] games) =>
        games.Select(game => new ComboItem(GameInfo.Strings.gamelist[(int)game], (int)game)).ToArray();

    private void LoadVirtualConsoleSettings()
    {
        var converter = _settings.Converter;
        VirtualConsoleSourceGen1 = (int)converter.VirtualConsoleSourceGen1;
        VirtualConsoleSourceGen2 = (int)converter.VirtualConsoleSourceGen2;
        foreach (var trainer in converter.BankTrainers)
            BankTrainers.Add(CreateTrainerRow(trainer));
    }

    private void SaveVirtualConsoleSettings()
    {
        var converter = _settings.Converter;
        converter.VirtualConsoleSourceGen1 = (GameVersion)VirtualConsoleSourceGen1;
        converter.VirtualConsoleSourceGen2 = (GameVersion)VirtualConsoleSourceGen2;
        converter.BankTrainers = BankTrainers.Select(row => row.ToTrainer()).ToList();
    }

    [RelayCommand]
    private void AddBankTrainer() => BankTrainers.Add(CreateTrainerRow(new VirtualTrainer12 { Version = GameVersion.RD }));

    private VirtualConsoleTrainerRow CreateTrainerRow(VirtualTrainer12 source) =>
        new(source, [.. VirtualConsoleGamesGen1, .. VirtualConsoleGamesGen2], row => BankTrainers.Remove(row));
}

public sealed partial class VirtualConsoleTrainerRow : ObservableObject
{
    private readonly Action<VirtualConsoleTrainerRow> _remove;
    [ObservableProperty] private string _trainerName;
    [ObservableProperty] private int _version;
    [ObservableProperty] private int _language;
    [ObservableProperty] private ushort _trainerId;

    public IReadOnlyList<ComboItem> Games { get; }
    public IReadOnlyList<ComboItem> Languages { get; } =
        [new(LocalizedStrings.Instance["Settings_VCLanguageAuto"], 0), .. GameInfo.Sources.LanguageDataSource(4, EntityContext.Gen4)];

    internal VirtualConsoleTrainerRow(VirtualTrainer12 source, IReadOnlyList<ComboItem> games, Action<VirtualConsoleTrainerRow> remove)
    {
        _trainerName = source.OriginalTrainerName;
        _version = (int)source.Version;
        _language = source.Language;
        _trainerId = source.TID16;
        Games = games;
        _remove = remove;
    }

    internal VirtualTrainer12 ToTrainer() => new()
    {
        OriginalTrainerName = TrainerName ?? string.Empty,
        Version = (GameVersion)Version,
        Language = Language,
        TID16 = TrainerId,
    };

    [RelayCommand]
    private void Remove() => _remove(this);
}

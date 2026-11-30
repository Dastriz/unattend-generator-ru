using System.ComponentModel;
using System.Runtime.CompilerServices;
using UnattendGeneratorRu.Core;

namespace UnattendGeneratorRu.App;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private SettingsModel _settings;
    private string _status = "Готово";
    private bool _isBusy;

    public MainViewModel()
    {
        Catalog = new Catalog();
        KeyboardChoices = [new Choice("", "— нет —"), .. Catalog.Keyboards];
        Updates = new UpdateService();
        Xml = new UnattendXmlService(Catalog);
        _settings = new SettingsModel();
        SettingsInitializer.Apply(_settings, Catalog);
    }

    public Catalog Catalog { get; }

    public IReadOnlyList<Choice> KeyboardChoices { get; }

    public UpdateService Updates { get; }

    public UnattendXmlService Xml { get; }

    public SettingsModel Settings
    {
        get => _settings;
        set
        {
            _settings = value;
            OnPropertyChanged();
        }
    }

    public string VersionText => Updates.CurrentVersionText;

    public string UpstreamCommit => UpdateService.BundledUpstreamCommit[..12];

    public string Status
    {
        get => _status;
        set
        {
            _status = value;
            OnPropertyChanged();
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            _isBusy = value;
            OnPropertyChanged();
        }
    }

    public void Replace(SettingsModel model)
    {
        SettingsInitializer.Apply(model, Catalog);
        Settings = model;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

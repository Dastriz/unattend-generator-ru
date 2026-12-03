using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace UnattendGeneratorRu.Core;

/// <summary>
/// Плоская модель всех настроек. Хранится в JSON-снимке внутри XML,
/// поэтому импорт файлов, созданных приложением, восстанавливает всё точно.
/// Уведомления нужны только для режимов: от них зависит доступность полей.
/// </summary>
public sealed class SettingsModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    // Язык и регион
    private string _languageMode = "unattended";
    public string LanguageMode { get => _languageMode; set => Set(ref _languageMode, value); } // interactive | unattended
    public string ImageLanguageId { get; set; } = "ru-RU";
    public string UserLocaleId { get; set; } = "ru-RU";
    public string Keyboard1Id { get; set; } = "00000419";
    public string Keyboard2Id { get; set; } = "00000409";
    public string Keyboard3Id { get; set; } = "";
    public string UserLocale2Id { get; set; } = "en-US";
    public string UserLocale3Id { get; set; } = "en-US";
    public string GeoId { get; set; } = "203";

    private bool _inputMethodOverrideEnabled;
    public bool InputMethodOverrideEnabled { get => _inputMethodOverrideEnabled; set => Set(ref _inputMethodOverrideEnabled, value); }
    public string InputMethodOverrideLocaleId { get; set; } = "ru-RU";
    public string InputMethodOverrideKeyboardId { get; set; } = "00000419";
    public string InputSwitchHotkey { get; set; } = "default"; // default | altShift | ctrlShift | disabled | grave

    // Учётные записи
    private string _accountMode = "unattended";
    public string AccountMode { get => _accountMode; set => Set(ref _accountMode, value); } // interactiveMs | interactiveLocal | unattended
    public ObservableCollection<AccountModel> Accounts { get; set; } =
    [
        new AccountModel { Name = "User", DisplayName = "Пользователь", Password = "", Group = "Administrators" }
    ];
    private string _autoLogonMode = "own";
    public string AutoLogonMode { get => _autoLogonMode; set => Set(ref _autoLogonMode, value); } // none | builtin | own
    public string AutoLogonPassword { get; set; } = "";
    public bool ObscurePasswords { get; set; } = true;

    // Компьютер и время
    private string _computerNameMode = "random";
    public string ComputerNameMode { get => _computerNameMode; set => Set(ref _computerNameMode, value); } // random | custom | script | prompt
    public string ComputerName { get; set; } = "DESKTOP";
    private string _computerNameScript = "";
    public string ComputerNameScript { get => _computerNameScript; set => Set(ref _computerNameScript, value); }
    private string _timeZoneMode = "explicit";
    public string TimeZoneMode { get => _timeZoneMode; set => Set(ref _timeZoneMode, value); } // implicit | explicit
    public string TimeZoneId { get; set; } = "Russian Standard Time";

    // Политики входа
    private string _lockoutMode = "default";
    public string LockoutMode { get => _lockoutMode; set => Set(ref _lockoutMode, value); } // default | disable | custom
    public int LockoutThreshold { get; set; } = 10;
    public int LockoutDuration { get; set; } = 10;
    public int LockoutWindow { get; set; } = 10;
    private string _passwordExpirationMode = "default";
    public string PasswordExpirationMode { get => _passwordExpirationMode; set => Set(ref _passwordExpirationMode, value); } // default | unlimited | custom
    public int PasswordMaxAge { get; set; } = 42;
    public bool ProcessAuditEnabled { get; set; }
    public bool ProcessAuditCommandLine { get; set; }

    // Wi-Fi
    private string _wifiMode = "interactive";
    public string WifiMode { get => _wifiMode; set => Set(ref _wifiMode, value); } // skip | interactive | parameterized | xml
    public string WifiName { get; set; } = "";
    public string WifiPassword { get; set; } = "";
    public string WifiAuthentication { get; set; } = "WPA2PSK";
    public bool WifiConnectAutomatically { get; set; } = true;
    public bool WifiNonBroadcast { get; set; }
    private string _wifiXml = "";
    public string WifiXml { get => _wifiXml; set => Set(ref _wifiXml, value); }

    // AppLocker
    private string _appLockerMode = "skip";
    public string AppLockerMode { get => _appLockerMode; set => Set(ref _appLockerMode, value); } // skip | configure
    private string _appLockerXml = "";
    public string AppLockerXml { get => _appLockerXml; set => Set(ref _appLockerXml, value); }

    // Установка
    public ObservableCollection<ArchitectureModel> Architectures { get; set; } = CreateDefaultArchitectures();
    public ObservableCollection<ComponentModel> Components { get; set; } = [];
    public ObservableCollection<BloatwareModel> Bloatwares { get; set; } = [];
    public string ExpressSettings { get; set; } = "disableAll"; // interactive | enableAll | disableAll

    // Скрипты
    public ObservableCollection<ScriptModel> Scripts { get; set; } = [];
    public bool RestartExplorer { get; set; }

    // Клавиши-переключатели
    private string _lockKeysMode = "skip";
    public string LockKeysMode { get => _lockKeysMode; set => Set(ref _lockKeysMode, value); } // skip | configure
    public string CapsLockInitial { get; set; } = "Off";
    public string CapsLockBehavior { get; set; } = "Toggle";
    public string NumLockInitial { get; set; } = "On";
    public string NumLockBehavior { get; set; } = "Toggle";
    public string ScrollLockInitial { get; set; } = "Off";
    public string ScrollLockBehavior { get; set; } = "Toggle";

    // Оформление
    private string _wallpaperMode = "default";
    public string WallpaperMode { get => _wallpaperMode; set => Set(ref _wallpaperMode, value); } // default | solid | script
    private string _wallpaperColor = "#0078D4";
    public string WallpaperColor { get => _wallpaperColor; set => Set(ref _wallpaperColor, value); }
    private string _wallpaperScript = "";
    public string WallpaperScript { get => _wallpaperScript; set => Set(ref _wallpaperScript, value); }
    private string _lockScreenMode = "default";
    public string LockScreenMode { get => _lockScreenMode; set => Set(ref _lockScreenMode, value); } // default | script
    private string _lockScreenScript = "";
    public string LockScreenScript { get => _lockScreenScript; set => Set(ref _lockScreenScript, value); }
    private string _colorMode = "default";
    public string ColorMode { get => _colorMode; set => Set(ref _colorMode, value); } // default | custom
    public string SystemTheme { get; set; } = "Dark";
    public string AppsTheme { get; set; } = "Dark";
    public bool EnableTransparency { get; set; } = true;
    public bool AccentColorOnStart { get; set; }
    public bool AccentColorOnBorders { get; set; }
    private string _accentColor = "#232B16";
    public string AccentColor { get => _accentColor; set => Set(ref _accentColor, value); }

    // Windows PE
    private string _peSettingsMode = "default";
    public string PESettingsMode { get => _peSettingsMode; set => Set(ref _peSettingsMode, value); } // default | generate | script
    private string _editionMode = "interactive";
    public string EditionMode { get => _editionMode; set => Set(ref _editionMode, value); } // interactive | firmware | unattended | custom
    public string EditionId { get; set; } = "pro";
    public string ProductKey { get; set; } = "";
    public string ActivationKey { get; set; } = "";
    public bool BypassRequirementsCheck { get; set; } = true;
    public bool UseConfigurationSet { get; set; }
    private string _peScript = "";
    public string PEScript { get => _peScript; set => Set(ref _peScript, value); }

    // Диск и разделы
    private string _targetDiskMode = "generated";
    public string TargetDiskMode { get => _targetDiskMode; set => Set(ref _targetDiskMode, value); } // interactive | generated | fixed | script
    public int MinSizeGiB { get; set; } = 100;
    public int MaxSizeGiB { get; set; } = 4000;
    public int DiskIndex { get; set; }
    public bool CheckDiskSize { get; set; } = true;
    public bool CheckDiskIndex { get; set; } = true;
    public bool AssertNoPartitions { get; set; } = true;
    public bool AssertInterfaceType { get; set; }
    public bool AssertMediaType { get; set; }
    private string _diskScript = "";
    public string DiskScript { get => _diskScript; set => Set(ref _diskScript, value); }

    private string _partitionMode = "unattended";
    public string PartitionMode { get => _partitionMode; set => Set(ref _partitionMode, value); } // interactive | unattended | custom
    public string PartitionLayout { get; set; } = "GPT"; // GPT | MBR | Automatic
    public string RecoveryMode { get; set; } = "Partition"; // None | Partition
    public int SystemSize { get; set; } = 300;
    public int RecoverySize { get; set; } = 1000;
    private string _partitionScript = "";
    public string PartitionScript { get => _partitionScript; set => Set(ref _partitionScript, value); }

    private string _installFromMode = "interactive";
    public string InstallFromMode { get => _installFromMode; set => Set(ref _installFromMode, value); } // interactive | edition | index | name
    public string InstallFromEditionId { get; set; } = "pro";
    public int InstallFromIndex { get; set; } = 1;
    public string InstallFromName { get; set; } = "";

    private string _pagingMode = "automatic";
    public string PagingMode { get => _pagingMode; set => Set(ref _pagingMode, value); } // automatic | custom | none
    public int PagingInitial { get; set; } = 1024;
    public int PagingMax { get; set; } = 4096;

    public bool DisableDefender { get; set; }
    public bool Disable8Dot3Names { get; set; }
    public bool PauseBeforeFormatting { get; set; }
    public bool PauseBeforeReboot { get; set; }
    public bool CompactOs { get; set; }
    public bool SkipIntegrityCheck { get; set; }

    // Системные оптимизации
    public bool BypassNetworkCheck { get; set; }
    public bool EnableLongPaths { get; set; }
    public bool EnableRemoteDesktop { get; set; }
    public bool HardenSystemDriveAcl { get; set; }
    public bool DeleteJunctions { get; set; }
    public bool AllowPowerShellScripts { get; set; }
    public bool DisableLastAccess { get; set; }
    public bool PreventAutomaticReboot { get; set; }
    public bool DisableSac { get; set; }
    public bool DisableUac { get; set; }
    public bool DisableSmartScreen { get; set; }
    public bool DisableSystemRestore { get; set; }
    public bool DisableFastStartup { get; set; }
    public bool TurnOffSystemSounds { get; set; }
    public bool DisableAppSuggestions { get; set; }
    public bool DisableWidgets { get; set; }
    public bool PreventDeviceEncryption { get; set; }
    public bool DeleteWindowsOld { get; set; }
    public bool DisableWindowsUpdate { get; set; }
    public bool KeepSensitiveFiles { get; set; }
    public bool UseNarrator { get; set; }
    public bool DisableCoreIsolation { get; set; }
    public bool DisableAutomaticRestartSignOn { get; set; }
    public bool HideInfoTip { get; set; }
    public bool DisableWpbt { get; set; }
    public bool PreventDeviceApps { get; set; }
    public bool DisablePointerPrecision { get; set; }

    // Гостевые дополнения
    public bool VBoxGuestAdditions { get; set; }
    public bool VMwareTools { get; set; }
    public bool VirtIoGuestTools { get; set; }
    public bool ParallelsTools { get; set; }

    // Проводник и панель задач
    public bool ClassicContextMenu { get; set; }
    public bool LeftTaskbar { get; set; }
    public bool HideTaskViewButton { get; set; }
    public bool ShowFileExtensions { get; set; }
    public bool ShowAllTrayIcons { get; set; }
    public string HideFiles { get; set; } = "Hidden"; // None | HiddenSystem | Hidden
    public bool HideEdgeFre { get; set; }
    public bool DisableEdgeStartupBoost { get; set; }
    public bool MakeEdgeUninstallable { get; set; }
    public bool DeleteEdgeDesktopIcon { get; set; }
    public bool LaunchToThisPC { get; set; }
    public bool DisableBingResults { get; set; }
    public bool HidePowerShellWindows { get; set; }
    public bool ShowEndTask { get; set; }
    public string TaskbarSearch { get; set; } = "Box"; // Hide | Icon | Box | Label

    // Пуск, панель задач, эффекты
    private string _startPinsMode = "default";
    public string StartPinsMode { get => _startPinsMode; set => Set(ref _startPinsMode, value); } // default | empty | custom
    public string StartPinsJson { get; set; } = "";
    private string _startTilesMode = "default";
    public string StartTilesMode { get => _startTilesMode; set => Set(ref _startTilesMode, value); }
    public string StartTilesXml { get; set; } = "";
    private string _taskbarIconsMode = "default";
    public string TaskbarIconsMode { get => _taskbarIconsMode; set => Set(ref _taskbarIconsMode, value); }
    private string _taskbarIconsXml = "";
    public string TaskbarIconsXml { get => _taskbarIconsXml; set => Set(ref _taskbarIconsXml, value); }
    private string _effectsMode = "default";
    public string EffectsMode { get => _effectsMode; set => Set(ref _effectsMode, value); } // default | performance | appearance | custom
    public ObservableCollection<EffectModel> Effects { get; set; } = CreateDefaultEffects();
    private string _desktopIconsMode = "default";
    public string DesktopIconsMode { get => _desktopIconsMode; set => Set(ref _desktopIconsMode, value); } // default | custom
    public ObservableCollection<IconModel> DesktopIcons { get; set; } = [];
    private string _startFoldersMode = "default";
    public string StartFoldersMode { get => _startFoldersMode; set => Set(ref _startFoldersMode, value); } // default | custom
    public ObservableCollection<IconModel> StartFolders { get; set; } = [];
    private string _stickyKeysMode = "default";
    public string StickyKeysMode { get => _stickyKeysMode; set => Set(ref _stickyKeysMode, value); } // default | disabled | custom
    public ObservableCollection<StickyKeyModel> StickyKeys { get; set; } = [];

    public static ObservableCollection<EffectModel> CreateDefaultEffects() =>
    [
        new("ControlAnimations", true), new("AnimateMinMax", true), new("TaskbarAnimations", true),
        new("DWMAeroPeekEnabled", true), new("MenuAnimation", true), new("TooltipAnimation", true),
        new("SelectionFade", true), new("DWMSaveThumbnailEnabled", true), new("CursorShadow", true),
        new("ListviewShadow", true), new("ThumbnailsOrIcon", true), new("ListviewAlphaSelect", true),
        new("DragFullWindows", true), new("ComboBoxAnimation", true), new("FontSmoothing", true),
        new("ListBoxSmoothScrolling", true), new("DropShadow", true)
    ];

    public static ObservableCollection<ArchitectureModel> CreateDefaultArchitectures() =>
    [
        new("amd64", "x64 (amd64)", true),
        new("x86", "x86 (32 бита)", false),
        new("arm64", "ARM64", false)
    ];
}

public sealed class AccountModel
{
    public string Name { get; set; } = "User";
    public string DisplayName { get; set; } = "Пользователь";
    public string Password { get; set; } = "";
    public string Group { get; set; } = "Administrators";
}

public sealed class ScriptModel : INotifyPropertyChanged
{
    private string _content = "";

    public string Phase { get; set; } = "FirstLogon"; // System | FirstLogon | UserOnce | DefaultUser
    public string Type { get; set; } = "Ps1"; // Cmd | Ps1 | Reg | Vbs

    public string Content
    {
        get => _content;
        set
        {
            if (_content == value)
            {
                return;
            }
            _content = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Content)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class ComponentModel : INotifyPropertyChanged
{
    private string _xml = "";

    public string Id { get; set; } = "";
    public string Pass { get; set; } = "specialize";

    public string Xml
    {
        get => _xml;
        set
        {
            if (_xml == value)
            {
                return;
            }
            _xml = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Xml)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class EffectModel(string name, bool enabled)
{
    public string Name { get; set; } = name;
    public string Title { get; set; } = name;
    public bool Enabled { get; set; } = enabled;
}

public sealed class BloatwareModel
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Selected { get; set; }
}

public sealed class IconModel
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Enabled { get; set; } = true;
}

public sealed class StickyKeyModel
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Enabled { get; set; }
}

public sealed class ArchitectureModel(string id, string name, bool enabled)
{
    public string Id { get; set; } = id;
    public string Name { get; set; } = name;
    public bool Enabled { get; set; } = enabled;
}

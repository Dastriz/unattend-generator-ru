using System.ComponentModel;
using System.Runtime.CompilerServices;
using UnattendGeneratorRu.Core;

namespace UnattendGeneratorRu.App;

public sealed record SearchEntry(string Title, string Section, int Page, string Keywords);

public sealed class MainViewModel : INotifyPropertyChanged
{
    private static readonly SearchEntry[] Index =
    [
        new("Язык установки", "Язык и регион", 0, "UILanguage язык образ Windows"),
        new("Язык системы и интерфейса", "Язык и регион", 0, "Locale UserLocale язык системы"),
        new("Раскладки клавиатуры", "Язык и регион", 0, "Keyboard раскладка Alt Shift"),
        new("Регион и геолокация", "Язык и регион", 0, "GeoLocation регион страна"),

        new("Локальные учётные записи", "Учётные записи", 1, "Account пользователь логин пароль"),
        new("Пароли учётных записей", "Учётные записи", 1, "Password пароль"),
        new("Автоматический вход", "Учётные записи", 1, "AutoLogon автовход"),
        new("Скрытие паролей в файле", "Учётные записи", 1, "ObscurePasswords Base64"),

        new("Имя компьютера", "Компьютер и время", 2, "ComputerName имя ПК"),
        new("Часовой пояс", "Компьютер и время", 2, "TimeZone время пояс"),
        new("Блокировка учётной записи", "Компьютер и время", 2, "Lockout блокировка попытки"),
        new("Срок действия пароля", "Компьютер и время", 2, "PasswordExpiration пароль дни"),
        new("Аудит запуска процессов", "Компьютер и время", 2, "ProcessAudit аудит журнал"),

        new("Wi-Fi при установке", "Wi-Fi и AppLocker", 3, "Wifi SSID WPA2 WPA3 сеть"),
        new("Профиль WLAN XML", "Wi-Fi и AppLocker", 3, "WifiProfileXml XML профиль"),
        new("AppLocker", "Wi-Fi и AppLocker", 3, "AppLocker политика XML"),

        new("Редакция Windows", "Установка Windows", 4, "WindowsEditionMode редакция Home Pro"),
        new("Ключ продукта", "Установка Windows", 4, "ProductKey ключ"),
        new("Ключ активации", "Установка Windows", 4, "ActivationKey активация"),
        new("Архитектура процессора", "Установка Windows", 4, "ProcessorArchitecture amd64 x86 arm64"),
        new("Экспресс-настройки OOBE", "Установка Windows", 4, "ExpressSettings OOBE приватность"),
        new("Скрипт Windows PE", "Установка Windows", 4, "PEMode PEScript PE"),
        new("Целевой диск", "Установка Windows", 4, "TargetDisk диск номер размер"),
        new("Разметка диска", "Установка Windows", 4, "PartitionLayout GPT MBR разделы diskpart"),
        new("Раздел восстановления", "Установка Windows", 4, "RecoveryMode RecoverySize восстановление"),
        new("Образ Windows", "Установка Windows", 4, "InstallFrom install.wim индекс имя"),
        new("Файл подкачки", "Установка Windows", 4, "PagingFile подкачка"),
        new("TPM и Secure Boot", "Установка Windows", 4, "BypassRequirementsCheck требования"),
        new("Compact OS", "Установка Windows", 4, "CompactOs сжатие"),

        new("UAC", "Оптимизация системы", 5, "DisableUac контроль учётных записей"),
        new("SmartScreen", "Оптимизация системы", 5, "DisableSmartScreen"),
        new("Windows Update", "Оптимизация системы", 5, "DisableWindowsUpdate обновления"),
        new("Быстрый запуск", "Оптимизация системы", 5, "DisableFastStartup гибернация"),
        new("Восстановление системы", "Оптимизация системы", 5, "DisableSystemRestore точки восстановления"),
        new("Телеметрия и предложения", "Оптимизация системы", 5, "DisableAppSuggestions реклама"),
        new("Edge", "Оптимизация системы", 5, "HideEdgeFre Edge ярлык"),
        new("Bloatware", "Оптимизация системы", 5, "Bloatware Remove приложения удаление"),
        new("Компоненты Windows", "Оптимизация системы", 5, "Components XML компонент"),
        new("Клавиши Caps Lock и Num Lock", "Оптимизация системы", 5, "LockKeys CapsLock NumLock"),
        new("Залипание клавиш", "Оптимизация системы", 5, "StickyKeys залипание"),
        new("Проводник", "Оптимизация системы", 5, "Explorer расширения файлов контекстное меню"),
        new("Панель задач", "Оптимизация системы", 5, "Taskbar панель задач поиск"),

        new("Эффекты и анимация", "Интерфейс и «Пуск»", 6, "Effects анимация"),
        new("Значки рабочего стола", "Интерфейс и «Пуск»", 6, "DesktopIcons значки"),
        new("Папки в меню «Пуск»", "Интерфейс и «Пуск»", 6, "StartFolders папки Пуск"),
        new("Закреплённые приложения", "Интерфейс и «Пуск»", 6, "StartPins закреплённые"),
        new("Плитки меню «Пуск»", "Интерфейс и «Пуск»", 6, "StartTiles плитки"),
        new("Значки панели задач", "Интерфейс и «Пуск»", 6, "TaskbarIcons панель задач"),

        new("Обои рабочего стола", "Оформление", 7, "Wallpaper обои цвет"),
        new("Экран блокировки", "Оформление", 7, "LockScreen блокировка"),
        new("Тёмная тема", "Оформление", 7, "ColorTheme тема Dark Light"),
        new("Акцентный цвет", "Оформление", 7, "AccentColor акцент"),
        new("Прозрачность", "Оформление", 7, "EnableTransparency"),

        new("Скрипты после установки", "Скрипты и дополнения", 8, "Scripts скрипт PowerShell"),
        new("Перезапуск проводника", "Скрипты и дополнения", 8, "RestartExplorer"),
        new("VirtualBox", "Скрипты и дополнения", 8, "VBoxGuestAdditions"),
        new("VMware Tools", "Скрипты и дополнения", 8, "VMwareTools"),
        new("VirtIO", "Скрипты и дополнения", 8, "VirtIoGuestTools"),
        new("Parallels Tools", "Скрипты и дополнения", 8, "ParallelsTools"),

        new("Версия и лицензия", "О программе", 9, "Version MIT лицензия"),
        new("Обновления", "О программе", 9, "Update обновление GitHub")
    ];

    private SettingsModel _settings;
    private string _status = "Готово";
    private bool _isBusy;

    public MainViewModel()
    {
        Catalog = new Catalog();
        KeyboardChoices = [new Choice("", "— нет —"), .. Catalog.Keyboards];
        Updates = new UpdateService();
        Xml = new UnattendXmlService(Catalog);
        try
        {
            _settings = Presets.Create("author", Catalog);
        }
        catch (Exception)
        {
            _settings = new SettingsModel();
        }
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

    public IReadOnlyList<SearchEntry> Search(string query)
    {
        string value = query.Trim();
        if (value.Length < 2)
        {
            return [];
        }

        return Index
            .Where(entry =>
                entry.Title.Contains(value, StringComparison.CurrentCultureIgnoreCase)
                || entry.Keywords.Contains(value, StringComparison.CurrentCultureIgnoreCase)
                || entry.Section.Contains(value, StringComparison.CurrentCultureIgnoreCase))
            .Take(12)
            .ToList();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

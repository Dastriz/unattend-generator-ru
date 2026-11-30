using Schneegans.Unattend;

namespace UnattendGeneratorRu.Core;

/// <summary>Пункт выпадающего списка: идентификатор для генератора и русская подпись.</summary>
public sealed record Choice(string Id, string Name)
{
    public override string ToString() => Name;
}

public sealed record EditionChoice(string Id, string Name, string ProductKey);

public sealed record ComponentChoice(string Id, string Name, IReadOnlyList<string> Passes);

/// <summary>
/// Справочники upstream-библиотеки с русскими подписями для интерфейса.
/// Создаётся один раз на приложение: конструктор читает встроенные JSON-ресурсы.
/// </summary>
public sealed class Catalog
{
    public UnattendGenerator Generator { get; } = new();

    public IReadOnlyList<Choice> ImageLanguages { get; }
    public IReadOnlyList<Choice> UserLocales { get; }
    public IReadOnlyList<Choice> Keyboards { get; }
    public IReadOnlyList<Choice> GeoLocations { get; }
    public IReadOnlyList<Choice> TimeZones { get; }
    public IReadOnlyList<EditionChoice> Editions { get; }
    public IReadOnlyList<Choice> Bloatwares { get; }
    public IReadOnlyList<ComponentChoice> Components { get; }
    public IReadOnlyList<Choice> DesktopIcons { get; }
    public IReadOnlyList<Choice> StartFolders { get; }
    public IReadOnlyList<Choice> StickyKeyFlags { get; }
    public IReadOnlyList<string> Effects { get; }

    public Catalog()
    {
        ImageLanguages = Generator.ImageLanguages.Values
            .Select(x => new Choice(x.Id, LanguageName(x.Id, x.DisplayName)))
            .OrderBy(x => x.Name, StringComparer.CurrentCulture)
            .ToList();

        UserLocales = Generator.UserLocales.Values
            .Select(x => new Choice(x.Id, UserLocaleName(x.Id, x.DisplayName)))
            .OrderBy(x => x.Name, StringComparer.CurrentCulture)
            .ToList();

        Keyboards = Generator.KeyboardIdentifiers.Values
            .Select(x => new Choice(x.Id, KeyboardName(x.DisplayName)))
            .OrderBy(x => x.Name, StringComparer.CurrentCulture)
            .ToList();

        GeoLocations = Generator.GeoLocations.Values
            .Select(x => new Choice(x.Id, GeoName(x.Id, x.DisplayName)))
            .OrderBy(x => x.Name, StringComparer.CurrentCulture)
            .ToList();

        TimeZones = Generator.TimeOffsets.Values
            .Select(x => new Choice(x.Id, TimeZoneName(x.Id, x.DisplayName)))
            .OrderBy(x => x.Name, StringComparer.CurrentCulture)
            .ToList();

        Editions = Generator.WindowsEditions.Values
            .Where(x => x.Visible)
            .Select(x => new EditionChoice(x.Id, EditionName(x.Id, x.DisplayName), x.ProductKey))
            .ToList();

        Bloatwares = Generator.Bloatwares.Values
            .Select(x => new Choice(x.Id, x.DisplayName))
            .OrderBy(x => x.Name, StringComparer.Ordinal)
            .ToList();

        Components = Generator.Components.Values
            .Select(x => new ComponentChoice(x.Id, x.Id, x.Passes.Select(p => p.ToString()).ToList()))
            .OrderBy(x => x.Id, StringComparer.Ordinal)
            .ToList();

        DesktopIcons = Generator.DesktopIcons.Values
            .Select(x => new Choice(x.Id, IconName(x.Id, x.DisplayName)))
            .ToList();

        StartFolders = Generator.StartFolders.Values
            .Select(x => new Choice(x.Id, FolderName(x.Id, x.DisplayName)))
            .ToList();

        StickyKeyFlags =
        [
            new("HotKeyActive", "Быстрое включение по Shift (5 раз)"),
            new("Indicator", "Показывать значок в области уведомлений"),
            new("TriState", "Разрешать трёхпозиционный режим"),
            new("TwoKeysOff", "Отключать при нажатии двух клавиш"),
            new("AudibleFeedback", "Звуковые сигналы"),
            new("HotKeySound", "Звук при включении горячей клавишей")
        ];

        Effects = Enum.GetNames<Effect>();
    }

    public WindowsEdition Edition(string id) => Generator.Lookup<WindowsEdition>(id);

    public TimeOffset TimeZone(string id) => Generator.Lookup<TimeOffset>(id);

    public UserLocale Locale(string id) => Generator.Lookup<UserLocale>(id);

    public KeyboardIdentifier Keyboard(string id) => Generator.Lookup<KeyboardIdentifier>(id);

    public ImageLanguage ImageLanguage(string id) => Generator.Lookup<ImageLanguage>(id);

    public GeoLocation Geo(string id) => Generator.Lookup<GeoLocation>(id);

    public Bloatware Bloatware(string id) => Generator.Lookup<Bloatware>(id);

    public DesktopIcon DesktopIcon(string id) => Generator.Lookup<DesktopIcon>(id);

    public StartFolder StartFolder(string id) => Generator.Lookup<StartFolder>(id);

    public string BloatwareName(string id) =>
        Bloatwares.FirstOrDefault(x => x.Id == id)?.Name ?? id;

    public string EffectName(string name) => name switch
    {
        "ControlAnimations" => "Анимация элементов управления",
        "AnimateMinMax" => "Анимация сворачивания и разворачивания окон",
        "TaskbarAnimations" => "Анимация панели задач",
        "DWMAeroPeekEnabled" => "Аэро-просмотр (Peek)",
        "MenuAnimation" => "Анимация меню",
        "TooltipAnimation" => "Анимация подсказок",
        "SelectionFade" => "Плавное выделение",
        "DWMSaveThumbnailEnabled" => "Сохранение эскизов окон",
        "CursorShadow" => "Тень курсора",
        "ListviewShadow" => "Тень элементов списка",
        "ThumbnailsOrIcon" => "Эскизы вместо значков",
        "ListviewAlphaSelect" => "Прозрачное выделение в списках",
        "DragFullWindows" => "Отображение содержимого при перетаскивании",
        "ComboBoxAnimation" => "Анимация раскрытия списков",
        "FontSmoothing" => "Сглаживание шрифтов",
        "ListBoxSmoothScrolling" => "Плавная прокрутка списков",
        "DropShadow" => "Тени значков на рабочем столе",
        _ => name
    };

    private static string LanguageName(string id, string fallback) => id switch
    {
        "ru-RU" => "Русский",
        "en-US" => "Английский (США)",
        "en-GB" => "Английский (Великобритания)",
        _ => fallback
    };

    private static string UserLocaleName(string id, string fallback) => id switch
    {
        "ru-RU" => "Русский (Россия)",
        "en-US" => "Английский (США)",
        "en-GB" => "Английский (Великобритания)",
        "uk-UA" => "Украинский (Украина)",
        "be-BY" => "Белорусский (Беларусь)",
        "kk-KZ" => "Казахский (Казахстан)",
        "de-DE" => "Немецкий (Германия)",
        "fr-FR" => "Французский (Франция)",
        "es-ES" => "Испанский (Испания)",
        "it-IT" => "Итальянский (Италия)",
        "pl-PL" => "Польский (Польша)",
        "tr-TR" => "Турецкий (Турция)",
        "zh-CN" => "Китайский (Китай)",
        "ja-JP" => "Японский (Япония)",
        "ko-KR" => "Корейский (Корея)",
        _ => fallback
    };

    private static string TimeZoneName(string id, string fallback) => id switch
    {
        "Kaliningrad Standard Time" => "(UTC+02:00) Калининград",
        "Russian Standard Time" => "(UTC+03:00) Москва, Санкт-Петербург",
        "Russia Time Zone 3" => "(UTC+04:00) Самара, Ижевск",
        "Ekaterinburg Standard Time" => "(UTC+05:00) Екатеринбург",
        "N. Central Asia Standard Time" => "(UTC+07:00) Новосибирск",
        "North Asia Standard Time" => "(UTC+08:00) Красноярск",
        "North Asia East Standard Time" => "(UTC+08:00) Иркутск",
        "Yakutsk Standard Time" => "(UTC+09:00) Якутск",
        "Vladivostok Standard Time" => "(UTC+10:00) Владивосток",
        "Magadan Standard Time" => "(UTC+11:00) Магадан",
        "Kamchatka Standard Time" => "(UTC+12:00) Петропавловск-Камчатский",
        _ => fallback
    };

    private static string KeyboardName(string fallback) => fallback switch
    {
        "Russian" => "Русская",
        "US" => "Английская (США)",
        "United Kingdom" => "Английская (Великобритания)",
        _ => fallback
    };

    private static string GeoName(string id, string fallback) => id switch
    {
        "203" => "Россия",
        _ => fallback
    };

    private static string EditionName(string id, string fallback) => id switch
    {
        "home" => "Домашняя",
        "home_n" => "Домашняя N",
        "home_single" => "Домашняя для одного языка",
        "education" => "Образование",
        "education_n" => "Образование N",
        "pro" => "Профессиональная",
        "pro_n" => "Профессиональная N",
        "pro_education" => "Профессиональная для образовательных учреждений",
        "pro_education_n" => "Профессиональная для образовательных учреждений N",
        "pro_workstations" => "Профессиональная для рабочих станций",
        "pro_workstations_n" => "Профессиональная для рабочих станций N",
        "enterprise" => "Корпоративная",
        "enterprise_n" => "Корпоративная N",
        _ => fallback
    };

    private static string IconName(string id, string fallback) => id switch
    {
        "Music" => "Музыка",
        "ThisPC" => "Этот компьютер",
        "Downloads" => "Загрузки",
        "Pictures" => "Изображения",
        "ControlPanel" => "Панель управления",
        "UserFiles" => "Файлы пользователя",
        "RecycleBin" => "Корзина",
        "Videos" => "Видео",
        "Documents" => "Документы",
        "Desktop" => "Рабочий стол",
        "Gallery" => "Галерея",
        "Network" => "Сеть",
        "Home" => "Домой",
        _ => fallback
    };

    private static string FolderName(string id, string fallback) => id switch
    {
        "Settings" => "Параметры",
        "FileExplorer" => "Проводник",
        "Documents" => "Документы",
        "Downloads" => "Загрузки",
        "Music" => "Музыка",
        "Pictures" => "Изображения",
        "Videos" => "Видео",
        "Network" => "Сеть",
        "PersonalFolder" => "Личная папка",
        _ => fallback
    };
}

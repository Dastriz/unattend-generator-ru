using System.Drawing;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace UnattendGeneratorRu.Core;

public sealed record ValidationIssue(int Page, string Message);

/// <summary>
/// Проверки перед сохранением. Повторяют ограничения формы сайта и правила
/// библиотеки, но с русскими сообщениями и привязкой к разделу интерфейса.
/// </summary>
public static class SettingsValidator
{
    public const int PageLanguage = 0;
    public const int PageAccounts = 1;
    public const int PageSystem = 2;
    public const int PageWifi = 3;
    public const int PageInstall = 4;
    public const int PageTweaks = 5;
    public const int PageInterface = 6;
    public const int PagePersonalization = 7;
    public const int PageScripts = 8;

    private static readonly Regex AccountForbidden = new(@"[/\\\[\]:;|=,+*?<>""%]", RegexOptions.Compiled);
    private static readonly Regex ComputerForbidden = new(@"[\s{}\[\]\\^':;<=>?@!""#$%`()+/.,*&~]", RegexOptions.Compiled);
    private static readonly Regex DigitsOnly = new(@"^\d+$", RegexOptions.Compiled);
    private static readonly Regex ProductKeyPattern = new("^([A-Z0-9]{5}-){4}[A-Z0-9]{5}$", RegexOptions.Compiled);
    private static readonly Regex HexColor = new("^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$", RegexOptions.Compiled);
    private static readonly Regex HexPassword = new("^[0-9a-fA-F]{64}$", RegexOptions.Compiled);

    private static readonly HashSet<string> ReservedAccounts = new(StringComparer.OrdinalIgnoreCase)
    {
        "administrator", "guest", "defaultaccount", "system",
        "network service", "local service", "none", "wdagutilityaccount"
    };

    public static IReadOnlyList<ValidationIssue> Validate(SettingsModel model, Catalog catalog)
    {
        List<ValidationIssue> issues = [];
        ValidateAccounts(model, issues);
        ValidateComputerName(model, issues);
        ValidateKeys(model, catalog, issues);
        ValidatePolicies(model, issues);
        ValidateInstall(model, catalog, issues);
        ValidateWifi(model, issues);
        ValidateXmlSettings(model, issues);
        ValidateScripts(model, issues);
        ValidateColors(model, issues);
        return issues;
    }

    private static void ValidateAccounts(SettingsModel model, List<ValidationIssue> issues)
    {
        if (model.AccountMode != "unattended")
        {
            return;
        }

        List<AccountModel> accounts = model.Accounts
            .Where(a => !string.IsNullOrWhiteSpace(a.Name))
            .ToList();

        if (accounts.Count == 0)
        {
            issues.Add(new(PageAccounts, "Добавьте хотя бы одну локальную учётную запись."));
            return;
        }

        if (model.AutoLogonMode != "builtin"
            && accounts.All(a => a.Group != "Administrators"))
        {
            issues.Add(new(PageAccounts,
                "Нужен хотя бы один администратор или автоматический вход под встроенным администратором."));
        }

        if (!model.KeepSensitiveFiles && model.AutoLogonMode == "none")
        {
            issues.Add(new(PageAccounts,
                "Чтобы удалять чувствительные файлы, разрешите автоматический вход под администратором."));
        }

        HashSet<string> names = new(StringComparer.OrdinalIgnoreCase);
        foreach (AccountModel account in accounts)
        {
            string name = account.Name.Trim();
            if (!names.Add(name))
            {
                issues.Add(new(PageAccounts, $"Имя учётной записи «{name}» повторяется."));
            }
            if (name.Length > 20)
            {
                issues.Add(new(PageAccounts, $"Имя «{name}» длиннее 20 символов."));
            }
            if (name.EndsWith('.'))
            {
                issues.Add(new(PageAccounts, $"Имя «{name}» не должно заканчиваться точкой."));
            }
            Match forbidden = AccountForbidden.Match(name);
            if (forbidden.Success)
            {
                issues.Add(new(PageAccounts,
                    $"Имя «{name}» содержит запрещённый символ «{forbidden.Value}»."));
            }
            if (ReservedAccounts.Contains(name))
            {
                issues.Add(new(PageAccounts, $"Имя «{name}» занято системной учётной записью Windows."));
            }
            if (model.ComputerNameMode == "custom"
                && name.Equals(model.ComputerName.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new(PageAccounts,
                    $"Имя учётной записи «{name}» совпадает с именем компьютера."));
            }
        }
    }

    private static void ValidateComputerName(SettingsModel model, List<ValidationIssue> issues)
    {
        if (model.ComputerNameMode != "custom")
        {
            return;
        }

        string name = model.ComputerName.Trim();
        if (name.Length == 0)
        {
            issues.Add(new(PageSystem, "Имя компьютера не может быть пустым."));
            return;
        }
        if (name.Length > 15)
        {
            issues.Add(new(PageSystem, "Имя компьютера должно быть не длиннее 15 символов."));
        }
        Match forbidden = ComputerForbidden.Match(name);
        if (forbidden.Success)
        {
            issues.Add(new(PageSystem,
                $"Имя компьютера содержит запрещённый символ «{forbidden.Value}»."));
        }
        if (DigitsOnly.IsMatch(name))
        {
            issues.Add(new(PageSystem, "Имя компьютера не может состоять только из цифр."));
        }
        if (model.AccountMode == "unattended"
            && model.Accounts.Any(a => a.Name.Trim().Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            issues.Add(new(PageSystem, "Имя компьютера совпадает с именем учётной записи."));
        }
    }

    private static void ValidateKeys(SettingsModel model, Catalog catalog, List<ValidationIssue> issues)
    {
        if (model.EditionMode == "custom")
        {
            CheckKey(model.ProductKey, "Ключ продукта", PageInstall, issues);
        }
        if (!string.IsNullOrWhiteSpace(model.ActivationKey))
        {
            CheckKey(model.ActivationKey, "Ключ активации", PageInstall, issues);
        }
        if (model.EditionMode == "unattended"
            && catalog.Editions.All(e => e.Id != model.EditionId))
        {
            issues.Add(new(PageInstall, "Выбранная редакция Windows не найдена в справочнике."));
        }
    }

    private static void CheckKey(string value, string label, int page, List<ValidationIssue> issues)
    {
        string key = value.Trim().ToUpperInvariant();
        if (!ProductKeyPattern.IsMatch(key))
        {
            issues.Add(new(page, $"{label} должен иметь формат XXXXX-XXXXX-XXXXX-XXXXX-XXXXX."));
        }
    }

    private static void ValidatePolicies(SettingsModel model, List<ValidationIssue> issues)
    {
        if (model.LockoutMode == "custom")
        {
            if (model.LockoutThreshold is < 0 or > 999)
            {
                issues.Add(new(PageSystem, "Число попыток до блокировки должно быть от 0 до 999."));
            }
            if (model.LockoutDuration is < 1 or > 99999)
            {
                issues.Add(new(PageSystem, "Длительность блокировки должна быть от 1 до 99999 минут."));
            }
            if (model.LockoutWindow is < 1 or > 99999)
            {
                issues.Add(new(PageSystem, "Окно подсчёта должно быть от 1 до 99999 минут."));
            }
            if (model.LockoutWindow > model.LockoutDuration)
            {
                issues.Add(new(PageSystem,
                    "Окно подсчёта не может быть больше длительности блокировки."));
            }
        }

        if (model.PasswordExpirationMode == "custom"
            && model.PasswordMaxAge is < 1 or > 999)
        {
            issues.Add(new(PageSystem, "Срок действия пароля должен быть от 1 до 999 дней."));
        }

        if (model.TimeZoneMode == "explicit" && string.IsNullOrWhiteSpace(model.TimeZoneId))
        {
            issues.Add(new(PageSystem, "Выберите часовой пояс."));
        }
    }

    private static void ValidateInstall(SettingsModel model, Catalog catalog, List<ValidationIssue> issues)
    {
        if (!model.Architectures.Any(a => a.Enabled))
        {
            issues.Add(new(PageInstall, "Выберите хотя бы одну архитектуру процессора."));
        }

        if (model.PESettingsMode == "script" && string.IsNullOrWhiteSpace(model.PEScript))
        {
            issues.Add(new(PageInstall, "Вставьте скрипт для Windows PE."));
        }

        if (model.TargetDiskMode == "script" && string.IsNullOrWhiteSpace(model.DiskScript))
        {
            issues.Add(new(PageInstall, "Вставьте скрипт поиска целевого диска."));
        }

        if (model.PartitionMode == "custom" && string.IsNullOrWhiteSpace(model.PartitionScript))
        {
            issues.Add(new(PageInstall, "Вставьте скрипт diskpart для разметки диска."));
        }

        if (model.CheckDiskSize)
        {
            if (model.MinSizeGiB < 0 || model.MaxSizeGiB < 0)
            {
                issues.Add(new(PageInstall, "Размеры диска не могут быть отрицательными."));
            }
            if (model.MaxSizeGiB < model.MinSizeGiB)
            {
                issues.Add(new(PageInstall,
                    "Максимальный размер диска не может быть меньше минимального."));
            }
        }

        if (model.CheckDiskIndex && model.DiskIndex < 0)
        {
            issues.Add(new(PageInstall, "Номер диска не может быть отрицательным."));
        }

        if (model.PartitionMode == "unattended")
        {
            if (model.SystemSize < 100)
            {
                issues.Add(new(PageInstall, "Системный раздел должен быть не меньше 100 МиБ."));
            }
            if (model.RecoveryMode == "Partition" && model.RecoverySize < 100)
            {
                issues.Add(new(PageInstall, "Раздел восстановления должен быть не меньше 100 МиБ."));
            }
        }

        if (model.InstallFromMode == "edition"
            && catalog.Editions.All(e => e.Id != model.InstallFromEditionId))
        {
            issues.Add(new(PageInstall, "Редакция для выбора образа не найдена в справочнике."));
        }
        if (model.InstallFromMode == "index" && model.InstallFromIndex < 1)
        {
            issues.Add(new(PageInstall, "Номер образа начинается с 1."));
        }
        if (model.InstallFromMode == "name" && string.IsNullOrWhiteSpace(model.InstallFromName))
        {
            issues.Add(new(PageInstall, "Укажите имя образа Windows."));
        }

        if (model.PagingMode == "custom")
        {
            if (model.PagingInitial < 0 || model.PagingMax < 0)
            {
                issues.Add(new(PageInstall, "Размеры файла подкачки не могут быть отрицательными."));
            }
            if (model.PagingMax < model.PagingInitial)
            {
                issues.Add(new(PageInstall,
                    "Максимальный размер файла подкачки меньше начального."));
            }
        }
    }

    private static void ValidateWifi(SettingsModel model, List<ValidationIssue> issues)
    {
        if (model.WifiMode == "parameterized")
        {
            string name = model.WifiName.Trim();
            if (name.Length is < 1 or > 32)
            {
                issues.Add(new(PageWifi, "Имя Wi-Fi сети должно быть от 1 до 32 символов."));
            }
            if (model.WifiAuthentication != "Open")
            {
                if (string.IsNullOrEmpty(model.WifiPassword))
                {
                    issues.Add(new(PageWifi, "Укажите пароль Wi-Fi сети."));
                }
                else if (model.WifiAuthentication == "WPA2PSK"
                    && model.WifiPassword.Length is < 8 or > 63
                    && !HexPassword.IsMatch(model.WifiPassword))
                {
                    issues.Add(new(PageWifi,
                        "Пароль WPA2 должен быть 8–63 символа или 64 шестнадцатеричных символа."));
                }
            }
        }
        if (model.WifiMode == "xml")
        {
            CheckXml(model.WifiXml, "Профиль WLAN", "WLANProfile", PageWifi, issues);
        }

        if (model.AppLockerMode == "configure")
        {
            CheckXml(model.AppLockerXml, "Политика AppLocker", "AppLockerPolicy", PageWifi, issues);
        }
    }

    private static void ValidateXmlSettings(SettingsModel model, List<ValidationIssue> issues)
    {
        if (model.StartPinsMode == "custom")
        {
            if (string.IsNullOrWhiteSpace(model.StartPinsJson))
            {
                issues.Add(new(PageInterface, "Вставьте JSON раскладки меню «Пуск»."));
            }
            else
            {
                try
                {
                    using JsonDocument _ = JsonDocument.Parse(model.StartPinsJson);
                }
                catch (JsonException)
                {
                    issues.Add(new(PageInterface, "JSON раскладки меню «Пуск» содержит ошибку."));
                }
            }
        }

        if (model.StartTilesMode == "custom")
        {
            CheckXml(model.StartTilesXml, "XML плиток", null, PageInterface, issues);
        }
        if (model.TaskbarIconsMode == "custom")
        {
            CheckXml(model.TaskbarIconsXml, "XML панели задач", null, PageInterface, issues);
        }

        HashSet<string> components = new(StringComparer.OrdinalIgnoreCase);
        foreach (ComponentModel component in model.Components)
        {
            string key = component.Id + "|" + component.Pass;
            if (!components.Add(key))
            {
                issues.Add(new(PageTweaks,
                    $"Компонент «{component.Id}» для этапа {component.Pass} указан дважды."));
            }
            if (string.IsNullOrWhiteSpace(component.Xml))
            {
                issues.Add(new(PageTweaks,
                    $"Для компонента «{component.Id}» не задан XML."));
                continue;
            }
            try
            {
                XDocument document = XDocument.Parse(component.Xml);
                if (document.Descendants().Any(e => e.Name.LocalName is "settings" or "component"))
                {
                    issues.Add(new(PageTweaks,
                        $"XML компонента «{component.Id}» не должен содержать элементы settings или component."));
                }
            }
            catch (System.Xml.XmlException)
            {
                issues.Add(new(PageTweaks, $"XML компонента «{component.Id}» содержит ошибку."));
            }
        }
    }

    private static void ValidateScripts(SettingsModel model, List<ValidationIssue> issues)
    {
        foreach (ScriptModel script in model.Scripts)
        {
            if (script.Phase == "DefaultUser" && script.Type == "Vbs")
            {
                issues.Add(new(PageScripts,
                    "Для профиля пользователя по умолчанию нельзя использовать VBScript."));
            }
        }
    }

    private static void ValidateColors(SettingsModel model, List<ValidationIssue> issues)
    {
        if (model.WallpaperMode == "solid" && !IsColor(model.WallpaperColor))
        {
            issues.Add(new(PagePersonalization, "Цвет обоев должен быть в формате #RRGGBB."));
        }
        if (model.ColorMode == "custom" && !IsColor(model.AccentColor))
        {
            issues.Add(new(PagePersonalization, "Акцентный цвет должен быть в формате #RRGGBB."));
        }
    }

    private static bool IsColor(string value)
    {
        if (!HexColor.IsMatch(value))
        {
            return false;
        }
        try
        {
            ColorTranslator.FromHtml(value);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void CheckXml(
        string xml, string label, string? rootName, int page, List<ValidationIssue> issues)
    {
        if (string.IsNullOrWhiteSpace(xml))
        {
            issues.Add(new(page, $"{label}: вставьте XML."));
            return;
        }
        try
        {
            XDocument document = XDocument.Parse(xml);
            if (rootName != null
                && !document.Root!.Name.LocalName.Equals(rootName, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new(page, $"{label}: корневой элемент должен быть <{rootName}>."));
            }
        }
        catch (System.Xml.XmlException)
        {
            issues.Add(new(page, $"{label}: XML содержит ошибку."));
        }
    }
}

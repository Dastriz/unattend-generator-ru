using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using Schneegans.Unattend;

namespace UnattendGeneratorRu.Core;

public sealed record ImportResult(SettingsModel Settings, IReadOnlyList<string> Warnings, bool Exact);

/// <summary>
/// Генерация autounattend.xml и импорт. Свои файлы содержат снимок модели
/// в комментарии UGRU, поэтому импортируются без потерь. Чужие файлы
/// разбираются частично.
/// </summary>
public sealed class UnattendXmlService(Catalog catalog)
{
    private const string MarkerPrefix = "UGRU:1:";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false
    };

    public string Generate(SettingsModel model)
    {
        Configuration configuration = ConfigurationFactory.Create(model, catalog);
        XmlDocument document = catalog.Generator.GenerateXml(configuration);
        string snapshot = Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(model, JsonOptions));
        document.AppendChild(document.CreateComment($" {MarkerPrefix}{snapshot} "));
        return Encoding.UTF8.GetString(UnattendGenerator.Serialize(document));
    }

    public ImportResult Import(string xml)
    {
        XmlDocument document = new();
        try
        {
            document.LoadXml(xml);
        }
        catch (XmlException e)
        {
            throw new ConfigurationException($"Файл не является корректным XML: {e.Message}");
        }

        string? marker = FindMarker(document);
        if (marker != null)
        {
            try
            {
                SettingsModel? restored = JsonSerializer.Deserialize<SettingsModel>(Convert.FromBase64String(marker), JsonOptions);
                if (restored != null)
                {
                    Normalize(restored);
                    return new ImportResult(restored, [], Exact: true);
                }
            }
            catch (Exception e) when (e is JsonException or FormatException)
            {
                // Повреждённый снимок — пробуем обычный разбор ниже.
            }
        }

        string? siteUrl = FindSiteUrl(document);
        if (siteUrl != null)
        {
            return SiteUrlImporter.Import(siteUrl, catalog);
        }

        return ImportForeign(document);
    }

    private static string? FindSiteUrl(XmlDocument document)
    {
        if (document.SelectNodes("//comment()") is not { } comments)
        {
            return null;
        }

        foreach (XmlNode node in comments)
        {
            string value = node.Value?.Trim() ?? "";
            if (SiteUrlImporter.IsSiteUrl(value))
            {
                return value;
            }
        }
        return null;
    }

    private static string? FindMarker(XmlDocument document)
    {
        if (document.SelectNodes("//comment()") is not { } comments)
        {
            return null;
        }

        foreach (XmlNode node in comments)
        {
            string value = node.Value?.Trim() ?? "";
            if (!value.StartsWith(MarkerPrefix, StringComparison.Ordinal))
            {
                continue;
            }
            string data = value[MarkerPrefix.Length..].Trim();
            if (Regex.IsMatch(data, "^[A-Za-z0-9+/=]+$"))
            {
                return data;
            }
        }
        return null;
    }

    private ImportResult ImportForeign(XmlDocument document)
    {
        SettingsModel model = Presets.Create("site", catalog);
        List<string> warnings =
        [
            "Файл создан не этим приложением: импортированы только базовые параметры. Остальные настройки сброшены к значениям по умолчанию."
        ];

        XmlNamespaceManager ns = new(document.NameTable);
        ns.AddNamespace("u", "urn:schemas-microsoft-com:unattend");

        string? Text(string xpath)
        {
            XmlNode? node = document.SelectSingleNode(xpath, ns);
            return string.IsNullOrWhiteSpace(node?.InnerText) ? null : node!.InnerText.Trim();
        }

        string? uiLanguage = Text("//u:component[@name='Microsoft-Windows-International-Core-WinPE']/u:UILanguage")
            ?? Text("//u:component[@name='Microsoft-Windows-International-Core']/u:UILanguage");
        if (uiLanguage != null && catalog.ImageLanguages.Any(x => x.Id.Equals(uiLanguage, StringComparison.OrdinalIgnoreCase)))
        {
            model.LanguageMode = "unattended";
            model.ImageLanguageId = catalog.ImageLanguages.First(x => x.Id.Equals(uiLanguage, StringComparison.OrdinalIgnoreCase)).Id;
        }

        string? systemLocale = Text("//u:component[@name='Microsoft-Windows-International-Core']/u:SystemLocale")
            ?? Text("//u:component[@name='Microsoft-Windows-International-Core-WinPE']/u:SystemLocale");
        if (systemLocale != null && catalog.UserLocales.Any(x => x.Id.Equals(systemLocale, StringComparison.OrdinalIgnoreCase)))
        {
            model.UserLocaleId = catalog.UserLocales.First(x => x.Id.Equals(systemLocale, StringComparison.OrdinalIgnoreCase)).Id;
        }

        string? inputLocale = Text("//u:component[@name='Microsoft-Windows-International-Core-WinPE']/u:InputLocale");
        if (inputLocale != null)
        {
            string[] parts = inputLocale.Split(':', 2);
            if (parts.Length == 2 && catalog.Keyboards.Any(x => x.Id.Equals(parts[1], StringComparison.OrdinalIgnoreCase)))
            {
                model.Keyboard1Id = parts[1];
            }
            if (parts.Length >= 1)
            {
                UserLocale? locale = catalog.Generator.UserLocales.Values
                    .FirstOrDefault(x => x.LCID.Equals(parts[0], StringComparison.OrdinalIgnoreCase));
                if (locale != null)
                {
                    model.UserLocaleId = locale.Id;
                }
            }
        }

        string? geoId = Text("//u:component[@name='Microsoft-Windows-International-Core-WinPE']/u:GeoID");
        if (geoId != null && catalog.GeoLocations.Any(x => x.Id == geoId))
        {
            model.GeoId = geoId;
        }

        string? computerName = Text("//u:component[@name='Microsoft-Windows-Shell-Setup']/u:ComputerName");
        if (computerName != null)
        {
            model.ComputerNameMode = "custom";
            model.ComputerName = computerName;
        }

        string? timeZone = Text("//u:component[@name='Microsoft-Windows-Shell-Setup']/u:TimeZone");
        if (timeZone != null && catalog.TimeZones.Any(x => x.Id.Equals(timeZone, StringComparison.OrdinalIgnoreCase)))
        {
            model.TimeZoneMode = "explicit";
            model.TimeZoneId = catalog.TimeZones.First(x => x.Id.Equals(timeZone, StringComparison.OrdinalIgnoreCase)).Id;
        }

        string? productKey = Text("//u:component[@name='Microsoft-Windows-Shell-Setup']/u:ProductKey/u:Key");
        if (productKey != null)
        {
            model.ActivationKey = productKey;
        }

        XmlNodeList? accounts = document.SelectNodes(
            "//u:component[@name='Microsoft-Windows-Shell-Setup']/u:UserAccounts/u:LocalAccounts/u:LocalAccount", ns);
        if (accounts is { Count: > 0 })
        {
            model.AccountMode = "unattended";
            model.Accounts.Clear();
            foreach (XmlNode account in accounts)
            {
                string name = account.Attributes?["Name"]?.Value ?? "";
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }
                model.Accounts.Add(new AccountModel
                {
                    Name = name,
                    DisplayName = account.SelectSingleNode("u:DisplayName", ns)?.InnerText ?? name,
                    Password = account.SelectSingleNode("u:Password/u:Value", ns)?.InnerText ?? "",
                    Group = account.Attributes?["Group"]?.Value ?? Constants.UsersGroup
                });
            }
            if (model.Accounts.Count == 0)
            {
                model.AccountMode = "interactiveLocal";
            }
        }
        else
        {
            string? hideOnline = Text("//u:component[@name='Microsoft-Windows-Shell-Setup']/u:OOBE/u:HideOnlineAccountScreens");
            model.AccountMode = string.Equals(hideOnline, "true", StringComparison.OrdinalIgnoreCase)
                ? "interactiveLocal"
                : "interactiveMs";
        }

        string? autoLogonUser = Text("//u:component[@name='Microsoft-Windows-Shell-Setup']/u:AutoLogon/u:Username");
        if (autoLogonUser != null)
        {
            if (model.Accounts.Any(a => a.Name.Equals(autoLogonUser, StringComparison.OrdinalIgnoreCase)))
            {
                model.AutoLogonMode = "own";
            }
            else
            {
                model.AutoLogonMode = "none";
                warnings.Add($"Автовход настроен для учётной записи '{autoLogonUser}', которой нет в списке локальных учётных записей. Автовход отключён.");
            }
        }

        string? protectYourPc = Text("//u:component[@name='Microsoft-Windows-Shell-Setup']/u:OOBE/u:ProtectYourPC");
        if (protectYourPc != null)
        {
            model.ExpressSettings = protectYourPc switch
            {
                "1" => "enableAll",
                "3" => "disableAll",
                _ => "interactive"
            };
        }

        return new ImportResult(model, warnings, Exact: false);
    }

    private static void Normalize(SettingsModel model)
    {
        model.Accounts ??= [];
        model.Components ??= [];
        model.Bloatwares ??= [];
        model.Scripts ??= [];
        model.Effects ??= SettingsModel.CreateDefaultEffects();
        model.DesktopIcons ??= [];
        model.StartFolders ??= [];
        model.StickyKeys ??= [];
        model.Architectures ??= SettingsModel.CreateDefaultArchitectures();
        if (model.Accounts.Count == 0)
        {
            model.Accounts.Add(new AccountModel());
        }
    }
}

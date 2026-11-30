using System.Net;

namespace UnattendGeneratorRu.Core;

/// <summary>
/// Импорт файлов, созданных сайтом schneegans.de: сайт записывает все ответы
/// формы в URL внутри первого комментария XML. Разбор этого URL восстанавливает
/// настройки полностью, включая скрипты и компоненты.
/// </summary>
public static class SiteUrlImporter
{
    public const string UrlPrefix = "https://schneegans.de/windows/unattend-generator/?";

    private static readonly string[] Phases = ["System", "FirstLogon", "UserOnce", "DefaultUser"];

    private static readonly HashSet<string> IgnoredKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "Upload", "Minimal", "LocalUser", "NotFilename", "viewport", "${name}"
    };

    public static bool IsSiteUrl(string value) =>
        value.Contains(UrlPrefix, StringComparison.OrdinalIgnoreCase);

    public static ImportResult Import(string url, Catalog catalog)
    {
        Dictionary<string, string> query = ParseQuery(url);
        HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);

        SettingsModel model = new()
        {
            LanguageMode = "unattended",
            AccountMode = "interactiveMs",
            ComputerNameMode = "random",
            TimeZoneMode = "explicit",
            PESettingsMode = "default",
            EditionMode = "interactive",
            TargetDiskMode = "generated",
            PartitionMode = "interactive",
            InstallFromMode = "interactive",
            PagingMode = "automatic",
            ExpressSettings = "disableAll"
        };

        SettingsInitializer.Apply(model, catalog);

        string? Str(string key)
        {
            used.Add(key);
            return query.TryGetValue(key, out string? value) && value.Length > 0 ? value : null;
        }

        bool Flag(string key)
        {
            used.Add(key);
            return query.TryGetValue(key, out string? value)
                && value.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        int? Int(string key)
        {
            used.Add(key);
            return query.TryGetValue(key, out string? value) && int.TryParse(value, out int number)
                ? number
                : null;
        }

        void SetMode(string key, Action<string> apply, params (string Site, string Model)[] map)
        {
            string? value = Str(key);
            if (value == null)
            {
                return;
            }
            foreach ((string site, string mapped) in map)
            {
                if (value.Equals(site, StringComparison.OrdinalIgnoreCase))
                {
                    apply(mapped);
                    return;
                }
            }
        }

        SetMode("LanguageMode", value => model.LanguageMode = value,
            ("Interactive", "interactive"), ("Unattended", "unattended"));

        model.ImageLanguageId = Str("UILanguage") ?? model.ImageLanguageId;
        model.UserLocaleId = Str("Locale") ?? model.UserLocaleId;
        model.Keyboard1Id = Str("Keyboard") ?? model.Keyboard1Id;
        model.Keyboard2Id = Flag("UseKeyboard2") ? Str("Keyboard2") ?? "" : "";
        model.Keyboard3Id = Flag("UseKeyboard3") ? Str("Keyboard3") ?? "" : "";
        model.UserLocale2Id = Str("Locale2") ?? model.UserLocale2Id;
        model.UserLocale3Id = Str("Locale3") ?? model.UserLocale3Id;
        model.GeoId = Str("GeoLocation") ?? model.GeoId;

        SetMode("PEMode", value => model.PESettingsMode = value,
            ("Default", "default"), ("Generated", "generate"), ("Script", "script"));

        SetMode("WindowsEditionMode", value => model.EditionMode = value,
            ("Interactive", "interactive"), ("Firmware", "firmware"),
            ("Generic", "unattended"), ("Custom", "custom"));

        model.EditionId = Str("WindowsEdition") ?? model.EditionId;
        model.ProductKey = Str("ProductKey") ?? "";
        model.BypassRequirementsCheck = Flag("BypassRequirementsCheck");
        model.UseConfigurationSet = Flag("UseConfigurationSet");
        model.Disable8Dot3Names = Flag("Disable8Dot3Names");
        model.DisableDefender = Flag("DisableDefender");
        model.PauseBeforeFormatting = Flag("PauseBeforeFormatting");
        model.PauseBeforeReboot = Flag("PauseBeforeReboot");
        model.CompactOs = Flag("CompactOs");
        model.SkipIntegrityCheck = Flag("SkipIntegrityCheck");
        string selectedArchitectures = Str("ProcessorArchitecture") ?? "amd64";
        foreach (ArchitectureModel architecture in model.Architectures)
        {
            architecture.Enabled = selectedArchitectures
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Any(value => value.Equals(architecture.Id, StringComparison.OrdinalIgnoreCase));
        }

        SetMode("InstallFromMode", value => model.InstallFromMode = value,
            ("Interactive", "interactive"), ("Edition", "edition"),
            ("Index", "index"), ("Name", "name"));

        model.InstallFromEditionId = Str("InstallFromEdition") ?? model.InstallFromEditionId;
        model.InstallFromName = Str("InstallFromName") ?? "";
        model.InstallFromIndex = Int("InstallFromIndex") ?? model.InstallFromIndex;

        SetMode("PartitionMode", value => model.PartitionMode = value,
            ("Interactive", "interactive"), ("Unattended", "unattended"), ("Custom", "custom"));

        SetMode("TargetDiskMode", value => model.TargetDiskMode = value,
            ("Interactive", "interactive"), ("Generated", "generated"), ("Script", "script"));

        model.AssertNoPartitions = Flag("TargetDiskNoPartitions");
        model.AssertInterfaceType = Flag("TargetDiskInterfaceType");
        model.AssertMediaType = Flag("TargetDiskMediaType");
        model.CheckDiskSize = Flag("TargetDiskSize");
        model.MinSizeGiB = Int("TargetDiskMinSize") ?? model.MinSizeGiB;
        model.MaxSizeGiB = Int("TargetDiskMaxSize") ?? model.MaxSizeGiB;
        model.CheckDiskIndex = Flag("TargetDiskIndex");
        model.DiskIndex = Int("TargetDisk") ?? model.DiskIndex;
        model.DiskScript = Str("TargetDiskScript") ?? "";

        model.PartitionLayout = Str("PartitionLayout") ?? model.PartitionLayout;
        model.SystemSize = Int("SystemSize") ?? model.SystemSize;
        model.RecoveryMode = Str("RecoveryMode") ?? model.RecoveryMode;
        model.RecoverySize = Int("RecoverySize") ?? model.RecoverySize;
        model.PartitionScript = Str("DiskpartScript") ?? "";
        model.PEScript = Str("PEScript") ?? "";

        SetMode("PagingFileMode", value => model.PagingMode = value,
            ("Automatic", "automatic"), ("Custom", "custom"), ("None", "none"));

        model.PagingInitial = Int("InitPagingFileSize") ?? model.PagingInitial;
        model.PagingMax = Int("MaxPagingFileSize") ?? model.PagingMax;

        model.ActivationKey = Flag("UseActivationKey") ? Str("ActivationKey") ?? "" : "";

        SetMode("UserAccountMode", value => model.AccountMode = value,
            ("Interactive", "interactiveMs"), ("InteractiveLocal", "interactiveLocal"),
            ("Unattended", "unattended"));

        model.Accounts.Clear();
        if (model.AccountMode == "unattended")
        {
            for (int index = 0; index < 99; index++)
            {
                string? name = Str($"AccountName{index}");
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }
                string? display = Str($"AccountDisplayName{index}");
                string? password = Str($"AccountPassword{index}");
                string? group = Str($"AccountGroup{index}");
                model.Accounts.Add(new AccountModel
                {
                    Name = name,
                    DisplayName = string.IsNullOrEmpty(display) ? name : display,
                    Password = password ?? "",
                    Group = string.IsNullOrEmpty(group) ? "Users" : group
                });
            }
        }

        SetMode("AutoLogonMode", value => model.AutoLogonMode = value,
            ("None", "none"), ("Builtin", "builtin"), ("Own", "own"));

        model.AutoLogonPassword = Str("BuiltinAdministratorPassword") ?? "";
        model.ObscurePasswords = Flag("ObscurePasswords");
        model.KeepSensitiveFiles = Flag("KeepSensitiveFiles");

        SetMode("PasswordExpirationMode", value => model.PasswordExpirationMode = value,
            ("Default", "default"), ("Unlimited", "unlimited"), ("Custom", "custom"));
        model.PasswordMaxAge = Int("PasswordMaxAge") ?? model.PasswordMaxAge;

        SetMode("LockoutMode", value => model.LockoutMode = value,
            ("Default", "default"), ("Disabled", "disable"), ("Custom", "custom"));
        model.LockoutThreshold = Int("LockoutThreshold") ?? model.LockoutThreshold;
        model.LockoutDuration = Int("LockoutDuration") ?? model.LockoutDuration;
        model.LockoutWindow = Int("LockoutWindow") ?? model.LockoutWindow;

        SetMode("ComputerNameMode", value => model.ComputerNameMode = value,
            ("Random", "random"), ("Custom", "custom"), ("Script", "script"), ("Prompt", "prompt"));
        model.ComputerName = Str("ComputerName") ?? model.ComputerName;
        model.ComputerNameScript = Str("ComputerNameScript") ?? "";

        SetMode("TimeZoneMode", value => model.TimeZoneMode = value,
            ("Implicit", "implicit"), ("Explicit", "explicit"));
        model.TimeZoneId = Str("TimeZone") ?? model.TimeZoneId;

        SetMode("WifiMode", value => model.WifiMode = value,
            ("Skip", "skip"), ("Interactive", "interactive"),
            ("Unattended", "parameterized"), ("FromProfile", "xml"));
        model.WifiName = Str("WifiName") ?? "";
        model.WifiPassword = Str("WifiPassword") ?? "";
        model.WifiAuthentication = Str("WifiAuthentication") ?? model.WifiAuthentication;
        model.WifiConnectAutomatically = true;
        model.WifiNonBroadcast = Flag("WifiNonBroadcast");
        model.WifiXml = Str("WifiProfileXml") ?? "";

        SetMode("AppLockerMode", value => model.AppLockerMode = value,
            ("Skip", "skip"), ("Configure", "configure"));
        model.AppLockerXml = Str("AppLockerPolicyXml") ?? "";

        SetMode("ExpressSettings", value => model.ExpressSettings = value,
            ("Interactive", "interactive"), ("EnableAll", "enableAll"), ("DisableAll", "disableAll"));

        SetMode("LockKeysMode", value => model.LockKeysMode = value,
            ("Skip", "skip"), ("Configure", "configure"));
        model.CapsLockInitial = Str("CapsLockInitial") ?? model.CapsLockInitial;
        model.CapsLockBehavior = Str("CapsLockBehavior") ?? model.CapsLockBehavior;
        model.NumLockInitial = Str("NumLockInitial") ?? model.NumLockInitial;
        model.NumLockBehavior = Str("NumLockBehavior") ?? model.NumLockBehavior;
        model.ScrollLockInitial = Str("ScrollLockInitial") ?? model.ScrollLockInitial;
        model.ScrollLockBehavior = Str("ScrollLockBehavior") ?? model.ScrollLockBehavior;

        SetMode("StickyKeysMode", value => model.StickyKeysMode = value,
            ("Default", "default"), ("Disabled", "disabled"), ("Custom", "custom"));
        SetStickyKeys(model, query, "StickyKeys");

        SetMode("ColorMode", value => model.ColorMode = value,
            ("Default", "default"), ("Custom", "custom"));
        model.SystemTheme = Str("SystemColorTheme") ?? model.SystemTheme;
        model.AppsTheme = Str("AppsColorTheme") ?? model.AppsTheme;
        model.AccentColor = Str("AccentColor") ?? model.AccentColor;
        model.AccentColorOnStart = Flag("AccentColorOnStart");
        model.AccentColorOnBorders = Flag("AccentColorOnBorders");
        model.EnableTransparency = Flag("EnableTransparency");

        SetMode("WallpaperMode", value => model.WallpaperMode = value,
            ("Default", "default"), ("Solid", "solid"), ("Script", "script"));
        model.WallpaperColor = Str("WallpaperColor") ?? model.WallpaperColor;
        model.WallpaperScript = Str("WallpaperScript") ?? "";

        SetMode("LockScreenMode", value => model.LockScreenMode = value,
            ("Default", "default"), ("Script", "script"));
        model.LockScreenScript = Str("LockScreenScript") ?? "";

        model.HideFiles = Str("HideFiles") ?? model.HideFiles;
        model.ShowFileExtensions = Flag("ShowFileExtensions");
        model.ClassicContextMenu = Flag("ClassicContextMenu");
        model.HideInfoTip = Flag("HideInfoTip");
        model.LaunchToThisPC = Flag("LaunchToThisPC");
        model.ShowEndTask = Flag("ShowEndTask");
        model.LeftTaskbar = Flag("LeftTaskbar");
        model.HideTaskViewButton = Flag("HideTaskViewButton");
        model.ShowAllTrayIcons = Flag("ShowAllTrayIcons");
        model.DisableBingResults = Flag("DisableBingResults");
        model.DisableWidgets = Flag("DisableWidgets");
        model.TaskbarSearch = Str("TaskbarSearch") ?? model.TaskbarSearch;

        SetMode("TaskbarIconsMode", value => model.TaskbarIconsMode = value,
            ("Default", "default"), ("Empty", "empty"), ("Custom", "custom"));
        model.TaskbarIconsXml = Str("TaskbarIconsXml") ?? "";

        SetMode("StartPinsMode", value => model.StartPinsMode = value,
            ("Default", "default"), ("Empty", "empty"), ("Custom", "custom"));
        model.StartPinsJson = Str("StartPinsJson") ?? "";

        SetMode("StartTilesMode", value => model.StartTilesMode = value,
            ("Default", "default"), ("Empty", "empty"), ("Custom", "custom"));
        model.StartTilesXml = Str("StartTilesXml") ?? "";

        SetMode("EffectsMode", value => model.EffectsMode = value,
            ("Default", "default"), ("Performance", "performance"),
            ("Appearance", "appearance"), ("Custom", "custom"));
        if (model.EffectsMode == "custom")
        {
            foreach (EffectModel effect in model.Effects)
            {
                effect.Enabled = Flag(effect.Name);
            }
        }

        model.DeleteEdgeDesktopIcon = Flag("DeleteEdgeDesktopIcon");

        SetMode("DesktopIconsMode", value => model.DesktopIconsMode = value,
            ("Default", "default"), ("Custom", "custom"));
        if (model.DesktopIconsMode == "custom")
        {
            foreach (IconModel icon in model.DesktopIcons)
            {
                icon.Enabled = Flag("Icon" + icon.Id);
            }
        }

        SetMode("StartFoldersMode", value => model.StartFoldersMode = value,
            ("Default", "default"), ("Custom", "custom"));
        if (model.StartFoldersMode == "custom")
        {
            foreach (IconModel folder in model.StartFolders)
            {
                folder.Enabled = Flag("StartFolder" + folder.Id);
            }
        }

        model.DisableWindowsUpdate = Flag("DisableWindowsUpdate");
        model.DisableUac = Flag("DisableUac");
        model.DisableSac = Flag("DisableSac");
        model.DisableSmartScreen = Flag("DisableSmartScreen");
        model.DisableFastStartup = Flag("DisableFastStartup");
        model.DisableSystemRestore = Flag("DisableSystemRestore");
        model.EnableLongPaths = Flag("EnableLongPaths");
        model.EnableRemoteDesktop = Flag("EnableRemoteDesktop");
        model.HardenSystemDriveAcl = Flag("HardenSystemDriveAcl");
        model.DeleteJunctions = Flag("DeleteJunctions");
        model.AllowPowerShellScripts = Flag("AllowPowerShellScripts");
        model.DisableLastAccess = Flag("DisableLastAccess");
        model.PreventAutomaticReboot = Flag("PreventAutomaticReboot");
        model.TurnOffSystemSounds = Flag("TurnOffSystemSounds");
        model.DisableAppSuggestions = Flag("DisableAppSuggestions");
        model.PreventDeviceEncryption = Flag("PreventDeviceEncryption");
        model.HideEdgeFre = Flag("HideEdgeFre");
        model.DisableEdgeStartupBoost = Flag("DisableEdgeStartupBoost");
        model.MakeEdgeUninstallable = Flag("MakeEdgeUninstallable");
        model.DisablePointerPrecision = Flag("DisablePointerPrecision");
        model.DeleteWindowsOld = Flag("DeleteWindowsOld");
        model.DisableAutomaticRestartSignOn = Flag("DisableAutomaticRestartSignOn");
        model.DisableWpbt = Flag("DisableWpbt");
        model.PreventDeviceApps = Flag("PreventDeviceApps");
        model.BypassNetworkCheck = Flag("BypassNetworkCheck");
        model.HidePowerShellWindows = Flag("HidePowerShellWindows");
        model.UseNarrator = Flag("UseNarrator");
        model.ProcessAuditEnabled = Flag("ProcessAudit");
        model.ProcessAuditCommandLine = Flag("ProcessAuditCommandLine");
        model.DisableCoreIsolation = string.Equals(Str("CoreIsolationMode"), "Disabled", StringComparison.OrdinalIgnoreCase);

        model.VBoxGuestAdditions = Flag("VBoxGuestAdditions");
        model.VMwareTools = Flag("VMwareTools");
        model.VirtIoGuestTools = Flag("VirtIoGuestTools");
        model.ParallelsTools = Flag("ParallelsTools");

        model.RestartExplorer = Flag("RestartExplorer");

        ImportScripts(model, Str);
        ImportComponents(model, Str, used);
        ImportBloatwares(model, query, catalog, used);

        List<string> warnings = [];
        foreach (string key in query.Keys)
        {
            if (!used.Contains(key) && !IgnoredKeys.Contains(key))
            {
                warnings.Add($"Параметр «{key}» из файла сайта не поддерживается и пропущен.");
            }
        }

        return new ImportResult(model, warnings, Exact: true);
    }

    private static Dictionary<string, string> ParseQuery(string url)
    {
        Dictionary<string, string> query = new(StringComparer.OrdinalIgnoreCase);
        int question = url.IndexOf('?');
        string payload = question < 0 ? url : url[(question + 1)..];
        foreach (string pair in payload.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int equals = pair.IndexOf('=');
            string key = WebUtility.UrlDecode(equals < 0 ? pair : pair[..equals]);
            string value = equals < 0 ? "" : WebUtility.UrlDecode(pair[(equals + 1)..]);
            if (query.TryGetValue(key, out string? existing))
            {
                query[key] = existing + "," + value;
            }
            else
            {
                query[key] = value;
            }
        }
        return query;
    }

    private static void SetStickyKeys(SettingsModel model, Dictionary<string, string> query, string prefix)
    {
        if (model.StickyKeysMode != "custom")
        {
            return;
        }
        foreach (StickyKeyModel sticky in model.StickyKeys)
        {
            string key = prefix + sticky.Id;
            sticky.Enabled = query.TryGetValue(key, out string? value)
                && value.Equals("true", StringComparison.OrdinalIgnoreCase);
        }
    }

    private static void ImportScripts(SettingsModel model, Func<string, string?> str)
    {
        model.Scripts.Clear();
        foreach (string phase in Phases)
        {
            for (int index = 0; index < 99; index++)
            {
                string? content = str($"{phase}Script{index}");
                if (string.IsNullOrWhiteSpace(content))
                {
                    continue;
                }
                model.Scripts.Add(new ScriptModel
                {
                    Phase = phase,
                    Type = str($"{phase}ScriptType{index}") ?? "Ps1",
                    Content = content
                });
            }
        }
    }

    private static void ImportComponents(SettingsModel model, Func<string, string?> str, HashSet<string> used)
    {
        model.Components.Clear();
        for (int index = 0; index < 99; index++)
        {
            used.Add($"Component{index}");
            used.Add($"ComponentContent{index}");
            string? spec = str($"Component{index}");
            if (string.IsNullOrWhiteSpace(spec))
            {
                continue;
            }
            int dash = spec.LastIndexOf('-');
            if (dash <= 0 || dash == spec.Length - 1)
            {
                continue;
            }
            model.Components.Add(new ComponentModel
            {
                Id = spec[..dash],
                Pass = spec[(dash + 1)..],
                Xml = str($"ComponentContent{index}") ?? ""
            });
        }
    }

    private static void ImportBloatwares(
        SettingsModel model, Dictionary<string, string> query, Catalog catalog, HashSet<string> used)
    {
        model.Bloatwares.Clear();
        foreach (Choice choice in catalog.Bloatwares)
        {
            used.Add(choice.Id);
            model.Bloatwares.Add(new BloatwareModel
            {
                Id = choice.Id,
                Name = choice.Name,
                Selected = query.TryGetValue(choice.Id, out string? value)
                    && value.Equals("true", StringComparison.OrdinalIgnoreCase)
            });
        }
    }
}

using System.Collections.Immutable;
using System.Drawing;
using Schneegans.Unattend;

namespace UnattendGeneratorRu.Core;

/// <summary>Преобразование плоской модели в <see cref="Configuration"/> upstream-библиотеки.</summary>
public static class ConfigurationFactory
{
    public static Configuration Create(SettingsModel model, Catalog catalog)
    {
        return Configuration.Default with
        {
            LanguageSettings = CreateLanguage(model, catalog),
            AccountSettings = CreateAccounts(model),
            LockoutSettings = CreateLockout(model),
            PasswordExpirationSettings = CreatePasswordExpiration(model),
            ProcessAuditSettings = model.ProcessAuditEnabled
                ? new EnabledProcessAuditSettings(model.ProcessAuditCommandLine)
                : new DisabledProcessAuditSettings(),
            ComputerNameSettings = CreateComputerName(model),
            TimeZoneSettings = model.TimeZoneMode == "explicit"
                ? catalog.Generator.CreateExplicitTimeZoneSettings(model.TimeZoneId)
                : new ImplicitTimeZoneSettings(),
            WifiSettings = CreateWifi(model),
            AppLockerSettings = model.AppLockerMode == "configure"
                ? new ConfigureAppLockerSettings(model.AppLockerXml)
                : new SkipAppLockerSettings(),
            ProcessorArchitectures = [.. model.Architectures.Where(a => a.Enabled).Select(a => Enum.Parse<ProcessorArchitecture>(a.Id))],
            Components = CreateComponents(model),
            Bloatwares = [.. model.Bloatwares.Where(b => b.Selected).Select(b => catalog.Bloatware(b.Id))],
            ExpressSettings = Enum.Parse<ExpressSettingsMode>(model.ExpressSettings, ignoreCase: true),
            ScriptSettings = CreateScripts(model, catalog),
            LockKeySettings = CreateLockKeys(model),
            WallpaperSettings = CreateWallpaper(model),
            LockScreenSettings = model.LockScreenMode == "script"
                ? new ScriptLockScreenSettings(EmbeddedScripts.Expand(model.LockScreenScript))
                : new DefaultLockScreenSettings(),
            ColorSettings = CreateColors(model),
            PESettings = CreatePESettings(model, catalog),
            ActivationKey = string.IsNullOrWhiteSpace(model.ActivationKey)
                ? null
                : new ProductKey(model.ActivationKey.Trim().ToUpperInvariant()),

            BypassNetworkCheck = model.BypassNetworkCheck,
            EnableLongPaths = model.EnableLongPaths,
            EnableRemoteDesktop = model.EnableRemoteDesktop,
            HardenSystemDriveAcl = model.HardenSystemDriveAcl,
            DeleteJunctions = model.DeleteJunctions,
            AllowPowerShellScripts = model.AllowPowerShellScripts,
            DisableLastAccess = model.DisableLastAccess,
            PreventAutomaticReboot = model.PreventAutomaticReboot,
            DisableSac = model.DisableSac,
            DisableUac = model.DisableUac,
            DisableSmartScreen = model.DisableSmartScreen,
            DisableSystemRestore = model.DisableSystemRestore,
            DisableFastStartup = model.DisableFastStartup,
            TurnOffSystemSounds = model.TurnOffSystemSounds,
            DisableAppSuggestions = model.DisableAppSuggestions,
            DisableWidgets = model.DisableWidgets,
            VBoxGuestAdditions = model.VBoxGuestAdditions,
            VMwareTools = model.VMwareTools,
            VirtIoGuestTools = model.VirtIoGuestTools,
            ParallelsTools = model.ParallelsTools,
            PreventDeviceEncryption = model.PreventDeviceEncryption,
            ClassicContextMenu = model.ClassicContextMenu,
            LeftTaskbar = model.LeftTaskbar,
            HideTaskViewButton = model.HideTaskViewButton,
            ShowFileExtensions = model.ShowFileExtensions,
            ShowAllTrayIcons = model.ShowAllTrayIcons,
            HideFiles = Enum.Parse<HideModes>(model.HideFiles, ignoreCase: true),
            HideEdgeFre = model.HideEdgeFre,
            DisableEdgeStartupBoost = model.DisableEdgeStartupBoost,
            MakeEdgeUninstallable = model.MakeEdgeUninstallable,
            DeleteEdgeDesktopIcon = model.DeleteEdgeDesktopIcon,
            LaunchToThisPC = model.LaunchToThisPC,
            DisableWindowsUpdate = model.DisableWindowsUpdate,
            DisablePointerPrecision = model.DisablePointerPrecision,
            DeleteWindowsOld = model.DeleteWindowsOld,
            DisableBingResults = model.DisableBingResults,
            HidePowerShellWindows = model.HidePowerShellWindows,
            ShowEndTask = model.ShowEndTask,
            KeepSensitiveFiles = model.KeepSensitiveFiles,
            UseNarrator = model.UseNarrator,
            DisableCoreIsolation = model.DisableCoreIsolation,
            DisableAutomaticRestartSignOn = model.DisableAutomaticRestartSignOn,
            HideInfoTip = model.HideInfoTip,
            DisableWpbt = model.DisableWpbt,
            PreventDeviceApps = model.PreventDeviceApps,
            TaskbarSearch = Enum.Parse<TaskbarSearchMode>(model.TaskbarSearch, ignoreCase: true),
            StartPinsSettings = CreateStartPins(model),
            StartTilesSettings = CreateStartTiles(model),
            TaskbarIcons = CreateTaskbarIcons(model),
            Effects = CreateEffects(model),
            DesktopIcons = CreateDesktopIcons(model, catalog),
            StickyKeysSettings = CreateStickyKeys(model),
            StartFolderSettings = CreateStartFolders(model, catalog)
        };
    }

    private static ILanguageSettings CreateLanguage(SettingsModel model, Catalog catalog)
    {
        if (model.LanguageMode != "unattended")
        {
            return new InteractiveLanguageSettings();
        }

        LocaleAndKeyboard Pair(string localeId, string keyboardId)
        {
            return new LocaleAndKeyboard(catalog.Locale(localeId), catalog.Keyboard(keyboardId));
        }

        return new UnattendedLanguageSettings(
            catalog.ImageLanguage(model.ImageLanguageId),
            Pair(model.UserLocaleId, model.Keyboard1Id),
            string.IsNullOrWhiteSpace(model.Keyboard2Id) ? null : Pair(model.UserLocale2Id, model.Keyboard2Id),
            string.IsNullOrWhiteSpace(model.Keyboard3Id) ? null : Pair(model.UserLocale3Id, model.Keyboard3Id),
            catalog.Geo(model.GeoId)
        );
    }

    private static IAccountSettings CreateAccounts(SettingsModel model)
    {
        switch (model.AccountMode)
        {
            case "interactiveLocal":
                return new InteractiveLocalAccountSettings();
            case "interactiveMs":
                return new InteractiveMicrosoftAccountSettings();
        }

        var accounts = model.Accounts
            .Where(a => !string.IsNullOrWhiteSpace(a.Name))
            .Select(a => new Account(
                a.Name.Trim(),
                string.IsNullOrWhiteSpace(a.DisplayName) ? a.Name.Trim() : a.DisplayName.Trim(),
                a.Password,
                string.IsNullOrWhiteSpace(a.Group) ? Constants.UsersGroup : a.Group))
            .ToImmutableList();

        IAutoLogonSettings autoLogon = model.AutoLogonMode switch
        {
            "builtin" => new BuiltinAutoLogonSettings(model.AutoLogonPassword),
            "own" => new OwnAutoLogonSettings(),
            _ => new NoneAutoLogonSettings()
        };

        return new UnattendedAccountSettings(accounts, autoLogon, model.ObscurePasswords);
    }

    private static ILockoutSettings CreateLockout(SettingsModel model) => model.LockoutMode switch
    {
        "disable" => new DisableLockoutSettings(),
        "custom" => new CustomLockoutSettings(model.LockoutThreshold, model.LockoutDuration, model.LockoutWindow),
        _ => new DefaultLockoutSettings()
    };

    private static IPasswordExpirationSettings CreatePasswordExpiration(SettingsModel model) => model.PasswordExpirationMode switch
    {
        "unlimited" => new UnlimitedPasswordExpirationSettings(),
        "custom" => new CustomPasswordExpirationSettings(model.PasswordMaxAge),
        _ => new DefaultPasswordExpirationSettings()
    };

    private static IComputerNameSettings CreateComputerName(SettingsModel model) => model.ComputerNameMode switch
    {
        "custom" => new CustomComputerNameSettings(model.ComputerName),
        "script" => new ScriptComputerNameSettings(model.ComputerNameScript),
        "prompt" => new PromptComputerNameSettings(),
        _ => new RandomComputerNameSettings()
    };

    private static IWifiSettings CreateWifi(SettingsModel model)
    {
        switch (model.WifiMode)
        {
            case "skip":
                return new SkipWifiSettings();
            case "parameterized":
                if (string.IsNullOrWhiteSpace(model.WifiName))
                {
                    throw new ConfigurationException("Укажите имя Wi-Fi сети (SSID).");
                }
                return new ParameterizedWifiSettings(
                    model.WifiName,
                    model.WifiPassword,
                    model.WifiConnectAutomatically,
                    Enum.Parse<WifiAuthentications>(model.WifiAuthentication, ignoreCase: true),
                    model.WifiNonBroadcast);
            case "xml":
                return new XmlWifiSettings(model.WifiXml);
            default:
                return new InteractiveWifiSettings();
        }
    }

    private static ImmutableDictionary<ComponentAndPass, string> CreateComponents(SettingsModel model)
    {
        var builder = ImmutableDictionary.CreateBuilder<ComponentAndPass, string>();
        foreach (var component in model.Components)
        {
            if (string.IsNullOrWhiteSpace(component.Id) || string.IsNullOrWhiteSpace(component.Xml))
            {
                continue;
            }
            builder[new ComponentAndPass(component.Id, Enum.Parse<Pass>(component.Pass, ignoreCase: true))] = component.Xml;
        }
        return builder.ToImmutable();
    }

    private static ScriptSettings CreateScripts(SettingsModel model, Catalog catalog)
    {
        List<Script> scripts = [.. CreateInputMethodScripts(model, catalog)];
        scripts.AddRange(model.Scripts
            .Where(s => !string.IsNullOrWhiteSpace(s.Content))
            .Select(s => new Script(s.Content, Enum.Parse<ScriptPhase>(s.Phase, ignoreCase: true), Enum.Parse<ScriptType>(s.Type, ignoreCase: true))));
        return new ScriptSettings(scripts, model.RestartExplorer);
    }

    private static IEnumerable<Script> CreateInputMethodScripts(SettingsModel model, Catalog catalog)
    {
        if (model.InputMethodOverrideEnabled)
        {
            string tip = $"{catalog.Locale(model.InputMethodOverrideLocaleId).LCID}:{model.InputMethodOverrideKeyboardId}";
            yield return new Script(
                $"""reg.exe add "HKU\DefaultUser\Control Panel\International\User Profile" /v InputMethodOverride /t REG_SZ /d "{tip}" /f""",
                ScriptPhase.DefaultUser,
                ScriptType.Cmd);
        }

        string? hotkey = model.InputSwitchHotkey switch
        {
            "altShift" => "1",
            "ctrlShift" => "2",
            "disabled" => "3",
            "grave" => "4",
            _ => null
        };
        if (hotkey != null)
        {
            yield return new Script(
                $"""reg.exe add "HKU\DefaultUser\Keyboard Layout\Toggle" /v Hotkey /t REG_SZ /d "{hotkey}" /f""",
                ScriptPhase.DefaultUser,
                ScriptType.Cmd);
        }
    }

    private static ILockKeySettings CreateLockKeys(SettingsModel model)
    {
        if (model.LockKeysMode != "configure")
        {
            return new SkipLockKeySettings();
        }

        LockKeySetting Setting(string initial, string behavior) => new(
            Enum.Parse<LockKeyInitial>(initial, ignoreCase: true),
            Enum.Parse<LockKeyBehavior>(behavior, ignoreCase: true));

        return new ConfigureLockKeySettings(
            Setting(model.CapsLockInitial, model.CapsLockBehavior),
            Setting(model.NumLockInitial, model.NumLockBehavior),
            Setting(model.ScrollLockInitial, model.ScrollLockBehavior));
    }

    private static IWallpaperSettings CreateWallpaper(SettingsModel model) => model.WallpaperMode switch
    {
        "solid" => new SolidWallpaperSettings(ParseColor(model.WallpaperColor)),
        "script" => new ScriptWallpaperSettings(EmbeddedScripts.Expand(model.WallpaperScript)),
        _ => new DefaultWallpaperSettings()
    };

    private static IColorSettings CreateColors(SettingsModel model)
    {
        if (model.ColorMode != "custom")
        {
            return new DefaultColorSettings();
        }

        return new CustomColorSettings(
            Enum.Parse<ColorTheme>(model.SystemTheme, ignoreCase: true),
            Enum.Parse<ColorTheme>(model.AppsTheme, ignoreCase: true),
            model.EnableTransparency,
            model.AccentColorOnStart,
            model.AccentColorOnBorders,
            ParseColor(model.AccentColor));
    }

    private static Color ParseColor(string value)
    {
        try
        {
            return ColorTranslator.FromHtml(string.IsNullOrWhiteSpace(value) ? "#0078D4" : value);
        }
        catch (Exception)
        {
            throw new ConfigurationException($"Не удалось разобрать цвет '{value}'. Ожидается формат #RRGGBB.");
        }
    }

    private static IPESettings CreatePESettings(SettingsModel model, Catalog catalog)
    {
        switch (model.PESettingsMode)
        {
            case "script":
                return new ScriptPESetttings(model.PEScript);
            case "generate":
                return new GeneratePESettings(
                    CreatePartitions(model, catalog),
                    CreateInstallFrom(model, catalog),
                    CreatePaging(model),
                    model.DisableDefender,
                    model.Disable8Dot3Names,
                    model.PauseBeforeFormatting,
                    model.PauseBeforeReboot,
                    model.CompactOs,
                    model.SkipIntegrityCheck);
            default:
                return new DefaultPESettings(
                    CreateEdition(model, catalog),
                    model.BypassRequirementsCheck,
                    model.UseConfigurationSet);
        }
    }

    private static IEditionSettings CreateEdition(SettingsModel model, Catalog catalog) => model.EditionMode switch
    {
        "firmware" => new FirmwareEditionSettings(),
        "unattended" => new UnattendedEditionSettings(catalog.Edition(model.EditionId)),
        "custom" => new CustomEditionSettings(new ProductKey(model.ProductKey.Trim().ToUpperInvariant())),
        _ => new InteractiveEditionSettings()
    };

    private static IPartitionSettings CreatePartitions(SettingsModel model, Catalog catalog) => model.PartitionMode switch
    {
        "custom" => new CustomPartitionSettings(model.PartitionScript),
        "interactive" => new InteractivePartitionSettings(),
        _ => new UnattendedPartitionSettings(
            CreateTargetDisk(model),
            Enum.Parse<PartitionLayout>(model.PartitionLayout, ignoreCase: true),
            Enum.Parse<RecoveryMode>(model.RecoveryMode, ignoreCase: true),
            model.SystemSize,
            model.RecoverySize)
    };

    private static ITargetDiskSettings CreateTargetDisk(SettingsModel model) => model.TargetDiskMode switch
    {
        "script" => new ScriptTargetDiskSettings(model.DiskScript),
        "fixed" => new FixedTargetDiskSettings(model.DiskIndex),
        "interactive" => new InteractiveTargetDiskSettings(),
        _ => new GeneratedTargetDiskSettings(
            model.CheckDiskSize ? model.MinSizeGiB : null,
            model.CheckDiskSize ? model.MaxSizeGiB : null,
            model.CheckDiskIndex ? model.DiskIndex : null,
            model.AssertNoPartitions,
            model.AssertInterfaceType,
            model.AssertMediaType)
    };

    private static IInstallFromSettings CreateInstallFrom(SettingsModel model, Catalog catalog) => model.InstallFromMode switch
    {
        "edition" => new EditionInstallFromSettings(catalog.Edition(model.InstallFromEditionId)),
        "index" => new IndexInstallFromSettings(model.InstallFromIndex),
        "name" => new NameInstallFromSettings(model.InstallFromName),
        _ => new InteractiveInstallFromSettings()
    };

    private static IPagingFileSettings CreatePaging(SettingsModel model) => model.PagingMode switch
    {
        "none" => new NoPagingFileSettings(),
        "custom" => new CustomPagingFileSettings(model.PagingInitial, model.PagingMax),
        _ => new AutomaticPagingFileSettings()
    };

    private static IStartPinsSettings CreateStartPins(SettingsModel model) => model.StartPinsMode switch
    {
        "empty" => new EmptyStartPinsSettings(),
        "custom" => new CustomStartPinsSettings(model.StartPinsJson),
        _ => new DefaultStartPinsSettings()
    };

    private static IStartTilesSettings CreateStartTiles(SettingsModel model) => model.StartTilesMode switch
    {
        "empty" => new EmptyStartTilesSettings(),
        "custom" => new CustomStartTilesSettings(model.StartTilesXml),
        _ => new DefaultStartTilesSettings()
    };

    private static ITaskbarIcons CreateTaskbarIcons(SettingsModel model) => model.TaskbarIconsMode switch
    {
        "empty" => new EmptyTaskbarIcons(),
        "custom" => new CustomTaskbarIcons(model.TaskbarIconsXml),
        _ => new DefaultTaskbarIcons()
    };

    private static IEffects CreateEffects(SettingsModel model)
    {
        switch (model.EffectsMode)
        {
            case "performance":
                return new BestPerformanceEffects();
            case "appearance":
                return new BestAppearanceEffects();
            case "custom":
                var map = Enum.GetValues<Effect>().ToImmutableDictionary(
                    e => e,
                    e => model.Effects.FirstOrDefault(x => x.Name == e.ToString())?.Enabled ?? true);
                return new CustomEffects(map);
            default:
                return new DefaultEffects();
        }
    }

    private static IDesktopIconSettings CreateDesktopIcons(SettingsModel model, Catalog catalog)
    {
        if (model.DesktopIconsMode != "custom")
        {
            return new DefaultDesktopIconSettings();
        }

        var map = catalog.DesktopIcons.ToDictionary(
            c => catalog.DesktopIcon(c.Id),
            c => model.DesktopIcons.FirstOrDefault(x => x.Id == c.Id)?.Enabled ?? false);
        return new CustomDesktopIconSettings(map);
    }

    private static IStartFolderSettings CreateStartFolders(SettingsModel model, Catalog catalog)
    {
        if (model.StartFoldersMode != "custom")
        {
            return new DefaultStartFolderSettings();
        }

        var map = catalog.StartFolders.ToDictionary(
            c => catalog.StartFolder(c.Id),
            c => model.StartFolders.FirstOrDefault(x => x.Id == c.Id)?.Enabled ?? false);
        return new CustomStartFolderSettings(map);
    }

    private static IStickyKeysSettings CreateStickyKeys(SettingsModel model) => model.StickyKeysMode switch
    {
        "disabled" => new DisabledStickyKeysSettings(),
        "custom" => new CustomStickyKeysSettings(
            model.StickyKeys.Where(s => s.Enabled).Select(s => Enum.Parse<StickyKeys>(s.Id, ignoreCase: true)).ToHashSet()),
        _ => new DefaultStickyKeysSettings()
    };
}

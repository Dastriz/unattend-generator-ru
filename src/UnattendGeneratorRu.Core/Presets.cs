namespace UnattendGeneratorRu.Core;

public sealed record PresetInfo(string Id, string Name)
{
    public override string ToString() => Name;
}

/// <summary>Готовые наборы настроек, аналогичные пресетам сайта.</summary>
public static class Presets
{
    public static readonly PresetInfo[] All =
    [
        new("russian11", "Русская Windows 11"),
        new("site", "Как на сайте (по умолчанию)"),
        new("oneUser", "Один локальный администратор"),
        new("minimal", "Минимальный вывод")
    ];

    public static SettingsModel Create(string id) => id switch
    {
        "site" => CreateSiteDefault(),
        "minimal" => CreateMinimal(),
        "oneUser" => CreateOneUser(),
        _ => new SettingsModel()
    };

    private static SettingsModel CreateSiteDefault() => new()
    {
        LanguageMode = "unattended",
        ImageLanguageId = "en-US",
        UserLocaleId = "en-US",
        Keyboard1Id = "00000409",
        Keyboard2Id = "",
        Keyboard3Id = "",
        GeoId = "244",
        AccountMode = "interactiveMs",
        AutoLogonMode = "own",
        ComputerNameMode = "random",
        TimeZoneMode = "implicit",
        WifiMode = "interactive",
        PESettingsMode = "default",
        EditionMode = "interactive",
        BypassRequirementsCheck = true,
        UseConfigurationSet = false,
        TargetDiskMode = "generated",
        PartitionMode = "unattended",
        InstallFromMode = "edition",
        InstallFromEditionId = "pro",
        PagingMode = "automatic",
        ExpressSettings = "disableAll",
        HideFiles = "Hidden",
        TaskbarSearch = "Box"
    };

    private static SettingsModel CreateMinimal()
    {
        var model = CreateSiteDefault();
        model.AccountMode = "interactiveLocal";
        model.ComputerNameMode = "prompt";
        model.WifiMode = "skip";
        return model;
    }

    private static SettingsModel CreateOneUser()
    {
        var model = new SettingsModel
        {
            AccountMode = "unattended",
            AutoLogonMode = "own",
            ComputerNameMode = "random",
            TimeZoneMode = "explicit",
            TimeZoneId = "Russian Standard Time",
            PESettingsMode = "default",
            EditionMode = "interactive",
            TargetDiskMode = "generated",
            PartitionMode = "unattended",
            PartitionLayout = "GPT",
            RecoveryMode = "Partition",
            InstallFromMode = "interactive",
            PagingMode = "automatic"
        };
        model.Accounts.Clear();
        model.Accounts.Add(new AccountModel
        {
            Name = "User",
            DisplayName = "Пользователь",
            Password = "",
            Group = "Administrators"
        });
        return model;
    }
}

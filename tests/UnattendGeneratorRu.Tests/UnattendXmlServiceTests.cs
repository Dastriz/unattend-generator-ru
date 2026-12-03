using System.Xml;
using UnattendGeneratorRu.Core;

namespace UnattendGeneratorRu.Tests;

public sealed class UnattendXmlServiceTests
{
    private readonly Catalog _catalog = new();
    private readonly UnattendXmlService _service;

    public UnattendXmlServiceTests()
    {
        _service = new UnattendXmlService(_catalog);
    }

    private SettingsModel Prepare(SettingsModel? model = null)
    {
        model ??= new SettingsModel();
        SettingsInitializer.Apply(model, _catalog);
        return model;
    }

    [Fact]
    public void DefaultSettings_GenerateWellFormedXml_WithSnapshotMarker()
    {
        string xml = _service.Generate(Prepare());

        Assert.Contains("UGRU:1:", xml);
        XmlDocument document = new();
        document.LoadXml(xml);
        Assert.NotNull(document.DocumentElement);
        Assert.Contains("urn:schemas-microsoft-com:unattend", xml);
    }

    [Fact]
    public void EveryPreset_GeneratesXml()
    {
        foreach (PresetInfo preset in Presets.All)
        {
            string xml = _service.Generate(Prepare(Presets.Create(preset.Id, _catalog)));
            Assert.False(string.IsNullOrWhiteSpace(xml), preset.Name);
            XmlDocument document = new();
            document.LoadXml(xml);
        }
    }

    [Fact]
    public void Snapshot_RestoresSettingsExactly()
    {
        SettingsModel original = Prepare();
        original.ComputerNameMode = "custom";
        original.ComputerName = "TEST-PC";
        original.Accounts[0].Name = "Tester";
        original.Accounts[0].DisplayName = "Тестовый пользователь";
        original.DisableUac = true;
        original.EffectsMode = "custom";
        original.Effects[0].Enabled = false;
        original.Bloatwares[0].Selected = true;

        ImportResult result = _service.Import(_service.Generate(original));

        Assert.True(result.Exact);
        Assert.Empty(result.Warnings);
        Assert.Equal("TEST-PC", result.Settings.ComputerName);
        Assert.Equal("Tester", result.Settings.Accounts[0].Name);
        Assert.True(result.Settings.DisableUac);
        Assert.False(result.Settings.Effects[0].Enabled);
        Assert.True(result.Settings.Bloatwares[0].Selected);
    }

    [Fact]
    public void ForeignXml_ImportsBasicValues_WithWarning()
    {
        const string xml = """
            <?xml version="1.0" encoding="utf-8"?>
            <unattend xmlns="urn:schemas-microsoft-com:unattend">
              <settings pass="specialize">
                <component name="Microsoft-Windows-Shell-Setup" processorArchitecture="amd64"
                           publicKeyToken="31bf3856ad364e35" language="neutral" versionScope="nonSxS">
                  <ComputerName>FOREIGN-PC</ComputerName>
                  <TimeZone>Russian Standard Time</TimeZone>
                </component>
              </settings>
            </unattend>
            """;

        ImportResult result = _service.Import(xml);

        Assert.False(result.Exact);
        Assert.NotEmpty(result.Warnings);
        Assert.Equal("FOREIGN-PC", result.Settings.ComputerName);
        Assert.Equal("Russian Standard Time", result.Settings.TimeZoneId);
    }

    [Fact]
    public void Initializer_FillsUiLists()
    {
        SettingsModel model = Prepare();

        Assert.NotEmpty(model.Accounts);
        Assert.NotEmpty(model.Bloatwares);
        Assert.All(model.Effects, effect => Assert.True(effect.Enabled));
        Assert.All(model.DesktopIcons, icon => Assert.False(string.IsNullOrEmpty(icon.Name)));
        Assert.All(model.StartFolders, folder => Assert.False(string.IsNullOrEmpty(folder.Name)));
    }

    [Fact]
    public void SiteUrl_RestoresFullConfiguration()
    {
        const string url = SiteUrlImporter.UrlPrefix +
            "LanguageMode=Unattended&UILanguage=ru-RU&Locale=ru-RU&Keyboard=00000419" +
            "&UseKeyboard2=true&Locale2=en-US&Keyboard2=00000409&GeoLocation=203" +
            "&PEMode=Generated&WindowsEditionMode=Generic&WindowsEdition=pro" +
            "&BypassRequirementsCheck=true&ProcessorArchitecture=amd64&ProcessorArchitecture=x86" +
            "&InstallFromMode=Edition&InstallFromEdition=pro" +
            "&PartitionMode=Unattended&PartitionLayout=GPT&RecoveryMode=Partition" +
            "&SystemSize=300&RecoverySize=1000" +
            "&TargetDiskMode=Generated&TargetDiskNoPartitions=true&TargetDiskInterfaceType=true" +
            "&TargetDiskMediaType=true&TargetDiskSize=true&TargetDiskMinSize=120&TargetDiskMaxSize=2000" +
            "&TargetDiskIndex=true&TargetDisk=1" +
            "&PagingFileMode=Custom&InitPagingFileSize=2048&MaxPagingFileSize=8192" +
            "&UserAccountMode=Unattended&AccountName0=Admin&AccountDisplayName0=%D0%90%D0%B4%D0%BC%D0%B8%D0%BD" +
            "&AccountPassword0=secret&AccountGroup0=Administrators&AutoLogonMode=Own&ObscurePasswords=true" +
            "&ComputerNameMode=Custom&ComputerName=PC-TEST&TimeZoneMode=Explicit&TimeZone=Russian+Standard+Time" +
            "&WifiMode=Unattended&WifiName=Home&WifiPassword=pass&WifiAuthentication=WPA2PSK" +
            "&ExpressSettings=DisableAll&LockKeysMode=Configure&NumLockInitial=On" +
            "&StickyKeysMode=Custom&StickyKeysIndicator=true" +
            "&ColorMode=Custom&SystemColorTheme=Dark&AppsColorTheme=Light&AccentColor=%231BAaff" +
            "&AccentColorOnStart=true&AccentColorOnBorders=true&EnableTransparency=true" +
            "&WallpaperMode=Solid&WallpaperColor=%23101820" +
            "&DesktopIconsMode=Custom&IconThisPC=true&IconRecycleBin=true" +
            "&StartFoldersMode=Custom&StartFolderSettings=true" +
            "&EffectsMode=Custom&ControlAnimations=true&DropShadow=true" +
            "&Remove3DViewer=true&RemoveBingSearch=true" +
            "&SystemScript0=Write-Host+hi&SystemScriptType0=Ps1" +
            "&Component0=Microsoft-Windows-Shell-Setup-specialize&ComponentContent0=%3CRunSynchronous%2F%3E" +
            "&CoreIsolationMode=Disabled&HideFiles=None&TaskbarSearch=Hide&UnknownSetting=1";

        string xml = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <unattend xmlns="urn:schemas-microsoft-com:unattend">
              <!--{url}-->
            </unattend>
            """;

        ImportResult result = _service.Import(xml);
        SettingsModel model = result.Settings;

        Assert.True(result.Exact);
        Assert.Contains(result.Warnings, warning => warning.Contains("UnknownSetting"));
        Assert.Equal("unattended", model.LanguageMode);
        Assert.Equal("00000409", model.Keyboard2Id);
        Assert.Equal("en-US", model.UserLocale2Id);
        Assert.Equal("generate", model.PESettingsMode);
        Assert.Equal("unattended", model.EditionMode);
        Assert.Equal("pro", model.EditionId);
        Assert.True(model.Architectures.First(a => a.Id == "amd64").Enabled);
        Assert.True(model.Architectures.First(a => a.Id == "x86").Enabled);
        Assert.False(model.Architectures.First(a => a.Id == "arm64").Enabled);
        Assert.True(model.CheckDiskSize);
        Assert.Equal(120, model.MinSizeGiB);
        Assert.Equal(2000, model.MaxSizeGiB);
        Assert.True(model.CheckDiskIndex);
        Assert.Equal(1, model.DiskIndex);
        Assert.Equal("custom", model.PagingMode);
        Assert.Equal(2048, model.PagingInitial);
        Assert.Single(model.Accounts);
        Assert.Equal("Admin", model.Accounts[0].Name);
        Assert.Equal("own", model.AutoLogonMode);
        Assert.Equal("PC-TEST", model.ComputerName);
        Assert.Equal("parameterized", model.WifiMode);
        Assert.Equal("disableAll", model.ExpressSettings);
        Assert.Equal("On", model.NumLockInitial);
        Assert.True(model.StickyKeys.First(k => k.Id == "Indicator").Enabled);
        Assert.Equal("custom", model.ColorMode);
        Assert.Equal("#1BAaff", model.AccentColor);
        Assert.Equal("Light", model.AppsTheme);
        Assert.Equal("#101820", model.WallpaperColor);
        Assert.True(model.DesktopIcons.First(i => i.Id == "ThisPC").Enabled);
        Assert.False(model.DesktopIcons.First(i => i.Id == "Documents").Enabled);
        Assert.True(model.StartFolders.First(f => f.Id == "Settings").Enabled);
        Assert.True(model.Effects.First(e => e.Name == "ControlAnimations").Enabled);
        Assert.False(model.Effects.First(e => e.Name == "MenuAnimation").Enabled);
        Assert.True(model.Bloatwares.First(b => b.Id == "Remove3DViewer").Selected);
        Assert.True(model.Bloatwares.First(b => b.Id == "RemoveBingSearch").Selected);
        Assert.False(model.Bloatwares.First(b => b.Id == "RemoveTeams").Selected);
        Assert.Single(model.Scripts);
        Assert.Equal("System", model.Scripts[0].Phase);
        Assert.Single(model.Components);
        Assert.Equal("Microsoft-Windows-Shell-Setup", model.Components[0].Id);
        Assert.Equal("specialize", model.Components[0].Pass);
        Assert.True(model.DisableCoreIsolation);
        Assert.Equal("None", model.HideFiles);
        Assert.Equal("Hide", model.TaskbarSearch);
    }

    [Fact]
    public void SiteUrl_GeneratesXmlFromImportedSettings()
    {
        const string url = SiteUrlImporter.UrlPrefix +
            "LanguageMode=Unattended&UILanguage=ru-RU&Locale=ru-RU&Keyboard=00000419&GeoLocation=203" +
            "&PEMode=Generated&WindowsEditionMode=Generic&WindowsEdition=pro" +
            "&InstallFromMode=Edition&InstallFromEdition=pro" +
            "&PartitionMode=Unattended&PartitionLayout=GPT&RecoveryMode=Partition" +
            "&TargetDiskMode=Generated&TargetDiskSize=true&TargetDiskMinSize=100&TargetDiskMaxSize=4000" +
            "&TargetDiskIndex=true&TargetDisk=0&UserAccountMode=Unattended" +
            "&AccountName0=Admin&AccountGroup0=Administrators&AutoLogonMode=Own";

        string xml = $"<?xml version=\"1.0\"?><unattend><!--{url}--></unattend>";
        SettingsModel model = _service.Import(xml).Settings;

        string generated = _service.Generate(model);
        XmlDocument document = new();
        document.LoadXml(generated);
        Assert.Contains("UGRU:1:", generated);
    }

    [Fact]
    public void EmbeddedScripts_ExpandReplacesTokens()
    {
        string expanded = EmbeddedScripts.Expand("before {{UGRU:WALLPAPER}} middle {{UGRU:LOCKSCREEN}} after");

        Assert.DoesNotContain("{{UGRU:", expanded);
        Assert.Contains("FromBase64String", expanded);
        Assert.True(expanded.Length > 100_000);
    }

    [Fact]
    public void AuthorPreset_UsesEmbeddedImagesAndAccent()
    {
        SettingsModel model = Presets.Create("author", _catalog);

        Assert.Equal("#232B16", model.AccentColor);
        Assert.Equal("script", model.WallpaperMode);
        Assert.Equal("script", model.LockScreenMode);
        Assert.Equal(EmbeddedScripts.WallpaperToken, model.WallpaperScript);
        Assert.Equal(EmbeddedScripts.LockScreenToken, model.LockScreenScript);
        Assert.Contains(model.Bloatwares, b => b.Selected);
    }

    [Fact]
    public void InputMethodSettings_GenerateDefaultUserRegistryScripts()
    {
        SettingsModel model = Prepare();
        model.InputMethodOverrideEnabled = true;
        model.InputMethodOverrideLocaleId = "ru-RU";
        model.InputMethodOverrideKeyboardId = "00000419";
        model.InputSwitchHotkey = "ctrlShift";

        string xml = _service.Generate(model);

        Assert.Contains("InputMethodOverride", xml);
        Assert.Contains("0419:00000419", xml);
        Assert.Contains("Keyboard Layout\\Toggle", xml);
        Assert.Contains("/d \"2\"", xml);
    }

    [Fact]
    public void InputMethodSettings_AreAbsentByDefault()
    {
        string xml = _service.Generate(Prepare());

        Assert.DoesNotContain("InputMethodOverride", xml);
        Assert.DoesNotContain("Keyboard Layout\\Toggle", xml);
    }

    [Fact]
    public void BrokenXml_ThrowsConfigurationException()
    {
        Assert.Throws<Schneegans.Unattend.ConfigurationException>(() => _service.Import("<unattend"));
    }
}

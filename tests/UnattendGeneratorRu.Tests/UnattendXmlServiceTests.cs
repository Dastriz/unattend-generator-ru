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
            string xml = _service.Generate(Prepare(Presets.Create(preset.Id)));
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
    public void BrokenXml_ThrowsConfigurationException()
    {
        Assert.Throws<Schneegans.Unattend.ConfigurationException>(() => _service.Import("<unattend"));
    }
}

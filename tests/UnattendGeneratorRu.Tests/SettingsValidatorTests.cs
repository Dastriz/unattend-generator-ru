using UnattendGeneratorRu.Core;

namespace UnattendGeneratorRu.Tests;

public sealed class SettingsValidatorTests
{
    private readonly Catalog _catalog = new();

    private SettingsModel Valid()
    {
        SettingsModel model = new();
        SettingsInitializer.Apply(model, _catalog);
        return model;
    }

    private IReadOnlyList<ValidationIssue> Validate(SettingsModel model) =>
        SettingsValidator.Validate(model, _catalog);

    [Fact]
    public void DefaultSettings_HaveNoIssues()
    {
        Assert.Empty(Validate(Valid()));
    }

    [Fact]
    public void AccountWithoutAdministrator_IsReported()
    {
        SettingsModel model = Valid();
        model.Accounts[0].Group = "Users";

        ValidationIssue issue = Assert.Single(Validate(model));
        Assert.Equal(SettingsValidator.PageAccounts, issue.Page);
        Assert.Contains("администратор", issue.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("bad/name")]
    [InlineData("name.")]
    [InlineData("administrator")]
    [InlineData("слишкомдлинноеимяпользователя")]
    public void InvalidAccountName_IsReported(string name)
    {
        SettingsModel model = Valid();
        model.Accounts[0].Name = name;

        Assert.Contains(Validate(model), issue => issue.Page == SettingsValidator.PageAccounts);
    }

    [Fact]
    public void InvalidComputerName_IsReported()
    {
        SettingsModel model = Valid();
        model.ComputerNameMode = "custom";
        model.ComputerName = "12345";

        ValidationIssue issue = Assert.Single(Validate(model));
        Assert.Equal(SettingsValidator.PageSystem, issue.Page);
    }

    [Fact]
    public void LockoutWindowLongerThanDuration_IsReported()
    {
        SettingsModel model = Valid();
        model.LockoutMode = "custom";
        model.LockoutDuration = 10;
        model.LockoutWindow = 20;

        Assert.Contains(Validate(model), issue => issue.Page == SettingsValidator.PageSystem);
    }

    [Fact]
    public void InvalidProductKey_IsReported_AndLowerCaseIsAccepted()
    {
        SettingsModel model = Valid();
        model.EditionMode = "custom";
        model.ProductKey = "bad";
        Assert.Contains(Validate(model), issue => issue.Page == SettingsValidator.PageInstall);

        model.ProductKey = "vk7jg-nphtm-c97jm-9mpgt-3v66t";
        Assert.DoesNotContain(Validate(model), issue => issue.Page == SettingsValidator.PageInstall);
    }

    [Fact]
    public void InvalidStartPinsJson_IsReported()
    {
        SettingsModel model = Valid();
        model.StartPinsMode = "custom";
        model.StartPinsJson = "{ not json }";

        Assert.Contains(Validate(model), issue => issue.Page == SettingsValidator.PageInterface);
    }

    [Fact]
    public void EmptyComponentXml_IsReported()
    {
        SettingsModel model = Valid();
        model.Components.Add(new ComponentModel { Id = "Microsoft-Windows-Shell-Setup", Pass = "specialize", Xml = "" });

        Assert.Contains(Validate(model), issue => issue.Page == SettingsValidator.PageTweaks);
    }

    [Fact]
    public void SensitiveFilesWithDisabledAutoLogon_IsReported()
    {
        SettingsModel model = Valid();
        model.KeepSensitiveFiles = false;
        model.AutoLogonMode = "none";

        Assert.Contains(Validate(model),
            issue => issue.Message.Contains("чувствительные", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ShortWpa2Password_IsReported()
    {
        SettingsModel model = Valid();
        model.WifiMode = "parameterized";
        model.WifiName = "Home";
        model.WifiPassword = "short";

        Assert.Contains(Validate(model), issue => issue.Page == SettingsValidator.PageWifi);
    }
}

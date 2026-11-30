using System.Windows;

namespace UnattendGeneratorRu.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.Apply(ThemeManager.LoadPreference());
    }
}

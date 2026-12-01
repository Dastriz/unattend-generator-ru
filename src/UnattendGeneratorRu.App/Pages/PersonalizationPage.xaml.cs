using System.Windows;
using System.Windows.Controls;

namespace UnattendGeneratorRu.App.Pages;

public partial class PersonalizationPage : UserControl
{
    public PersonalizationPage()
    {
        InitializeComponent();
    }

    private void WallpaperExample_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.Settings.WallpaperScript = Examples.WallpaperScript;
        }
    }

    private void LockScreenExample_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.Settings.LockScreenScript = Examples.LockScreenScript;
        }
    }
}

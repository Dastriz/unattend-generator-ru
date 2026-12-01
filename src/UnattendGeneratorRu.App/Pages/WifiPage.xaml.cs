using System.Windows;
using System.Windows.Controls;

namespace UnattendGeneratorRu.App.Pages;

public partial class WifiPage : UserControl
{
    public WifiPage()
    {
        InitializeComponent();
    }

    private void WifiExample_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.Settings.WifiXml = Examples.WifiProfileXml;
        }
    }
}

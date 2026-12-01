using System.Windows;
using System.Windows.Controls;

namespace UnattendGeneratorRu.App.Pages;

public partial class SystemPage : UserControl
{
    public SystemPage()
    {
        InitializeComponent();
    }

    private void ComputerNameExample_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.Settings.ComputerNameScript = Examples.ComputerNameScript;
        }
    }
}

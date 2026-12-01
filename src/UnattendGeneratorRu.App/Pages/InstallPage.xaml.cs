using System.Windows;
using System.Windows.Controls;

namespace UnattendGeneratorRu.App.Pages;

public partial class InstallPage : UserControl
{
    public InstallPage()
    {
        InitializeComponent();
    }

    private void PeExample_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.Settings.PEScript = Examples.PeScript;
        }
    }

    private void DiskScriptExample_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.Settings.DiskScript = Examples.TargetDiskScript;
        }
    }

    private void PartitionScriptExample_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.Settings.PartitionScript = Examples.DiskpartScript;
        }
    }
}

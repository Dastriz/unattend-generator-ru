using System.Windows;
using System.Windows.Controls;

namespace UnattendGeneratorRu.App.Pages;

public partial class InterfacePage : UserControl
{
    public InterfacePage()
    {
        InitializeComponent();
    }

    private void PinsExample_Click(object sender, RoutedEventArgs e) => Insert(
        viewModel => viewModel.Settings.StartPinsJson = Examples.StartPinsJson);

    private void TilesExample_Click(object sender, RoutedEventArgs e) => Insert(
        viewModel => viewModel.Settings.StartTilesXml = Examples.StartTilesXml);

    private void TaskbarExample_Click(object sender, RoutedEventArgs e) => Insert(
        viewModel => viewModel.Settings.TaskbarIconsXml = Examples.TaskbarIconsXml);

    private void Insert(Action<MainViewModel> action)
    {
        if (DataContext is MainViewModel viewModel)
        {
            action(viewModel);
        }
    }
}

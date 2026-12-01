using System.Windows;
using System.Windows.Controls;
using UnattendGeneratorRu.Core;

namespace UnattendGeneratorRu.App.Pages;

public partial class ScriptsPage : UserControl
{
    public ScriptsPage()
    {
        InitializeComponent();
    }

    private void AddScript_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.Settings.Scripts.Add(new ScriptModel());
        }
    }

    private void RemoveScript_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel
            && sender is FrameworkElement { DataContext: ScriptModel script })
        {
            viewModel.Settings.Scripts.Remove(script);
        }
    }

    private void ScriptExample_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ScriptModel script })
        {
            script.Content = Examples.Script(script.Phase, script.Type);
        }
    }
}

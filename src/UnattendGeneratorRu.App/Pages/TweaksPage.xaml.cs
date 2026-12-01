using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using UnattendGeneratorRu.Core;

namespace UnattendGeneratorRu.App.Pages;

public partial class TweaksPage : UserControl
{
    public TweaksPage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => InitializeLists();
        Loaded += (_, _) => InitializeLists();
    }

    private void InitializeLists()
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        ComponentCombo.ItemsSource = viewModel.Catalog.Components;
        ApplyBloatwareFilter();
    }

    private void BloatwareSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyBloatwareFilter();

    private void SelectAllBloatware_Click(object sender, RoutedEventArgs e) => SetBloatwareSelection(true);

    private void DeselectAllBloatware_Click(object sender, RoutedEventArgs e) => SetBloatwareSelection(false);

    private void SetBloatwareSelection(bool selected)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }
        foreach (BloatwareModel bloatware in viewModel.Settings.Bloatwares)
        {
            bloatware.Selected = selected;
        }
    }

    private void ApplyBloatwareFilter()
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        ICollectionView view = CollectionViewSource.GetDefaultView(viewModel.Settings.Bloatwares);
        string query = BloatwareSearch.Text.Trim();
        view.Filter = query.Length == 0
            ? null
            : item => item is BloatwareModel bloatware
                && bloatware.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase);
    }

    private void AddComponent_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel
            || ComponentCombo.SelectedItem is not ComponentChoice component
            || ComponentPass.SelectedValue is not string pass)
        {
            return;
        }

        viewModel.Settings.Components.Add(new ComponentModel
        {
            Id = component.Id,
            Pass = pass,
            Xml = ""
        });
    }

    private void RemoveComponent_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel
            && sender is FrameworkElement { DataContext: ComponentModel component })
        {
            viewModel.Settings.Components.Remove(component);
        }
    }

    private void ComponentExample_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ComponentModel component })
        {
            component.Xml = Examples.ComponentXml;
        }
    }
}

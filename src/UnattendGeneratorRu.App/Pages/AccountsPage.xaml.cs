using System.Windows;
using System.Windows.Controls;
using UnattendGeneratorRu.Core;

namespace UnattendGeneratorRu.App.Pages;

public partial class AccountsPage : UserControl
{
    public AccountsPage()
    {
        InitializeComponent();
    }

    private void AddAccount_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        int suffix = 2;
        string name;
        do
        {
            name = $"User{suffix++}";
        }
        while (viewModel.Settings.Accounts.Any(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase)));

        viewModel.Settings.Accounts.Add(new AccountModel
        {
            Name = name,
            DisplayName = $"Пользователь {suffix - 2}",
            Group = "Users"
        });
    }

    private void RemoveAccount_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel
            && sender is FrameworkElement { DataContext: AccountModel account })
        {
            viewModel.Settings.Accounts.Remove(account);
        }
    }
}

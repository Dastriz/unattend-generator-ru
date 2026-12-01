using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Schneegans.Unattend;
using UnattendGeneratorRu.App.Pages;
using UnattendGeneratorRu.Core;

namespace UnattendGeneratorRu.App;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private string? _lastExportPath;
    private readonly UserControl[] _pages;
    private readonly DispatcherTimer _validationTimer;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;

        PresetCombo.ItemsSource = Presets.All;
        PresetCombo.SelectedIndex = 0;

        _pages =
        [
            new LanguagePage(),
            new AccountsPage(),
            new SystemPage(),
            new WifiPage(),
            new InstallPage(),
            new TweaksPage(),
            new InterfacePage(),
            new PersonalizationPage(),
            new ScriptsPage(),
            new AboutPage()
        ];
        PageHost.Content = _pages[0];
        ThemeButton.Content = ThemeManager.IsDark ? "Светлая тема" : "Тёмная тема";

        WindowPlacement.Restore(this);
        SourceInitialized += (_, _) => NativeTheme.Apply(this, ThemeManager.IsDark);
        Closing += (_, _) => WindowPlacement.Save(this);

        _validationTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        _validationTimer.Tick += (_, _) => RefreshValidationBadge();
        _validationTimer.Start();
        RefreshValidationBadge();
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        ThemeManager.Apply(!ThemeManager.IsDark);
        ThemeButton.Content = ThemeManager.IsDark ? "Светлая тема" : "Тёмная тема";
        NativeTheme.Apply(this, ThemeManager.IsDark);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.F:
                SearchBox.Focus();
                SearchBox.SelectAll();
                e.Handled = true;
                break;
            case Key.S:
                Export_Click(this, new RoutedEventArgs());
                e.Handled = true;
                break;
            case Key.O:
                Import_Click(this, new RoutedEventArgs());
                e.Handled = true;
                break;
        }
    }

    private void Nav_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PageHost is null || _pages is null || Nav.SelectedIndex < 0 || Nav.SelectedIndex >= _pages.Length)
        {
            return;
        }
        PageHost.Content = _pages[Nav.SelectedIndex];
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        bool empty = string.IsNullOrWhiteSpace(SearchBox.Text);
        SearchPlaceholder.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;

        if (!empty && SearchBox.Text.Trim().Length >= 2)
        {
            IReadOnlyList<SearchEntry> results = _viewModel.Search(SearchBox.Text);
            SearchResults.ItemsSource = results;
            SearchResults.Visibility = results.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchEmpty.Visibility = results.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        else
        {
            SearchResults.ItemsSource = null;
            SearchResults.Visibility = Visibility.Collapsed;
            SearchEmpty.Visibility = Visibility.Collapsed;
        }
    }

    private void Search_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && SearchResults.Items.Count > 0)
        {
            SelectSearchEntry((SearchEntry)SearchResults.Items[0]);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            SearchBox.Clear();
        }
    }

    private void SearchResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SearchResults.SelectedItem is SearchEntry entry)
        {
            SelectSearchEntry(entry);
        }
    }

    private void SelectSearchEntry(SearchEntry entry)
    {
        Nav.SelectedIndex = entry.Page;
        SearchBox.Clear();
        SearchResults.Visibility = Visibility.Collapsed;
        _viewModel.Status = $"Найдено: {entry.Title}";
        Nav.Focus();
    }

    private void PresetApply_Click(object sender, RoutedEventArgs e)
    {
        if (PresetCombo.SelectedValue is not string id)
        {
            return;
        }

        string name = Presets.All.First(x => x.Id == id).Name;
        if (MessageBox.Show(
                $"Заменить все текущие настройки пресетом «{name}»?",
                "Применить пресет",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }

        _viewModel.Replace(Presets.Create(id, _viewModel.Catalog));
        _viewModel.Status = $"Применён пресет «{name}»";
        RefreshValidationBadge();
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new()
        {
            Title = "Импорт autounattend.xml",
            Filter = "Файлы XML (*.xml)|*.xml|Все файлы (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            ImportResult result = _viewModel.Xml.Import(File.ReadAllText(dialog.FileName));
            _viewModel.Replace(result.Settings);

            if (result.Exact)
            {
                _viewModel.Status = $"Импортировано: {Path.GetFileName(dialog.FileName)}";
                string message = "Все настройки восстановлены из файла.";
                if (result.Warnings.Count > 0)
                {
                    message += "\n\n" + string.Join("\n", result.Warnings);
                }
                MessageBox.Show(this, message, "Импорт", MessageBoxButton.OK,
                    result.Warnings.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
            }
            else
            {
                _viewModel.Status = $"Импортированы базовые параметры: {Path.GetFileName(dialog.FileName)}";
                MessageBox.Show(
                    this,
                    string.Join("\n\n", result.Warnings),
                    "Импорт",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            RefreshValidationBadge();
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Не удалось импортировать", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Validate_Click(object sender, RoutedEventArgs e)
    {
        Keyboard.ClearFocus();
        if (!ShowValidationIssues())
        {
            _viewModel.Status = "Настройки корректны";
            MessageBox.Show(this, "Настройки можно сохранять.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private bool ShowValidationIssues()
    {
        IReadOnlyList<ValidationIssue> issues = SettingsValidator.Validate(_viewModel.Settings, _viewModel.Catalog);
        if (issues.Count == 0)
        {
            return false;
        }

        Nav.SelectedIndex = issues[0].Page;
        _viewModel.Status = $"Проверьте настройки: {issues.Count}";
        MessageBox.Show(
            this,
            string.Join("\n\n", issues.Select((issue, index) => $"{index + 1}. {issue.Message}")),
            "Проверьте настройки",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        return true;
    }

    private void RefreshValidationBadge()
    {
        int count = SettingsValidator.Validate(_viewModel.Settings, _viewModel.Catalog).Count;
        if (count > 0)
        {
            ValidateButton.Content = $"Проверить ({count})";
            ValidateButton.Foreground = new SolidColorBrush(Color.FromRgb(0xC2, 0x41, 0x0C));
        }
        else
        {
            ValidateButton.Content = "Проверить";
            ValidateButton.ClearValue(Control.ForegroundProperty);
        }
    }

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsBusy)
        {
            return;
        }

        System.Windows.Input.Keyboard.ClearFocus();

        if (ShowValidationIssues())
        {
            return;
        }

        string initialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (!Directory.Exists(initialDirectory))
        {
            initialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        SaveFileDialog dialog = new()
        {
            Title = "Сохранить autounattend.xml",
            FileName = "autounattend.xml",
            DefaultExt = ".xml",
            Filter = "Файлы XML (*.xml)|*.xml",
            InitialDirectory = initialDirectory,
            RestoreDirectory = true,
            AddExtension = true,
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        string path = dialog.FileName;
        _viewModel.IsBusy = true;
        _viewModel.Status = "Сохранение XML…";
        try
        {
            SettingsModel settings = _viewModel.Settings;
            await Task.Run(() =>
            {
                string xml = _viewModel.Xml.Generate(settings);
                File.WriteAllText(path, xml, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            });

            _lastExportPath = path;
            OpenFolderButton.Visibility = Visibility.Visible;
            _viewModel.Status = $"Сохранено: {path}";
            MessageBox.Show(
                this,
                $"Файл сохранён:\n{path}\n\nСкопируйте его в корень установочной флешки.",
                "Готово",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (ConfigurationException exception)
        {
            MessageBox.Show(this, exception.Message, "Проверьте настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Не удалось сохранить", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _viewModel.IsBusy = false;
        }
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_lastExportPath) || !File.Exists(_lastExportPath))
        {
            return;
        }

        Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_lastExportPath}\"")
        {
            UseShellExecute = true
        });
    }

    private async void Updates_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.IsBusy = true;
        _viewModel.Status = "Проверка обновлений…";
        try
        {
            Task<UpdateCheckResult> releaseTask = _viewModel.Updates.CheckAsync();
            Task<UpstreamCheckResult> upstreamTask = _viewModel.Updates.CheckUpstreamAsync();
            await Task.WhenAll(releaseTask, upstreamTask);

            UpdateCheckResult release = await releaseTask;
            UpstreamCheckResult upstream = await upstreamTask;

            string text = $"{release.Message}\n\nБиблиотека Schneegans: {upstream.Message}";
            if (release.Status != UpdateStatus.Available || release.Update is not { } update)
            {
                MessageBox.Show(this, text, "Обновления", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show(
                    this,
                    text + "\n\nСкачать и установить обновление сейчас?",
                    "Доступно обновление",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            Progress<double> progress = new(value => _viewModel.Status = $"Загрузка обновления… {value:P0}");
            await _viewModel.Updates.DownloadAsync(update, progress);

            MessageBox.Show(
                this,
                "Обновление загружено. Приложение закроется и запустится заново с новой версией.",
                "Обновление",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Application.Current.Shutdown();
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Не удалось обновить", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _viewModel.IsBusy = false;
            _viewModel.Status = "Готово";
        }
    }
}

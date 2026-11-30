using System.IO;
using System.Text.Json;
using System.Windows;

namespace UnattendGeneratorRu.App;

/// <summary>Сохраняет размер и положение окна между запусками.</summary>
public static class WindowPlacement
{
    private static readonly string StatePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "UnattendGeneratorRu",
        "window.json");

    private sealed class PlacementState
    {
        public double Left { get; set; }
        public double Top { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public bool Maximized { get; set; }
    }

    public static void Restore(Window window)
    {
        try
        {
            if (!File.Exists(StatePath))
            {
                return;
            }

            PlacementState? state = JsonSerializer.Deserialize<PlacementState>(File.ReadAllText(StatePath));
            if (state == null || state.Width < window.MinWidth || state.Height < window.MinHeight)
            {
                return;
            }

            double left = SystemParameters.VirtualScreenLeft;
            double top = SystemParameters.VirtualScreenTop;
            double right = left + SystemParameters.VirtualScreenWidth;
            double bottom = top + SystemParameters.VirtualScreenHeight;
            bool visible = state.Left + state.Width > left + 80
                && state.Left < right - 80
                && state.Top + state.Height > top + 60
                && state.Top < bottom - 60;
            if (!visible)
            {
                return;
            }

            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = state.Left;
            window.Top = state.Top;
            window.Width = state.Width;
            window.Height = state.Height;
            if (state.Maximized)
            {
                window.WindowState = WindowState.Maximized;
            }
        }
        catch (Exception)
        {
            // Испорченный файл состояния не должен мешать запуску.
        }
    }

    public static void Save(Window window)
    {
        try
        {
            Rect bounds = window.WindowState == WindowState.Normal
                ? new Rect(window.Left, window.Top, window.Width, window.Height)
                : window.RestoreBounds;
            if (bounds.IsEmpty || bounds.Width < window.MinWidth || bounds.Height < window.MinHeight)
            {
                return;
            }

            string? directory = Path.GetDirectoryName(StatePath);
            if (directory != null)
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(StatePath, JsonSerializer.Serialize(new PlacementState
            {
                Left = bounds.Left,
                Top = bounds.Top,
                Width = bounds.Width,
                Height = bounds.Height,
                Maximized = window.WindowState == WindowState.Maximized
            }));
        }
        catch (Exception)
        {
            // Геометрия окна — не критичная настройка.
        }
    }
}

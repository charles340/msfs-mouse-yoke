using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MsfsMouseYoke.UI.ViewModels;

namespace MsfsMouseYoke.UI.Pages;

public partial class SettingsPage : UserControl
{
    public SettingsPage()
    {
        InitializeComponent();
    }

    private MainViewModel? Model => DataContext as MainViewModel;

    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        if (Model is not { } model)
            return;
        var dialog = new OpenFileDialog
        {
            Title = "Choose SimConnect.dll",
            Filter = "SimConnect.dll|SimConnect.dll|All files|*.*",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
            model.Settings.SimConnectPath = dialog.FileName;
    }

    private void OnUseBuiltIn(object sender, RoutedEventArgs e)
    {
        if (Model is { } model)
            model.Settings.SimConnectPath = null;
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        if (Model is not { } model)
            return;
        var answer = MessageBox.Show(Window.GetWindow(this),
            "Put every setting back to its default? Your activation button is kept, and mouse button actions are removed.",
            "Reset all settings", MessageBoxButton.OKCancel, MessageBoxImage.Question);
        if (answer == MessageBoxResult.OK)
            model.Settings.ResetToDefaults();
    }

    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        if (Model is { } model)
            Shell.Open(model.SettingsFolder);
    }
}

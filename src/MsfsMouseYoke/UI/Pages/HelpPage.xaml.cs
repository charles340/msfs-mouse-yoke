using System.Windows;
using System.Windows.Controls;
using MsfsMouseYoke.UI.ViewModels;

namespace MsfsMouseYoke.UI.Pages;

public partial class HelpPage : UserControl
{
    private const string ProjectUrl = "https://github.com/charles340/msfs-mouse-yoke";

    public HelpPage()
    {
        InitializeComponent();
    }

    private void OnProjectPage(object sender, RoutedEventArgs e) => Shell.Open(ProjectUrl);

    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
            Shell.Open(model.SettingsFolder);
    }
}

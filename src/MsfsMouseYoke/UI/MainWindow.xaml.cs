using System.Windows;
using MsfsMouseYoke.UI.Pages;
using MsfsMouseYoke.UI.ViewModels;

namespace MsfsMouseYoke.UI;

public partial class MainWindow : Window
{
    private readonly MainViewModel _model;
    private readonly HomePage _home = new();
    private readonly ButtonsPage _buttons = new();
    private readonly SettingsPage _settings = new();
    private readonly HelpPage _help = new();

    internal MainWindow(MainViewModel model)
    {
        _model = model;
        InitializeComponent();
        DataContext = model;
        _home.ChangeActivationRequested += (_, _) => NavSettings.IsChecked = true;
        NavHome.IsChecked = true;
    }

    /// <summary>Raised when minimizing sent the window to the notification area.</summary>
    public event EventHandler? HiddenToTray;

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState == WindowState.Minimized && _model.Settings.MinimizeToTray)
        {
            Hide();
            HiddenToTray?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Shows the window again from the notification area or a second launch.</summary>
    public void Restore()
    {
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
        // Windows only lets a program steal the foreground in some cases; a
        // brief topmost flip brings the window up in the others.
        Topmost = true;
        Topmost = false;
        Focus();
    }

    private void OnNavigate(object sender, RoutedEventArgs e)
    {
        PageHost.Content = sender switch
        {
            _ when sender == NavButtons => _buttons,
            _ when sender == NavSettings => _settings,
            _ when sender == NavHelp => _help,
            _ => _home,
        };
    }
}

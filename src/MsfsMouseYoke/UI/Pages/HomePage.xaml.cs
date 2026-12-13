using System.Windows;
using System.Windows.Controls;
using MsfsMouseYoke.UI.ViewModels;

namespace MsfsMouseYoke.UI.Pages;

public partial class HomePage : UserControl
{
    public HomePage()
    {
        InitializeComponent();
    }

    /// <summary>The activation button lives on the settings page.</summary>
    public event EventHandler? ChangeActivationRequested;

    private void OnChangeActivation(object sender, RoutedEventArgs e) =>
        ChangeActivationRequested?.Invoke(this, EventArgs.Empty);

    private void OnCenter(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel model)
            model.Engine.CenterControls();
    }
}

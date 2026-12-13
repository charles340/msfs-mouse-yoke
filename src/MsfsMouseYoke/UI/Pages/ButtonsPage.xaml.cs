using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.UI.ViewModels;

namespace MsfsMouseYoke.UI.Pages;

public partial class ButtonsPage : UserControl
{
    private ButtonAction? _editing;

    public ButtonsPage()
    {
        InitializeComponent();
        EditAction.ItemsSource = SimEventCatalog.Common;
    }

    private SettingsViewModel? Settings => (DataContext as MainViewModel)?.Settings;

    private void OnAdd(object sender, RoutedEventArgs e) => OpenEditor(null);

    private void OnEdit(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: ButtonActionItem item })
            OpenEditor(item.Action);
    }

    private void OnRemove(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: ButtonActionItem item } && Settings is { } settings)
        {
            if (ReferenceEquals(item.Action, _editing))
                CloseEditor();
            settings.RemoveAction(item.Action);
        }
    }

    private void OpenEditor(ButtonAction? action)
    {
        _editing = action;
        EditorTitle.Text = action is null ? "New button" : "Change button";
        EditTrigger.Value = action?.Trigger ?? InputBinding.None;
        EditAction.Text = action?.Action ?? "";
        EditParameter.Text = (action?.Parameter ?? 0).ToString(CultureInfo.InvariantCulture);
        EditRepeat.IsChecked = action?.RepeatWhileHeld ?? false;
        EditorError.Visibility = Visibility.Collapsed;
        UpdateActionHint();
        Editor.Visibility = Visibility.Visible;
        AddButton.IsEnabled = false;
        Editor.BringIntoView();
    }

    private void CloseEditor()
    {
        _editing = null;
        Editor.Visibility = Visibility.Collapsed;
        AddButton.IsEnabled = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => CloseEditor();

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (Settings is not { } settings)
            return;

        var trigger = EditTrigger.Value;
        string name = ActionName();
        string? problem = null;

        if (trigger.Kind != BindingKind.Mouse)
            problem = "Click the mouse button box, then press the button to use.";
        else if (trigger is { Button: MouseButton.Left, Modifiers: KeyModifiers.None })
            problem = "The left button on its own is kept for clicking in the cockpit. Hold Ctrl, Shift or Alt with it, or pick another button.";
        else if (!SimEventCatalog.IsValidAction(name))
            problem = name.Length == 0
                ? "Pick a simulator event from the list or type its name."
                : $"\"{name}\" is not a valid event name. Event names look like GEAR_TOGGLE.";
        else if (!uint.TryParse(EditParameter.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out _))
            problem = "The value has to be a whole number of 0 or more.";
        else if (settings.Current.ButtonActions.Any(a => !ReferenceEquals(a, _editing) && a.Trigger == trigger))
            problem = trigger.Describe() + " already has a job. Change that one instead.";

        if (problem is not null)
        {
            EditorError.Text = problem;
            EditorError.Visibility = Visibility.Visible;
            return;
        }

        // Simulator event names are upper case; app actions keep their own spelling.
        if (!AppActions.IsAppAction(name))
            name = name.ToUpperInvariant();

        settings.SaveAction(_editing, new ButtonAction
        {
            Trigger = trigger,
            Action = name,
            Parameter = uint.Parse(EditParameter.Text.Trim(), CultureInfo.InvariantCulture),
            RepeatWhileHeld = EditRepeat.IsChecked == true,
        });
        CloseEditor();
    }

    private void OnActionTextChanged(object sender, RoutedEventArgs e) => UpdateActionHint();

    private void OnActionSelectionChanged(object sender, SelectionChangedEventArgs e) =>
        Dispatcher.BeginInvoke(UpdateActionHint);

    private string ActionName() =>
        (EditAction.SelectedItem is SimEventInfo info && EditAction.Text == info.Name ? info.Name : EditAction.Text).Trim();

    private void UpdateActionHint()
    {
        string name = ActionName();
        ActionHint.Text = SimEventCatalog.Describe(name)
            ?? (name.Length == 0
                ? "Pick from the list or type a SimConnect event name."
                : SimEventCatalog.IsValidAction(name) ? "Sent to the simulator as typed." : "Event names use letters, digits and underscores.");
    }
}

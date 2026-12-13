using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace MsfsMouseYoke.UI.Controls;

/// <summary>
/// One line on a settings list: a title and a short description on the
/// left, the control that changes the setting on the right. The look comes
/// from the style in Theme.xaml.
/// </summary>
public sealed class SettingRow : ContentControl
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(SettingRow),
        new PropertyMetadata(null, (d, _) => ((SettingRow)d).NameContent()));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingRow));

    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        NameContent();
    }

    /// <summary>
    /// A switch or slider on its own has no label, so screen readers would
    /// announce nothing useful. Give it the row's title unless it has a name.
    /// </summary>
    private void NameContent()
    {
        if (Content is not DependencyObject control || string.IsNullOrEmpty(Title))
            return;
        if (control is Panel panel)
        {
            foreach (UIElement child in panel.Children)
            {
                if (child is Control)
                    SetNameIfMissing(child);
            }
            return;
        }
        SetNameIfMissing(control);
    }

    private void SetNameIfMissing(DependencyObject control)
    {
        if (string.IsNullOrEmpty(AutomationProperties.GetName(control)))
            AutomationProperties.SetName(control, Title);
    }
}

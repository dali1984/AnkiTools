namespace AnkiTools.Desktop;

using System.Windows;
using System.Windows.Controls;

public sealed class BatchReportWindow : Window
{
    public BatchReportWindow(string text)
    {
        Title = "Bilan du vocabulaire";
        Width = 720;
        Height = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new DockPanel { Margin = new Thickness(16) };
        var close = new Button { Content = "Fermer", IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0), Padding = new Thickness(16, 5, 16, 5) };
        DockPanel.SetDock(close, Dock.Bottom);
        panel.Children.Add(close);
        panel.Children.Add(new TextBox { Text = text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = panel;
    }
}

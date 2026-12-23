namespace AnkiTools.Desktop;

using System.Windows;

public partial class PreviewWindow : Window
{
    public PreviewWindow(string text)
    {
        InitializeComponent();
        PreviewText.Text = text;
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}

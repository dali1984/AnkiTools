namespace AnkiTools.Desktop;

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Windows;
using AnkiTools.Infrastructure.AnkiConnect;

public partial class SettingsWindow : Window
{
    private readonly ObservableCollection<string> _decks;
    private bool _loadingDecks;
    public DesktopSettings? SavedSettings { get; private set; }

    public SettingsWindow(DesktopSettings settings)
    {
        InitializeComponent();
        _decks = new ObservableCollection<string>(settings.Decks);
        DeckList.ItemsSource = _decks;
        DefaultDeckBox.ItemsSource = _decks;
        DefaultDeckBox.SelectedItem = settings.DefaultDeck;
        DefaultLevelBox.ItemsSource = new[] { "A1", "A2", "B1", "B2", "C1", "C2" };
        DefaultLevelBox.SelectedItem = settings.DefaultLevel;
        if (DefaultLevelBox.SelectedItem is null) DefaultLevelBox.SelectedItem = "A1";
        UrlBox.Text = settings.AnkiConnectUrl;
        ImageModelBox.Text = settings.ImageModel;
        DefaultImagesCheck.IsChecked = settings.ImagesByDefault;
        SyncCheck.IsChecked = settings.SyncAfterAdd;
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var name = DeckNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) { MessageBox.Show(this, "Saisissez un nom de paquet."); return; }
        if (_decks.Contains(name, StringComparer.Ordinal)) { MessageBox.Show(this, "Ce paquet est déjà dans la liste."); return; }
        _decks.Add(name);
        if (DefaultDeckBox.SelectedItem is null) DefaultDeckBox.SelectedItem = name;
        DeckNameBox.Clear();
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (DeckList.SelectedItem is string name) _decks.Remove(name);
        if (DefaultDeckBox.SelectedItem is null && _decks.Count > 0) DefaultDeckBox.SelectedIndex = 0;
    }

    private async void Fetch_Click(object sender, RoutedEventArgs e)
    {
        _loadingDecks = true;
        SettingsContent.IsEnabled = false;
        try
        {
            var url = UrlBox.Text.Trim();
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("Adresse AnkiConnect invalide.");
            using var client = new HttpClient();
            var decks = await new AnkiConnectService(client, url).GetDeckNamesAsync();
            foreach (var name in decks.OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase))
                if (!_decks.Contains(name, StringComparer.Ordinal)) _decks.Add(name);
            if (DefaultDeckBox.SelectedItem is null && _decks.Count > 0) DefaultDeckBox.SelectedIndex = 0;
            MessageBox.Show(this, $"{decks.Count} paquet(s) trouvés dans Anki.", "AnkiTools");
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or ArgumentException or System.Text.Json.JsonException or TaskCanceledException)
        {
            MessageBox.Show(this, $"Impossible de charger les paquets : {ex.Message}", "AnkiTools", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { SettingsContent.IsEnabled = true; _loadingDecks = false; }
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!_loadingDecks) return;
        e.Cancel = true;
        MessageBox.Show(this, "Le chargement des paquets est en cours. Attendez sa fin avant de fermer la configuration.");
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var url = UrlBox.Text.Trim();
        var model = ImageModelBox.Text.Trim();
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || string.IsNullOrWhiteSpace(model))
        {
            MessageBox.Show(this, "Renseignez une adresse AnkiConnect HTTP(S) valide et un modèle d'image.");
            return;
        }
        if (_decks.Count > 0 && DefaultDeckBox.SelectedItem is not string)
        {
            MessageBox.Show(this, "Choisissez un paquet par défaut.");
            return;
        }
        var result = new DesktopSettings
        {
            Decks = _decks.ToList(), DefaultDeck = DefaultDeckBox.SelectedItem as string ?? "",
            DefaultLevel = DefaultLevelBox.SelectedItem as string ?? "A1", AnkiConnectUrl = url,
            ImageModel = model, ImagesByDefault = DefaultImagesCheck.IsChecked == true, SyncAfterAdd = SyncCheck.IsChecked == true
        };
        try { result.Save(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            MessageBox.Show(this, $"Impossible d'enregistrer la configuration : {ex.Message}", "AnkiTools", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        SavedSettings = result;
        DialogResult = true;
    }
}

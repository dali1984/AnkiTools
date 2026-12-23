namespace AnkiTools.Desktop;

using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows;
using AnkiTools.Domain.Models;

public partial class MainWindow : Window
{
    private DesktopSettings _settings = new();
    private bool _busy;

    public MainWindow()
    {
        InitializeComponent();
        LevelBox.ItemsSource = new[] { "A1", "A2", "B1", "B2", "C1", "C2" };
        VocabularyCountBox.ItemsSource = Enumerable.Range(1, 30).ToArray();
        GrammarCountBox.ItemsSource = Enumerable.Range(1, 30).ToArray();
        VocabularyCountBox.SelectedItem = 5;
        GrammarCountBox.SelectedItem = 10;
        try { _settings = DesktopSettings.Load(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
        {
            MessageBox.Show(this, $"Impossible de lire la configuration : {ex.Message}\nVérifiez le fichier de configuration avant de l'enregistrer à nouveau.", "AnkiTools", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        ApplySettings();
    }

    private void ApplySettings()
    {
        DeckBox.ItemsSource = _settings.Decks.ToArray();
        DeckBox.SelectedItem = _settings.DefaultDeck;
        if (DeckBox.SelectedItem is null && DeckBox.Items.Count > 0) DeckBox.SelectedIndex = 0;
        LevelBox.SelectedItem = _settings.DefaultLevel;
        if (LevelBox.SelectedItem is null) LevelBox.SelectedItem = "A1";
        ImagesCheck.IsChecked = _settings.ImagesByDefault;
        if (DeckBox.Items.Count == 0) StatusText.Text = "Ajoutez vos paquets dans Configuration pour commencer.";
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var window = new SettingsWindow(_settings) { Owner = this };
        if (window.ShowDialog() == true && window.SavedSettings is not null)
        {
            _settings = window.SavedSettings;
            ApplySettings();
            StatusText.Text = "Configuration enregistrée.";
        }
    }

    private void WordMode_Changed(object sender, RoutedEventArgs e)
    {
        if (ManualPanel is null || SuggestedPanel is null) return;
        ManualPanel.Visibility = ManualRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        SuggestedPanel.Visibility = SuggestedRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void VocabularyType_Changed(object sender, RoutedEventArgs e)
    {
        if (ImagesPanel is null) return;
        ImagesPanel.Visibility = SimpleRadio.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void Generate_Click(object sender, RoutedEventArgs e)
    {
        if (DeckBox.SelectedItem is not string deck || LevelBox.SelectedItem is not string level)
        {
            MessageBox.Show(this, "Choisissez un paquet et un niveau. Ajoutez vos paquets dans Configuration si nécessaire.", "AnkiTools");
            return;
        }
        _busy = true;
        FormGrid.IsEnabled = false;
        SettingsButton.IsEnabled = false;
        try
        {
            using var services = new ServiceContext(_settings);
            if (ModeTabs.SelectedIndex == 0) await CreateVocabularyAsync(services, deck, level);
            else await CreateGrammarAsync(services, deck, level);
        }
        catch (Exception ex)
        {
            StatusText.Text = "Opération interrompue. Consultez le message d'erreur.";
            MessageBox.Show(this, ex.Message, "AnkiTools", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { FormGrid.IsEnabled = true; SettingsButton.IsEnabled = true; _busy = false; }
    }

    private static string[] ParseManualWords(string text)
    {
        return text.Split(new[] { ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(word => !string.IsNullOrWhiteSpace(word))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private async Task CreateVocabularyAsync(ServiceContext services, string deck, string level)
    {
        var language = EnglishRadio.IsChecked == true ? AnkiTools.Domain.Models.Language.English : AnkiTools.Domain.Models.Language.German;
        var simple = SimpleRadio.IsChecked == true;
        var images = !simple && ImagesCheck.IsChecked == true;
        IReadOnlyList<string> words;
        if (ManualRadio.IsChecked == true)
        {
            words = ParseManualWords(WordsBox.Text);
            WordsBox.Text = string.Join(Environment.NewLine, words);
            if (words.Count is < 1 or > 30)
                throw new ArgumentException("Saisissez entre 1 et 30 mots ou expressions différents, un par ligne.");
        }
        else
        {
            var count = (int)VocabularyCountBox.SelectedItem;
            var notice = $"Demander {count} mot(s) à l'IA ? Cet appel peut être facturé." + (images ? " La génération des images entraîne aussi des frais supplémentaires." : "");
            if (MessageBox.Show(this, notice, "Génération IA", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) { StatusText.Text = "Annulé : aucune note ajoutée."; return; }
            StatusText.Text = "Vérification du paquet...";
            await services.Validator.ValidateDeckAsync(deck);
            StatusText.Text = "Recherche de mots par l'IA...";
            words = await services.Suggestions.GenerateWordsAsync(language, level,
                string.IsNullOrWhiteSpace(DomainBox.Text) ? null : DomainBox.Text.Trim(), count);
        }
        if (ManualRadio.IsChecked == true) await services.Validator.ValidateDeckAsync(deck);
        var summary = $"Mots pour {deck} :\n\n{string.Join("\n", words)}\n\nNiveau : {level}" +
            (simple ? "\nFiches simples : français au recto, mot au verso, sans image." : images ? "\nUne image par fiche : frais supplémentaires." : "\nSans image.") + "\n\nLa génération des fiches utilise l'API OpenAI.";
        if (MessageBox.Show(this, summary, "Confirmer les fiches", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) { StatusText.Text = "Annulé : aucune note ajoutée."; return; }
        if (simple)
        {
            await CreateSimpleVocabularyAsync(services, deck, language, words);
            return;
        }

        var batch = new VocabularyBatch<FlashCard>(words);
        for (var index = 0; index < batch.Items.Count; index++)
        {
            var item = batch.Items[index];
            StatusText.Text = $"Génération de « {item.Word} » ({index + 1}/{words.Count})...";
            await batch.GenerateAsync(item, async word =>
            {
                var card = await services.Vocabulary.GenerateAsync(word, language, deck,
                    onRetry: attempt => StatusText.Text = $"Nouvelle tentative {attempt}/3 pour « {word} »...", level: level);
                if (images)
                {
                    StatusText.Text = $"Génération de l'image pour « {word} »...";
                    card.ImagePng = await services.Images.GenerateAsync(card);
                }
                return card;
            });
            if (item.Status == VocabularyItemStatus.Ready)
                await batch.AddAsync(item, card => services.Vocabulary.AddAsync(card));
        }
        await FinishVocabularyAsync(services, batch);
    }

    private async Task CreateSimpleVocabularyAsync(ServiceContext services, string deck, AnkiTools.Domain.Models.Language language, IReadOnlyList<string> words)
    {
        StatusText.Text = "Vérification du type de note Anki...";
        var modelExists = await services.SimpleVocabulary.ValidateAsync(deck);
        var batch = new VocabularyBatch<SimpleVocabularyCard>(words);
        for (var index = 0; index < batch.Items.Count; index++)
        {
            var item = batch.Items[index];
            StatusText.Text = $"Traduction de « {item.Word} » ({index + 1}/{words.Count})...";
            await batch.GenerateAsync(item, word => services.SimpleVocabulary.GenerateAsync(word, language));
        }
        var ready = batch.Items.Where(item => item.Status == VocabularyItemStatus.Ready).ToArray();
        if (ready.Length == 0)
        {
            await FinishVocabularyAsync(services, batch);
            return;
        }
        var text = new StringBuilder($"Paquet : {deck}\nType de note : AnkiTools Simple Vocabulary" +
            (modelExists ? "" : " (sera créé dans Anki)") + "\n\nVérifiez les traductions et les articles avant l'ajout.\n\n");
        foreach (var item in ready) text.AppendLine($"Recto : {item.Card!.Front}\nVerso : {item.Card.Back}\n");
        var failed = batch.Items.Where(item => item.Status == VocabularyItemStatus.GenerationFailed).ToArray();
        if (failed.Length > 0)
        {
            text.AppendLine("Non générés :");
            foreach (var item in failed) text.AppendLine($"• {item.Word} — {item.Error}");
        }
        if (new PreviewWindow(text.ToString()) { Owner = this }.ShowDialog() != true)
        {
            batch.MarkReadyNotAdded("Ajout annulé.");
            await FinishVocabularyAsync(services, batch);
            return;
        }
        StatusText.Text = "Préparation du type de note Anki...";
        try { await services.SimpleVocabulary.EnsureModelAsync(); }
        catch (Exception ex) when (VocabularyBatch<SimpleVocabularyCard>.IsExpectedFailure(ex))
        {
            batch.MarkReadyNotAdded($"Impossible de préparer le type de note : {ex.Message}");
            await FinishVocabularyAsync(services, batch);
            return;
        }
        for (var index = 0; index < ready.Length; index++)
        {
            var item = ready[index];
            StatusText.Text = $"Ajout de « {item.Word} » ({index + 1}/{ready.Length})...";
            await batch.AddAsync(item, async card => await services.SimpleVocabulary.AddAsync(deck, card, language));
        }
        await FinishVocabularyAsync(services, batch);
    }

    private async Task FinishVocabularyAsync<TCard>(ServiceContext services, VocabularyBatch<TCard> batch) where TCard : class
    {
        var added = batch.Items.Count(item => item.Status == VocabularyItemStatus.Added);
        string syncStatus;
        if (!_settings.SyncAfterAdd)
            syncStatus = "Synchronisation automatique désactivée.";
        else if (added != batch.Items.Count)
            syncStatus = added > 0 || batch.Items.Any(item => item.Status == VocabularyItemStatus.AddUnknown)
                ? "Lot incomplet : synchronisez manuellement les éventuelles notes ajoutées."
                : "Aucune synchronisation demandée.";
        else
        {
            StatusText.Text = "Synchronisation en cours...";
            try
            {
                await services.Anki.SyncAsync();
                syncStatus = "Synchronisation demandée ; vérifiez son état dans Anki.";
            }
            catch (Exception ex) when (VocabularyBatch<TCard>.IsExpectedFailure(ex))
            {
                syncStatus = $"Synchronisation non confirmée : {ex.Message}\nVérifiez Anki ; ne recréez pas les notes ajoutées.";
            }
        }
        StatusText.Text = $"{added} ajout(s) confirmés sur {batch.Items.Count}.";
        new BatchReportWindow(batch.FormatReport(syncStatus)) { Owner = this }.ShowDialog();
    }

    private async Task CreateGrammarAsync(ServiceContext services, string deck, string level)
    {
        var topic = GrammarTopicBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(topic)) throw new ArgumentException("Saisissez le sujet de grammaire.");
        var count = (int)GrammarCountBox.SelectedItem;
        if (MessageBox.Show(this, $"Générer {count} exercice(s) sur « {topic} » ? Les appels OpenAI peuvent être facturés.", "Génération IA", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) { StatusText.Text = "Annulé : aucune note ajoutée."; return; }
        StatusText.Text = "Vérification d'Anki et génération des exercices...";
        var activities = await services.Grammar.GenerateAsync(deck, topic, level, count,
            onRetry: (attempt, reason) => StatusText.Text = $"Nouvelle tentative {attempt}/3 : {reason}");
        var text = new StringBuilder($"Paquet : {deck}\nNiveau : {level}\n\nVérifiez les réponses et explications avant l'ajout.\n\n");
        for (var i = 0; i < activities.Count; i++)
        {
            var item = activities[i];
            text.AppendLine($"{i + 1}. {item.Category} / {item.Unit}\nID : {item.Id}\n{item.Rubric}\n{item.Question}\nChoix : {string.Join("; ", item.Choices)}\nExtra : {item.Extra}\nAudio : {item.Audio}\n");
        }
        if (new PreviewWindow(text.ToString()) { Owner = this }.ShowDialog() != true) { StatusText.Text = "Annulé : aucune note ajoutée."; return; }
        var added = 0;
        foreach (var activity in activities)
        {
            try
            {
                StatusText.Text = $"Ajout de l'exercice {added + 1}/{activities.Count}...";
                await services.Grammar.AddAsync(deck, activity);
                added++;
            }
            catch (Exception ex) { throw new InvalidOperationException($"Échec ou résultat inconnu pour la note {activity.Id} : {ex.Message}\n{added} ajout(s) confirmés sur {activities.Count}. Vérifiez Anki avant de réessayer.", ex); }
        }
        await FinishAsync(services, added);
    }

    private async Task FinishAsync(ServiceContext services, int added)
    {
        StatusText.Text = $"{added} note(s) ajoutée(s).";
        if (!_settings.SyncAfterAdd) { MessageBox.Show(this, $"{added} note(s) ajoutée(s) dans Anki."); return; }
        try
        {
            StatusText.Text = $"{added} note(s) ajoutée(s). Synchronisation en cours...";
            await services.Anki.SyncAsync();
            StatusText.Text = $"{added} note(s) ajoutée(s). Synchronisation demandée ; vérifiez son état dans Anki.";
            MessageBox.Show(this, StatusText.Text, "AnkiTools");
        }
        catch (Exception ex)
        {
            StatusText.Text = $"{added} note(s) ajoutée(s), synchronisation non confirmée.";
            MessageBox.Show(this, $"{StatusText.Text}\n{ex.Message}\nVérifiez la synchronisation dans Anki ; ne recréez pas les notes.", "AnkiTools", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!_busy) return;
        e.Cancel = true;
        MessageBox.Show(this, "Une opération est en cours. Attendez sa fin avant de fermer la fenêtre.");
    }
}

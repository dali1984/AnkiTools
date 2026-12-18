namespace AnkiTools.Infrastructure.AnkiConnect;

using System.Text.Json;
using System.Text.RegularExpressions;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;

/// <summary>
/// Service d'intégration avec AnkiConnect
/// </summary>
public class AnkiConnectService : IAnkiConnector
{
    private readonly HttpClient _httpClient;
    private readonly string _ankiConnectUrl;
    private const int AnkiConnectVersion = 6;

    public AnkiConnectService(HttpClient httpClient, string ankiConnectUrl = "http://localhost:8765")
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _ankiConnectUrl = ankiConnectUrl;
    }

    public async Task AddCardAsync(FlashCard flashCard, CancellationToken cancellationToken = default)
    {
        if (flashCard == null)
            throw new ArgumentNullException(nameof(flashCard));

        // Vérifier la connexion d'abord
        if (!await IsConnectedAsync(cancellationToken))
            throw new InvalidOperationException(
                "Impossible de se connecter à Anki. Assurez-vous qu'Anki est ouvert et AnkiConnect est installé.");

        // Formater les phrases avec cloze
        var formattedSentences = FormatSentencesWithCloze(flashCard.Word, flashCard.Content.Sentences);
        var textField = string.Join("<br><br>", formattedSentences);

        // Formater le verso
        var backExtraField = FormatBackExtra(flashCard.Content);

        // Champ de lecture (sans cloze)
        var readField = textField.Replace("{{c1::", "").Replace("}}", "");

        var note = new
        {
            deckName = flashCard.DeckName,
            modelName = "Cloze",
            fields = new Dictionary<string, string>
            {
                ["Text"] = textField,
                ["Back Extra"] = backExtraField,
                ["Read"] = readField
            },
            options = new
            {
                allowDuplicate = false
            },
            tags = flashCard.Tags
        };

        await InvokeAnkiAsync("addNote", new { note }, cancellationToken);
    }

    public async Task<bool> IsConnectedAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await InvokeAnkiAsync("version", new { }, cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private async Task<JsonElement> InvokeAnkiAsync(string action, object @params,
        CancellationToken cancellationToken = default)
    {
        var payload = new
        {
            action,
            version = AnkiConnectVersion,
            @params
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(_ankiConnectUrl, content, cancellationToken);
        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var result = JsonSerializer.Deserialize<JsonElement>(responseContent);

        if (result.TryGetProperty("error", out var errorProperty) && !errorProperty.ValueEquals((byte[])null))
        {
            throw new InvalidOperationException($"AnkiConnect error: {errorProperty}");
        }

        if (!result.TryGetProperty("result", out var resultProperty))
            throw new InvalidOperationException("Réponse AnkiConnect invalide");

        return resultProperty;
    }

    private static List<string> FormatSentencesWithCloze(string word, List<string> sentences)
    {
        var formatted = new List<string>();
        var wordPattern = new Regex(Regex.Escape(word), RegexOptions.IgnoreCase);

        foreach (var sentence in sentences)
        {
            var clozeFormatted = wordPattern.Replace(sentence, $"{{{{c1::{word}}}}}",
                wordPattern.Matches(sentence).Count > 0 ? 1 : 0);
            formatted.Add(clozeFormatted);
        }

        return formatted;
    }

    private static string FormatBackExtra(CardContent content)
    {
        var synonyms = string.Join(", ", content.Synonyms);
        var antonyms = string.Join(", ", content.Antonyms);
        var collocations = string.Join(", ", content.Collocations);

        return $"""
            <b>{content.Translation}</b><br>
            • <b>Synonymes :</b> {synonyms}<br>
            • <b>Antonymes :</b> {antonyms}<br>
            • <b>Collocations :</b> {collocations}
            """;
    }
}

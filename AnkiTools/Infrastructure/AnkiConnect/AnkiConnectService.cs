namespace AnkiTools.Infrastructure.AnkiConnect;

using System.Text.Json;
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

        if (flashCard.ImagePng is { Length: > 0 } image)
        {
            var filename = $"ankitools_{Guid.NewGuid():N}.png";
            var stored = await InvokeAnkiAsync("storeMediaFile", new { filename, data = Convert.ToBase64String(image) }, cancellationToken);
            if (stored.ValueKind != JsonValueKind.String || stored.GetString() != filename)
                throw new InvalidOperationException("AnkiConnect n'a pas confirmé l'enregistrement de l'image ; aucune note n'a été ajoutée.");
            textField += $"<br><br><img src=\"{filename}\" style=\"width: 180px; max-width: 100%; height: auto;\">";
        }
        else if (flashCard.ImagePng is not null)
        {
            throw new InvalidOperationException("L'image générée est vide ; la note n'a pas été ajoutée.");
        }

        var note = new Dictionary<string, object>
        {
            ["deckName"] = flashCard.DeckName,
            ["modelName"] = "Cloze",
            ["fields"] = new Dictionary<string, string>
            {
                ["Text"] = textField,
                ["Back Extra"] = backExtraField,
                ["Read"] = readField
            },
            ["options"] = new { allowDuplicate = false },
            ["tags"] = flashCard.Tags
        };

        var result = await InvokeAnkiAsync("addNote", new { note }, cancellationToken);
        if (result.ValueKind != JsonValueKind.Number || !result.TryGetInt64(out _))
            throw new InvalidOperationException("AnkiConnect n'a pas renvoyé d'identifiant de note valide ; vérifiez la collection avant de réessayer.");
    }

    public Task<IReadOnlyList<string>> GetDeckNamesAsync(CancellationToken cancellationToken = default) =>
        GetStringListAsync("deckNames", new { }, cancellationToken);

    public Task<IReadOnlyList<string>> GetModelNamesAsync(CancellationToken cancellationToken = default) =>
        GetStringListAsync("modelNames", new { }, cancellationToken);

    public Task<IReadOnlyList<string>> GetModelFieldNamesAsync(string modelName, CancellationToken cancellationToken = default) =>
        GetStringListAsync("modelFieldNames", new { modelName }, cancellationToken);

    public async Task<IReadOnlyList<AnkiCardTemplate>> GetModelTemplatesAsync(string modelName, CancellationToken cancellationToken = default)
    {
        var result = await InvokeAnkiAsync("modelTemplates", new { modelName }, cancellationToken);
        if (result.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("Réponse AnkiConnect invalide pour modelTemplates.");
        var templates = new List<AnkiCardTemplate>();
        foreach (var item in result.EnumerateObject())
        {
            if (item.Value.ValueKind != JsonValueKind.Object ||
                !item.Value.TryGetProperty("Front", out var front) || front.ValueKind != JsonValueKind.String ||
                !item.Value.TryGetProperty("Back", out var back) || back.ValueKind != JsonValueKind.String)
                throw new InvalidOperationException("Modèle de carte Anki invalide.");
            templates.Add(new AnkiCardTemplate(item.Name, front.GetString()!, back.GetString()!));
        }
        return templates;
    }

    public async Task CreateModelAsync(string modelName, IReadOnlyList<string> fields, AnkiCardTemplate template, CancellationToken cancellationToken = default)
    {
        var result = await InvokeAnkiAsync("createModel", new
        {
            modelName,
            inOrderFields = fields,
            cardTemplates = new[] { new { Name = template.Name, Front = template.Front, Back = template.Back } }
        }, cancellationToken);
        if (result.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("AnkiConnect n'a pas confirmé la création du type de note ; vérifiez Anki avant de réessayer.");
    }

    public async Task<long> AddNoteAsync(string deckName, string modelName, IReadOnlyDictionary<string, string> fields,
        IReadOnlyList<string> tags, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deckName);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(tags);
        var note = new { deckName, modelName, fields, options = new { allowDuplicate = false }, tags };
        var result = await InvokeAnkiAsync("addNote", new { note }, cancellationToken);
        if (result.ValueKind != JsonValueKind.Number || !result.TryGetInt64(out var noteId))
            throw new InvalidOperationException("AnkiConnect n'a pas renvoyé d'identifiant de note valide ; vérifiez la collection avant de réessayer.");
        return noteId;
    }

    public async Task SyncAsync(CancellationToken cancellationToken = default)
    {
        var result = await InvokeAnkiAsync("sync", new { }, cancellationToken);
        if (result.ValueKind != JsonValueKind.Null)
            throw new InvalidOperationException("Réponse AnkiConnect inattendue pour la synchronisation ; vérifiez son état dans Anki.");
    }

    private async Task<IReadOnlyList<string>> GetStringListAsync(string action, object parameters,
        CancellationToken cancellationToken)
    {
        var result = await InvokeAnkiAsync(action, parameters, cancellationToken);
        if (result.ValueKind != JsonValueKind.Array || result.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
            throw new InvalidOperationException($"Réponse AnkiConnect invalide pour {action}.");
        return result.EnumerateArray().Select(item => item.GetString()!).ToArray();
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
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        using var response = await _httpClient.PostAsync(_ankiConnectUrl, content, cancellationToken);
        response.EnsureSuccessStatusCode();
        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        var result = JsonSerializer.Deserialize<JsonElement>(responseContent);

        if (result.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("Réponse AnkiConnect invalide");

        if (result.TryGetProperty("error", out var errorProperty) && errorProperty.ValueKind != JsonValueKind.Null)
        {
            throw new AnkiConnectException(errorProperty.ToString());
        }

        if (!result.TryGetProperty("result", out var resultProperty))
            throw new InvalidOperationException("Réponse AnkiConnect invalide");

        return resultProperty;
    }

    private static List<string> FormatSentencesWithCloze(string word, List<string> sentences)
    {
        var formatted = new List<string>();
        var wordPattern = VocabularyWordMatcher.CreatePattern(word);

        foreach (var sentence in sentences)
        {
            var clozeFormatted = wordPattern.Replace(sentence, match => $"{{{{c1::{match.Value}}}}}", 1);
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

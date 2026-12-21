global using OpenAI;
global using OpenAI.Chat;

namespace AnkiTools.Infrastructure.OpenAI;

using System.Text.Json;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;

/// <summary>
/// Générateur de fiches utilisant l'API OpenAI
/// </summary>
public class OpenAICardGenerator : ICardGenerator, IVocabularySuggestionGenerator
{
    private readonly ChatClient _chatClient;
    private static readonly Dictionary<Language, string> LanguagePrompts = new()
    {
        {
            Language.English,
            """
            Tu es un assistant pédagogique expert en anglais (niveau B2/C1). 
            Pour le mot ou l'expression : "{0}", génère les éléments suivants au format JSON strict :
            1. "sentences": Une liste de 2 phrases d'exemple naturelles et professionnelles en anglais intégrant le mot.
            2. "translation": La traduction principale en français.
            3. "synonyms": Une liste de 2 ou 3 synonymes en anglais.
            4. "antonyms": Une liste de 2 ou 3 antonymes en anglais.
            5. "collocations": Une liste de 2 ou 3 collocations courantes en anglais.

            Chaque phrase doit contenir exactement le mot ou l'expression "{0}" sous sa forme complète et inchangée, pas une conjugaison, un pluriel ou une partie d'un autre mot. La majuscule initiale est permise. Construis des phrases naturelles autour de cette forme.
            Réponds EXCLUSIVEMENT avec un objet JSON valide, sans texte additionnel.
            """
        },
        {
            Language.German,
            """
            Du bist ein Pädagoge-Assistent mit Expertise in Deutsch (Niveau B2/C1).
            Für das Wort oder den Ausdruck: "{0}", generiere die folgenden Elemente im strikten JSON-Format:
            1. "sentences": Eine Liste von 2 natürlichen und professionellen Beispielsätzen auf Deutsch mit dem Wort.
            2. "translation": Die Hauptübersetzung ins Französische.
            3. "synonyms": Eine Liste von 2 oder 3 Synonymen auf Deutsch.
            4. "antonyms": Eine Liste von 2 oder 3 Antonymen auf Deutsch.
            5. "collocations": Eine Liste von 2 oder 3 häufigen Kollokationen auf Deutsch.

            Jeder Satz muss "{0}" vollständig und unverändert enthalten, nicht als flektierte Form oder Teil eines anderen Wortes. Groß- und Kleinschreibung darf variieren. Formuliere natürliche Sätze um diese Form.
            Antworte AUSSCHLIESSLICH mit einem gültigen JSON-Objekt, ohne zusätzliche Texte.
            """
        }
    };

    public OpenAICardGenerator(string apiKey)
    {
        var client = new OpenAIClient(apiKey);
        _chatClient = client.GetChatClient("gpt-4o-mini");
    }

    public async Task<CardContent> GenerateAsync(string word, Language language,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(word))
            throw new ArgumentException("Le mot ne peut pas être vide", nameof(word));

        if (!LanguagePrompts.TryGetValue(language, out var promptTemplate))
            throw new NotSupportedException($"Langage {language} non supporté");

        var prompt = string.Format(promptTemplate, word);

        var messages = new[]
        {
            new UserChatMessage(prompt)
        };

        var response = await _chatClient.CompleteChatAsync(messages, new()
        {
            Temperature = 0.7f
        }, cancellationToken);

        var jsonContent = response.Value.Content[0].Text;
        // Nettoyer le contenu JSON en supprimant les backticks markdown
        var cleanedJsonContent = CleanJsonContent(jsonContent);

        var cardContent = JsonSerializer.Deserialize<CardContent>(cleanedJsonContent,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Impossible de désérialiser la réponse JSON");

        ValidateCardContent(cardContent);
        return cardContent;
    }

    public async Task<IReadOnlyList<string>> GenerateWordsAsync(Language language, string level, string? domain, int count,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(level);
        if (count is < 1 or > 30)
            throw new ArgumentOutOfRangeException(nameof(count), "Le nombre de mots doit être compris entre 1 et 30.");
        var languageName = language switch
        {
            Language.English => "English",
            Language.German => "German",
            _ => throw new NotSupportedException($"Langage {language} non supporté")
        };
        var prompt = $$"""
            Suggest exactly {{count}} distinct {{languageName}} vocabulary words or short expressions for a learner.
            CEFR level (JSON string): {{JsonSerializer.Serialize(level)}}
            Optional subject area (JSON string or null): {{JsonSerializer.Serialize(domain)}}
            If a subject area is provided, all suggestions must relate to it; otherwise choose varied topics.
            Return only a JSON array of strings, without numbering, translations, or Markdown.
            """;
        var response = await _chatClient.CompleteChatAsync(new[] { new UserChatMessage(prompt) }, new()
        {
            Temperature = 0.9f
        }, cancellationToken);
        var words = JsonSerializer.Deserialize<List<string?>>(CleanJsonContent(response.Value.Content[0].Text))
            ?? throw new InvalidOperationException("L'IA n'a pas renvoyé de liste de mots.");
        if (words.Count != count || words.Any(string.IsNullOrWhiteSpace))
            throw new InvalidOperationException($"L'IA doit fournir exactement {count} mots ou expressions non vides.");
        var normalized = words.Select(word => word!.Trim()).ToArray();
        if (normalized.Distinct(StringComparer.OrdinalIgnoreCase).Count() != count)
            throw new InvalidOperationException("L'IA a proposé des mots ou expressions en double.");
        return normalized;
    }

    private static string CleanJsonContent(string jsonContent)
    {
        var cleaned = jsonContent.Trim();

        if (cleaned.StartsWith("```", StringComparison.Ordinal))
        {
            var firstLineEnd = cleaned.IndexOf('\n');
            if (firstLineEnd >= 0)
                cleaned = cleaned[(firstLineEnd + 1)..].Trim();
        }

        if (cleaned.EndsWith("```", StringComparison.Ordinal))
            cleaned = cleaned[..^3].Trim();

        return cleaned;
    }

    private static void ValidateCardContent(CardContent content)
    {
        if (content.Sentences == null || content.Sentences.Count < 2)
            throw new InvalidOperationException("Au moins 2 phrases sont requises");

        if (string.IsNullOrWhiteSpace(content.Translation))
            throw new InvalidOperationException("La traduction est requise");

        if (content.Synonyms == null || content.Synonyms.Count < 1)
            throw new InvalidOperationException("Au moins 1 synonyme est requis");

        if (content.Antonyms == null || content.Antonyms.Count < 1)
            throw new InvalidOperationException("Au moins 1 antonyme est requis");

        if (content.Collocations == null || content.Collocations.Count < 1)
            throw new InvalidOperationException("Au moins 1 collocation est requise");
    }


}

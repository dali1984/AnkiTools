namespace AnkiTools.Application.Workflows;

using AnkiTools.Application.Services;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;

public sealed class VocabularyWorkflow
{
    private readonly CardGenerationService _cardGenerationService;
    private readonly IAnkiConnector _ankiConnector;

    public VocabularyWorkflow(CardGenerationService cardGenerationService, IAnkiConnector ankiConnector)
    {
        _cardGenerationService = cardGenerationService ?? throw new ArgumentNullException(nameof(cardGenerationService));
        _ankiConnector = ankiConnector ?? throw new ArgumentNullException(nameof(ankiConnector));
    }

    public async Task<FlashCard> GenerateAsync(string word, Language language, string deckName,
        CancellationToken cancellationToken = default, Action<int>? onRetry = null, string level = "B2/C1")
    {
        if (string.IsNullOrWhiteSpace(word))
            throw new ArgumentException("Le mot ne peut pas être vide", nameof(word));
        ArgumentException.ThrowIfNullOrWhiteSpace(deckName);
        ArgumentException.ThrowIfNullOrWhiteSpace(level);

        var tags = language switch
        {
            Language.English => new List<string> { "ia-generated", "english" },
            Language.German => new List<string> { "ia-generated", "german" },
            _ => throw new NotSupportedException($"Langage {language} non supporté")
        };

        const int maxAttempts = 3;
        var pattern = VocabularyWordMatcher.CreatePattern(word.Trim());
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var flashCard = await _cardGenerationService.GenerateCardAsync(word.Trim(), language, deckName, tags, cancellationToken, level);
            if (flashCard.Content.Sentences is { Count: >= 2 } sentences &&
                sentences.All(sentence => !string.IsNullOrWhiteSpace(sentence) && pattern.IsMatch(sentence)))
                return flashCard;

            if (attempt < maxAttempts)
                onRetry?.Invoke(attempt + 1);
        }

        throw new InvalidOperationException($"Après {maxAttempts} tentatives, les phrases générées ne contiennent pas toutes le mot ou l'expression '{word.Trim()}' sous sa forme exacte. Aucune note n'a été ajoutée pour ce mot.");
    }

    public Task AddAsync(FlashCard flashCard, CancellationToken cancellationToken = default) =>
        _ankiConnector.AddCardAsync(flashCard, cancellationToken);

    public async Task<FlashCard> ExecuteAsync(string word, Language language, CancellationToken cancellationToken = default)
    {
        var deckName = language switch
        {
            Language.English => "Anglais B2-C1",
            Language.German => "Deutsch B2-C1",
            _ => throw new NotSupportedException($"Langage {language} non supporté")
        };
        var flashCard = await GenerateAsync(word, language, deckName, cancellationToken);
        await AddAsync(flashCard, cancellationToken);
        return flashCard;
    }
}

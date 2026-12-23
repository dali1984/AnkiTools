namespace AnkiTools.Application.Services;

using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;

/// <summary>
/// Service applicatif pour générer des fiches
/// </summary>
public class CardGenerationService
{
    private readonly ICardGenerator _cardGenerator;

    public CardGenerationService(ICardGenerator cardGenerator)
    {
        _cardGenerator = cardGenerator ?? throw new ArgumentNullException(nameof(cardGenerator));
    }

    /// <summary>
    /// Génère une fiche complète pour un mot
    /// </summary>
    public async Task<FlashCard> GenerateCardAsync(
        string word,
        Language language,
        string deckName,
        List<string>? tags = null,
        CancellationToken cancellationToken = default,
        string level = "B2/C1")
    {
        if (string.IsNullOrWhiteSpace(word))
            throw new ArgumentException("Le mot ne peut pas être vide", nameof(word));

        if (string.IsNullOrWhiteSpace(deckName))
            throw new ArgumentException("Le nom du deck ne peut pas être vide", nameof(deckName));
        ArgumentException.ThrowIfNullOrWhiteSpace(level);

        // Générer le contenu via IA
        var content = await _cardGenerator.GenerateAsync(word, language, cancellationToken, level);

        // Créer la fiche
        var flashCard = new FlashCard
        {
            Word = word.Trim(),
            Language = language,
            Content = content,
            DeckName = deckName,
            Tags = tags ?? new List<string> { "generated" }
        };

        return flashCard;
    }
}

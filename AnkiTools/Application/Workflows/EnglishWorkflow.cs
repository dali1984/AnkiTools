namespace AnkiTools.Application.Workflows;

using AnkiTools.Application.Services;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;

/// <summary>
/// Workflow pour l'anglais : génère et injecte une fiche dans le deck anglais
/// </summary>
public class EnglishWorkflow : ILanguageWorkflow
{
    private const string DeckName = "Anglais B2-C1";
    private static readonly List<string> DefaultTags = new() { "ia-generated", "english" };

    private readonly CardGenerationService _cardGenerationService;
    private readonly IAnkiConnector _ankiConnector;

    public Language SupportedLanguage => Language.English;

    public EnglishWorkflow(CardGenerationService cardGenerationService, IAnkiConnector ankiConnector)
    {
        _cardGenerationService =
            cardGenerationService ?? throw new ArgumentNullException(nameof(cardGenerationService));
        _ankiConnector = ankiConnector ?? throw new ArgumentNullException(nameof(ankiConnector));
    }

    public async Task<FlashCard> ExecuteAsync(string word, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(word))
            throw new ArgumentException("Le mot ne peut pas être vide", nameof(word));

        // Générer la fiche
        var flashCard =
            await _cardGenerationService.GenerateCardAsync(word, Language.English, DeckName, DefaultTags,
                cancellationToken);

        // Injecter dans Anki
        await _ankiConnector.AddCardAsync(flashCard, cancellationToken);

        return flashCard;
    }
}

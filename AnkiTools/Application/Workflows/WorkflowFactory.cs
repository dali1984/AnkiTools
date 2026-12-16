namespace AnkiTools.Application.Workflows;

using AnkiTools.Application.Services;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;

/// <summary>
/// Factory pour instancier le workflow approprié selon la langue
/// </summary>
public class WorkflowFactory
{
    private readonly CardGenerationService _cardGenerationService;
    private readonly IAnkiConnector _ankiConnector;

    public WorkflowFactory(CardGenerationService cardGenerationService, IAnkiConnector ankiConnector)
    {
        _cardGenerationService =
            cardGenerationService ?? throw new ArgumentNullException(nameof(cardGenerationService));
        _ankiConnector = ankiConnector ?? throw new ArgumentNullException(nameof(ankiConnector));
    }

    /// <summary>
    /// Crée le workflow approprié pour la langue spécifiée
    /// </summary>
    public ILanguageWorkflow CreateWorkflow(Language language)
    {
        return language switch
        {
            Language.English => new EnglishWorkflow(_cardGenerationService, _ankiConnector),
            Language.German => new GermanWorkflow(_cardGenerationService, _ankiConnector),
            _ => throw new NotSupportedException($"Langage {language} non supporté")
        };
    }
}

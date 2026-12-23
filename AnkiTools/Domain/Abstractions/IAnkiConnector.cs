namespace AnkiTools.Domain.Abstractions;

using AnkiTools.Domain.Models;

/// <summary>
/// Interface pour injecter une fiche dans Anki
/// </summary>
public interface IAnkiConnector
{
    /// <summary>
    /// Ajoute une fiche dans Anki
    /// </summary>
    /// <param name="flashCard">La fiche à ajouter</param>
    /// <param name="cancellationToken">Token d'annulation</param>
    Task AddCardAsync(FlashCard flashCard, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetDeckNamesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetModelNamesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetModelFieldNamesAsync(string modelName, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AnkiCardTemplate>> GetModelTemplatesAsync(string modelName, CancellationToken cancellationToken = default);
    Task CreateModelAsync(string modelName, IReadOnlyList<string> fields, AnkiCardTemplate template, CancellationToken cancellationToken = default);
    Task<long> AddNoteAsync(string deckName, string modelName, IReadOnlyDictionary<string, string> fields,
        IReadOnlyList<string> tags, CancellationToken cancellationToken = default);
    Task SyncAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Vérifie la connexion avec Anki
    /// </summary>
    /// <param name="cancellationToken">Token d'annulation</param>
    Task<bool> IsConnectedAsync(CancellationToken cancellationToken = default);
}

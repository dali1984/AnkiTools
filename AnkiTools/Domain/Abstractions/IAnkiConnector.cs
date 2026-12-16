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

    /// <summary>
    /// Vérifie la connexion avec Anki
    /// </summary>
    /// <param name="cancellationToken">Token d'annulation</param>
    Task<bool> IsConnectedAsync(CancellationToken cancellationToken = default);
}

namespace AnkiTools.Domain.Abstractions;

using AnkiTools.Domain.Models;

/// <summary>
/// Interface pour générer le contenu d'une fiche via l'IA
/// </summary>
public interface ICardGenerator
{
    /// <summary>
    /// Génère le contenu d'une fiche pour un mot donné
    /// </summary>
    /// <param name="word">Le mot ou expression à générer</param>
    /// <param name="language">La langue cible</param>
    /// <param name="cancellationToken">Token d'annulation</param>
    /// <param name="level">Niveau des phrases</param>
    /// <returns>Le contenu de la fiche générée</returns>
    Task<CardContent> GenerateAsync(string word, Language language, CancellationToken cancellationToken = default, string level = "B2/C1");
}

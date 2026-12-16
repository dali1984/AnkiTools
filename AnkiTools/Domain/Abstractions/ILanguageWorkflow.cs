namespace AnkiTools.Domain.Abstractions;

using AnkiTools.Domain.Models;

/// <summary>
/// Interface pour orchestrer le workflow complet d'une langue
/// (génération + injection dans Anki)
/// </summary>
public interface ILanguageWorkflow
{
    /// <summary>
    /// Langage supporté par ce workflow
    /// </summary>
    Language SupportedLanguage { get; }

    /// <summary>
    /// Exécute le workflow complet : génère une fiche et l'injecte dans Anki
    /// </summary>
    /// <param name="word">Le mot ou expression à traiter</param>
    /// <param name="cancellationToken">Token d'annulation</param>
    /// <returns>La fiche créée et injectée</returns>
    Task<FlashCard> ExecuteAsync(string word, CancellationToken cancellationToken = default);
}

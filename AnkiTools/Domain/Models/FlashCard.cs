namespace AnkiTools.Domain.Models;

/// <summary>
/// Représente une fiche d'apprentissage complète
/// </summary>
public class FlashCard
{
    /// <summary>
    /// Mot ou expression à apprendre
    /// </summary>
    public required string Word { get; set; }

    /// <summary>
    /// Langage de la fiche
    /// </summary>
    public required Language Language { get; set; }

    /// <summary>
    /// Contenu de la fiche (généré par l'IA)
    /// </summary>
    public required CardContent Content { get; set; }

    public byte[]? ImagePng { get; set; }

    /// <summary>
    /// Date de création
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Tags associés à la fiche
    /// </summary>
    public List<string> Tags { get; set; } = new();

    /// <summary>
    /// Nom du deck Anki cible
    /// </summary>
    public required string DeckName { get; set; }
}

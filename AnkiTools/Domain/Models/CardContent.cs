namespace AnkiTools.Domain.Models;

/// <summary>
/// Contenu d'une fiche générée par l'IA
/// </summary>
public class CardContent
{
    /// <summary>
    /// Phrases d'exemple (généralement 2)
    /// </summary>
    public required List<string> Sentences { get; set; }

    /// <summary>
    /// Traduction principale
    /// </summary>
    public required string Translation { get; set; }

    /// <summary>
    /// Synonymes du mot
    /// </summary>
    public required List<string> Synonyms { get; set; }

    /// <summary>
    /// Antonymes du mot
    /// </summary>
    public required List<string> Antonyms { get; set; }

    /// <summary>
    /// Collocations courantes
    /// </summary>
    public required List<string> Collocations { get; set; }
}

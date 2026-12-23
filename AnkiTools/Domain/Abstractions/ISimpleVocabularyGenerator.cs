namespace AnkiTools.Domain.Abstractions;

using AnkiTools.Domain.Models;

public interface ISimpleVocabularyGenerator
{
    Task<SimpleVocabularyCard> GenerateSimpleAsync(string word, Language language, CancellationToken cancellationToken = default);
}

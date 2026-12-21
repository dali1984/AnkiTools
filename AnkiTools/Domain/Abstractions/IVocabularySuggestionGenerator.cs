namespace AnkiTools.Domain.Abstractions;

using AnkiTools.Domain.Models;

public interface IVocabularySuggestionGenerator
{
    Task<IReadOnlyList<string>> GenerateWordsAsync(Language language, string level, string? domain, int count,
        CancellationToken cancellationToken = default);
}

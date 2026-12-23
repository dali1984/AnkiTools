namespace AnkiTools.Domain.Abstractions;

using AnkiTools.Domain.Models;

public interface IVocabularyImageGenerator
{
    Task<byte[]> GenerateAsync(FlashCard card, CancellationToken cancellationToken = default);
}

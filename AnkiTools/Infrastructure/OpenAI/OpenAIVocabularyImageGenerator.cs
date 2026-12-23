namespace AnkiTools.Infrastructure.OpenAI;

using System.Text.Json;
using global::OpenAI.Images;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;

public sealed class OpenAIVocabularyImageGenerator : IVocabularyImageGenerator
{
    private readonly ImageClient _client;

    public OpenAIVocabularyImageGenerator(string apiKey, string model)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        _client = new OpenAIClient(apiKey).GetImageClient(model);
    }

    public async Task<byte[]> GenerateAsync(FlashCard card, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(card);
        var prompt = $$"""
            Create a simple, clear educational illustration for a beginner's language flashcard.
            Illustrate the meaning of the target word in the given example sentence.
            Word (JSON string): {{JsonSerializer.Serialize(card.Word)}}
            French translation (JSON string): {{JsonSerializer.Serialize(card.Content.Translation)}}
            Example sentence (JSON string): {{JsonSerializer.Serialize(card.Content.Sentences[0])}}
            Use one easily recognizable scene, no written words, letters, labels, logos or watermarks.
            """;
        var response = await _client.GenerateImageAsync(prompt, new ImageGenerationOptions
        {
            Size = GeneratedImageSize.W1024xH1024
        }, cancellationToken);
        var bytes = response.Value.ImageBytes?.ToArray();
        if (bytes is null || bytes.Length < 8 || !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            throw new InvalidOperationException("L'API n'a pas renvoyé une image PNG valide ; aucune note n'a été ajoutée pour ce mot.");
        return bytes;
    }
}

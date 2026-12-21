namespace AnkiTools.Infrastructure.OpenAI;

using System.Text.Json;
using AnkiTools.Application.Services;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;

public sealed class OpenAIGrammarExerciseGenerator : IGrammarExerciseGenerator
{
    private readonly ChatClient _chatClient;
    private readonly AdvancedGrammarActivityDefinition _definition;

    public OpenAIGrammarExerciseGenerator(string apiKey, AdvancedGrammarActivityDefinition definition)
    {
        _chatClient = new OpenAIClient(apiKey).GetChatClient("gpt-4o-mini");
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
    }

    public async Task<IReadOnlyList<GrammarExercise>> GenerateAsync(string topic, string level, int count,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(topic);
        ArgumentException.ThrowIfNullOrWhiteSpace(level);
        if (count is < 1 or > 30)
            throw new ArgumentOutOfRangeException(nameof(count), "Le nombre d'exercices doit être compris entre 1 et 30.");

        var prompt = _definition.CreatePrompt(topic, level, count);

        var response = await _chatClient.CompleteChatAsync(new[] { new UserChatMessage(prompt) }, new()
        {
            Temperature = 0.7f
        }, cancellationToken);
        var text = response.Value.Content[0].Text.Trim();
        if (text.StartsWith("```", StringComparison.Ordinal))
        {
            var firstLineEnd = text.IndexOf('\n');
            if (firstLineEnd < 0 || !text.EndsWith("```", StringComparison.Ordinal))
                throw new InvalidOperationException("La réponse de l'IA contient un bloc Markdown invalide.");
            text = text[(firstLineEnd + 1)..^3].Trim();
        }

        var exercises = JsonSerializer.Deserialize<List<GrammarExercise>>(text,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("La réponse de l'IA ne contient pas de liste d'exercices.");
        if (exercises.Count != count || exercises.Any(exercise => exercise is null))
            throw new InvalidOperationException($"L'IA devait fournir {count} exercices non vides, mais en a fourni {exercises.Count}.");
        return exercises;
    }
}

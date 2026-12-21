namespace AnkiTools.Domain.Abstractions;

using AnkiTools.Domain.Models;

public interface IGrammarExerciseGenerator
{
    Task<IReadOnlyList<GrammarExercise>> GenerateAsync(string topic, string level, int count,
        CancellationToken cancellationToken = default);
}

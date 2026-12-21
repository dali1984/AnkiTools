namespace AnkiTools.Domain.Models;

public sealed class GrammarExercise
{
    public required string Category { get; init; }
    public required string Unit { get; init; }
    public required string Rubric { get; init; }
    public required string Sentence { get; init; }
    public required string Answer { get; init; }
    public required List<string> Choices { get; init; }
    public required string Extra { get; init; }
}

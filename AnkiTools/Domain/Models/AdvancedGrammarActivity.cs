namespace AnkiTools.Domain.Models;

public sealed class AdvancedGrammarActivity
{
    public required string Id { get; init; }
    public required string Audio { get; init; }
    public string Image { get; init; } = "";
    public required string Category { get; init; }
    public required string Unit { get; init; }
    public required string Rubric { get; init; }
    public required string Question { get; init; }
    public required IReadOnlyList<string> Choices { get; init; }
    public required string Extra { get; init; }
}

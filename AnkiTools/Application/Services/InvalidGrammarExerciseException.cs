namespace AnkiTools.Application.Services;

public sealed class InvalidGrammarExerciseException : InvalidOperationException
{
    public InvalidGrammarExerciseException(string message) : base(message)
    {
    }
}

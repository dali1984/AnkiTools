namespace AnkiTools.Application.Services;

using System.Net;
using System.Text.Json;
using AnkiTools.Domain.Models;

public sealed class AdvancedGrammarActivityDefinition
{
    public const string ModelName = "Advanced English Grammar In Use Activities";
    public const string ChoicesSeparator = ";";
    private const string AnswerPlaceholder = "[BLANK]";

    public static IReadOnlyList<string> FieldNames { get; } = Array.AsReadOnly(new[]
    {
        "Id", "Audio", "Image", "Category", "Unit", "Rubric", "Question", "Choices", "Extra"
    });

    public string CreatePrompt(string topic, string level, int count) => $$"""
        You are an expert English grammar teacher. Create exactly {{count}} distinct, original multiple-choice exercises.
        Topic (JSON string): {{JsonSerializer.Serialize(topic)}}
        Level (JSON string): {{JsonSerializer.Serialize(level)}}
        Return only a JSON array, without markdown, with exactly these properties for each exercise:
        "category", "unit", "rubric", "sentence", "answer", "choices", "extra".
        All values are strings except "choices", which is an array of 4 distinct strings.
        In "extra", give a concise explanation in English of the grammatical or conjugation rule and why the correct form is used in this specific sentence. Use plain text in a single paragraph.
        In "sentence", put exactly one [BLANK] where the answer belongs; do not include the answer at that position.
        For example: "sentence": "By the time we arrived, the film [BLANK].", "answer": "had started".
        The complete sentence obtained by replacing [BLANK] with the answer must be natural and grammatically correct.
        The answer must match exactly one choice. Only one choice should be grammatically correct in context.
        Do not use semicolons, ampersands, angle brackets or line breaks in choices.
        Do not use cloze notation, HTML, or copy existing published exercises.
        The rubric must instruct the student to choose the one correct answer.
        """;

    public AdvancedGrammarActivity CreateActivity(GrammarExercise exercise)
    {
        ArgumentNullException.ThrowIfNull(exercise);
        if (string.IsNullOrWhiteSpace(exercise.Category) || string.IsNullOrWhiteSpace(exercise.Unit) ||
            string.IsNullOrWhiteSpace(exercise.Rubric) || string.IsNullOrWhiteSpace(exercise.Sentence) ||
            string.IsNullOrWhiteSpace(exercise.Answer))
            throw new InvalidGrammarExerciseException("L'exercice contient un champ obligatoire vide.");
        if (string.IsNullOrWhiteSpace(exercise.Extra))
            throw new InvalidGrammarExerciseException("L'explication grammaticale Extra est obligatoire.");

        if (exercise.Choices is null || exercise.Choices.Count != 4 ||
            exercise.Choices.Any(string.IsNullOrWhiteSpace) ||
            exercise.Choices.Any(choice => choice != choice.Trim() ||
                choice.IndexOfAny(new[] { ';', '&', '<', '>', '\r', '\n' }) >= 0) ||
            exercise.Choices.Distinct(StringComparer.OrdinalIgnoreCase).Count() != exercise.Choices.Count)
            throw new InvalidGrammarExerciseException("Les quatre choix doivent être distincts, sans espaces superflus, point-virgule, HTML ou retour à la ligne.");

        if (exercise.Answer != exercise.Answer.Trim() || exercise.Answer.Contains("::", StringComparison.Ordinal) ||
            exercise.Answer.Contains(AnswerPlaceholder, StringComparison.Ordinal) ||
            exercise.Choices.Count(choice => string.Equals(choice, exercise.Answer, StringComparison.Ordinal)) != 1)
            throw new InvalidGrammarExerciseException("La réponse doit correspondre exactement à un choix.");

        if (exercise.Sentence.Contains("{{", StringComparison.Ordinal) || exercise.Sentence.Contains("}}", StringComparison.Ordinal))
            throw new InvalidGrammarExerciseException("La phrase ne doit pas contenir de syntaxe cloze préexistante.");

        var marker = exercise.Sentence.Contains(AnswerPlaceholder, StringComparison.Ordinal) ? AnswerPlaceholder : exercise.Answer;
        var position = exercise.Sentence.IndexOf(marker, StringComparison.Ordinal);
        if (position < 0)
            throw new InvalidGrammarExerciseException("La phrase ne contient ni le marqueur [BLANK] ni la réponse exacte.");
        if (exercise.Sentence.IndexOf(marker, position + marker.Length, StringComparison.Ordinal) >= 0)
            throw new InvalidGrammarExerciseException("La phrase contient plusieurs occurrences du marqueur ou de la réponse.");

        var sentenceBeforeAnswer = exercise.Sentence[..position];
        var sentenceAfterAnswer = exercise.Sentence[(position + marker.Length)..];
        var completeSentence = sentenceBeforeAnswer + exercise.Answer + sentenceAfterAnswer;
        var question = WebUtility.HtmlEncode(sentenceBeforeAnswer) +
            "{{c1::" + WebUtility.HtmlEncode(exercise.Answer) + "}}" +
            WebUtility.HtmlEncode(sentenceAfterAnswer);

        return new AdvancedGrammarActivity
        {
            Id = Guid.NewGuid().ToString("N"),
            Audio = WebUtility.HtmlEncode(completeSentence),
            Category = exercise.Category,
            Unit = exercise.Unit,
            Rubric = exercise.Rubric,
            Question = question,
            Choices = exercise.Choices.ToArray(),
            Extra = exercise.Extra.Trim()
        };
    }

    public Dictionary<string, string> ToAnkiFields(AdvancedGrammarActivity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);
        return new Dictionary<string, string>
        {
            ["Id"] = activity.Id,
            ["Audio"] = activity.Audio,
            ["Image"] = activity.Image,
            ["Category"] = WebUtility.HtmlEncode(activity.Category),
            ["Unit"] = WebUtility.HtmlEncode(activity.Unit),
            ["Rubric"] = WebUtility.HtmlEncode(activity.Rubric),
            ["Question"] = activity.Question,
            ["Choices"] = string.Join(ChoicesSeparator, activity.Choices),
            ["Extra"] = WebUtility.HtmlEncode(activity.Extra)
        };
    }
}

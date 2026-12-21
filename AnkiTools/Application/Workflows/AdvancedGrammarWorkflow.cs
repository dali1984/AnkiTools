namespace AnkiTools.Application.Workflows;

using AnkiTools.Application.Services;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;

public sealed class AdvancedGrammarWorkflow
{
    private readonly IAnkiConnector _anki;
    private readonly IGrammarExerciseGenerator _generator;
    private readonly AdvancedGrammarActivityDefinition _definition;
    private readonly AnkiModelValidator _modelValidator;

    public AdvancedGrammarWorkflow(IAnkiConnector anki, IGrammarExerciseGenerator generator,
        AdvancedGrammarActivityDefinition definition, AnkiModelValidator modelValidator)
    {
        _anki = anki ?? throw new ArgumentNullException(nameof(anki));
        _generator = generator ?? throw new ArgumentNullException(nameof(generator));
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
        _modelValidator = modelValidator ?? throw new ArgumentNullException(nameof(modelValidator));
    }

    public async Task<IReadOnlyList<AdvancedGrammarActivity>> GenerateAsync(string deckName, string topic,
        string level, int count, CancellationToken cancellationToken = default, Action<int, string>? onRetry = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deckName);
        ArgumentException.ThrowIfNullOrWhiteSpace(topic);
        ArgumentException.ThrowIfNullOrWhiteSpace(level);
        if (count is < 1 or > 30)
            throw new ArgumentOutOfRangeException(nameof(count), "Le nombre d'exercices doit être compris entre 1 et 30.");

        await _modelValidator.ValidateAsync(deckName, AdvancedGrammarActivityDefinition.ModelName,
            AdvancedGrammarActivityDefinition.FieldNames, cancellationToken);

        const int maxAttempts = 3;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            var exercises = await _generator.GenerateAsync(topic, level, count, cancellationToken);
            try
            {
                if (exercises.Count != count)
                    throw new InvalidGrammarExerciseException($"La génération a retourné {exercises.Count} exercices au lieu de {count}.");

                var activities = new List<AdvancedGrammarActivity>(count);
                for (var index = 0; index < exercises.Count; index++)
                {
                    try
                    {
                        activities.Add(_definition.CreateActivity(exercises[index]));
                    }
                    catch (InvalidGrammarExerciseException ex)
                    {
                        throw new InvalidGrammarExerciseException($"Exercice {index + 1} : {ex.Message}");
                    }
                }

                if (activities.Select(activity => activity.Question).Distinct(StringComparer.OrdinalIgnoreCase).Count() != activities.Count)
                    throw new InvalidGrammarExerciseException("La génération contient des questions identiques.");
                return activities;
            }
            catch (InvalidGrammarExerciseException ex)
            {
                if (attempt == maxAttempts)
                    throw new InvalidOperationException($"Génération invalide après {maxAttempts} tentatives : {ex.Message} Aucune note n'a été ajoutée.", ex);
                onRetry?.Invoke(attempt + 1, ex.Message);
            }
        }

        throw new InvalidOperationException("La génération des exercices a échoué.");
    }

    public Task<long> AddAsync(string deckName, AdvancedGrammarActivity activity, CancellationToken cancellationToken = default)
    {
        return _anki.AddNoteAsync(deckName, AdvancedGrammarActivityDefinition.ModelName,
            _definition.ToAnkiFields(activity), new[] { "ia-generated", "english", "grammar" }, cancellationToken);
    }
}

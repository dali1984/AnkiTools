namespace AnkiTools.Application.Services;

using AnkiTools.Domain.Abstractions;

public sealed class AnkiModelValidator
{
    private readonly IAnkiConnector _anki;

    public AnkiModelValidator(IAnkiConnector anki)
    {
        _anki = anki ?? throw new ArgumentNullException(nameof(anki));
    }

    public async Task ValidateDeckAsync(string deckName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deckName);
        var decks = await _anki.GetDeckNamesAsync(cancellationToken);
        if (!decks.Contains(deckName, StringComparer.Ordinal))
            throw new InvalidOperationException($"Le paquet Anki '{deckName}' n'existe pas.");
    }

    public async Task ValidateAsync(string deckName, string modelName, IReadOnlyList<string> expectedFields,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);
        ArgumentNullException.ThrowIfNull(expectedFields);
        await ValidateDeckAsync(deckName, cancellationToken);

        var models = await _anki.GetModelNamesAsync(cancellationToken);
        if (!models.Contains(modelName, StringComparer.Ordinal))
            throw new InvalidOperationException($"Le type de note Anki '{modelName}' n'existe pas.");

        var actualFields = await _anki.GetModelFieldNamesAsync(modelName, cancellationToken);
        var missing = expectedFields.Except(actualFields, StringComparer.Ordinal).ToArray();
        var extra = actualFields.Except(expectedFields, StringComparer.Ordinal).ToArray();
        if (missing.Length > 0 || extra.Length > 0)
            throw new InvalidOperationException($"Champs Anki incompatibles. Manquants : {string.Join(", ", missing)}. Supplémentaires : {string.Join(", ", extra)}.");
    }
}

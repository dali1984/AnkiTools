namespace AnkiTools.Application.Workflows;

using System.Net;
using AnkiTools.Application.Services;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;

public sealed class SimpleVocabularyWorkflow
{
    private readonly IAnkiConnector _anki;
    private readonly ISimpleVocabularyGenerator _generator;
    private readonly AnkiModelValidator _validator;

    public SimpleVocabularyWorkflow(IAnkiConnector anki, ISimpleVocabularyGenerator generator, AnkiModelValidator validator)
    {
        _anki = anki;
        _generator = generator;
        _validator = validator;
    }

    public const string ModelName = "AnkiTools Simple Vocabulary";
    private static readonly string[] Fields = { "Front", "Back" };
    private static readonly AnkiCardTemplate Template = new("Simple", "{{Front}}", "{{Back}}");

    public async Task<bool> ValidateAsync(string deck, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateDeckAsync(deck, cancellationToken);
        var models = await _anki.GetModelNamesAsync(cancellationToken);
        if (!models.Contains(ModelName, StringComparer.Ordinal)) return false;
        await ValidateModelAsync(cancellationToken);
        return true;
    }

    public async Task EnsureModelAsync(CancellationToken cancellationToken = default)
    {
        var models = await _anki.GetModelNamesAsync(cancellationToken);
        if (!models.Contains(ModelName, StringComparer.Ordinal))
            await _anki.CreateModelAsync(ModelName, Fields, Template, cancellationToken);
        await ValidateModelAsync(cancellationToken);
    }

    private async Task ValidateModelAsync(CancellationToken cancellationToken)
    {
        var fields = await _anki.GetModelFieldNamesAsync(ModelName, cancellationToken);
        var templates = await _anki.GetModelTemplatesAsync(ModelName, cancellationToken);
        if (!fields.SequenceEqual(Fields, StringComparer.Ordinal) || templates.Count != 1 ||
            templates[0].Front.Trim() != Template.Front || templates[0].Back.Trim() != Template.Back)
            throw new InvalidOperationException($"Le type de note '{ModelName}' existe mais sa structure ou son modèle ont été modifiés. Aucune note n'a été ajoutée ; vérifiez-le dans Anki.");
    }

    public Task<SimpleVocabularyCard> GenerateAsync(string word, Language language, CancellationToken cancellationToken = default) =>
        _generator.GenerateSimpleAsync(word, language, cancellationToken);

    public Task<long> AddAsync(string deck, SimpleVocabularyCard card, Language language, CancellationToken cancellationToken = default)
    {
        var fields = new Dictionary<string, string>
        {
            ["Front"] = WebUtility.HtmlEncode(card.Front),
            ["Back"] = WebUtility.HtmlEncode(card.Back)
        };
        var languageTag = language switch
        {
            Language.English => "english",
            Language.German => "german",
            _ => throw new NotSupportedException($"Langage {language} non supporté")
        };
        return _anki.AddNoteAsync(deck, ModelName, fields, new[] { "ia-generated", languageTag }, cancellationToken);
    }
}

namespace AnkiTools.Desktop;

using System.Net.Http;
using AnkiTools.Application.Services;
using AnkiTools.Application.Workflows;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Infrastructure.AnkiConnect;
using AnkiTools.Infrastructure.OpenAI;
using Microsoft.Extensions.Configuration;

public sealed class ServiceContext : IDisposable
{
    private readonly HttpClient _httpClient = new();
    public IAnkiConnector Anki { get; }
    public AnkiModelValidator Validator { get; }
    public VocabularyWorkflow Vocabulary { get; }
    public SimpleVocabularyWorkflow SimpleVocabulary { get; }
    public AdvancedGrammarWorkflow Grammar { get; }
    public IVocabularySuggestionGenerator Suggestions { get; }
    public IVocabularyImageGenerator Images { get; }

    public ServiceContext(DesktopSettings settings)
    {
        var dotenvKey = DotNetEnv.Env.NoEnvVars().TraversePath().Load()
            .Where(pair => pair.Key == "OPENAI_API_KEY").Select(pair => pair.Value).LastOrDefault();
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets("a986530a-307e-49c9-a0eb-71f61eae1e8f", reloadOnChange: false)
            .Build();
        var apiKey = new[] { Environment.GetEnvironmentVariable("OPENAI_API_KEY"), dotenvKey, configuration["OpenAI:ApiKey"] }
            .FirstOrDefault(key => !string.IsNullOrWhiteSpace(key))
            ?? throw new InvalidOperationException("Clé OpenAI absente. Configurez OPENAI_API_KEY ou les User Secrets indiqués dans SETUP.md.");
        Anki = new AnkiConnectService(_httpClient, settings.AnkiConnectUrl);
        Validator = new AnkiModelValidator(Anki);
        var generator = new OpenAICardGenerator(apiKey);
        Suggestions = generator;
        Images = new OpenAIVocabularyImageGenerator(apiKey, settings.ImageModel);
        Vocabulary = new VocabularyWorkflow(new CardGenerationService(generator), Anki);
        SimpleVocabulary = new SimpleVocabularyWorkflow(Anki, generator, Validator);
        var definition = new AdvancedGrammarActivityDefinition();
        Grammar = new AdvancedGrammarWorkflow(Anki, new OpenAIGrammarExerciseGenerator(apiKey, definition), definition, Validator);
    }

    public void Dispose() => _httpClient.Dispose();
}

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Hosting;
using AnkiTools.Application.Services;
using AnkiTools.Application.Workflows;
using AnkiTools.Domain.Abstractions;
using AnkiTools.Domain.Models;
using AnkiTools.Infrastructure.AnkiConnect;
using AnkiTools.Infrastructure.OpenAI;

var dotenv = DotNetEnv.Env.NoEnvVars().TraversePath().Load()
    .Where(pair => pair.Key == "OPENAI_API_KEY")
    .Select(pair => pair.Value)
    .LastOrDefault();

var builder = Host.CreateDefaultBuilder(args);

// ✅ FORCER Development au démarrage
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")))
{
    Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", "Development");
}

builder.ConfigureAppConfiguration((context, config) =>
{
    Console.WriteLine($"[DEBUG] Environnement: {context.HostingEnvironment.EnvironmentName}");
    Console.WriteLine($"[DEBUG] IsDevelopment: {context.HostingEnvironment.IsDevelopment()}");

    if (context.HostingEnvironment.IsDevelopment())
    {
        config.AddUserSecrets<Program>(optional: true);
        Console.WriteLine("[DEBUG] User Secrets ajoutés");
    }
});

builder.ConfigureServices((context, services) =>
{
    var configuration = context.Configuration;

    var openAiApiKey = new[]
    {
        Environment.GetEnvironmentVariable("OPENAI_API_KEY"),
        dotenv,
        configuration["OpenAI:ApiKey"]
    }.FirstOrDefault(key => !string.IsNullOrWhiteSpace(key));

    if (openAiApiKey is null)
        throw new InvalidOperationException("Clé API OpenAI non configurée. Renseignez OPENAI_API_KEY dans le fichier .env ou dans les variables d'environnement.");

    services.AddHttpClient();
    services.AddSingleton<ICardGenerator>(_ => new OpenAICardGenerator(openAiApiKey));
    services.AddSingleton<AdvancedGrammarActivityDefinition>();
    services.AddSingleton<IGrammarExerciseGenerator>(provider => new OpenAIGrammarExerciseGenerator(
        openAiApiKey, provider.GetRequiredService<AdvancedGrammarActivityDefinition>()));
    services.AddScoped<IAnkiConnector>(provider =>
        new AnkiConnectService(provider.GetRequiredService<HttpClient>(), configuration["AnkiConnect:Url"] ?? "http://localhost:8765"));
    services.AddScoped<CardGenerationService>();
    services.AddScoped<WorkflowFactory>();
    services.AddScoped<AdvancedGrammarWorkflow>();
});

var host = builder.Build();

try
{
    using var scope = host.Services.CreateScope();
    var services = scope.ServiceProvider;
    Console.WriteLine("1. Vocabulaire anglais (exemple : legroom)");
    Console.WriteLine("2. Exercices Advanced English Grammar In Use Activities");
    var choice = ReadRequired("Votre choix");

    if (choice == "1")
    {
        var workflow = services.GetRequiredService<WorkflowFactory>().CreateWorkflow(Language.English);
        Console.WriteLine("🔄 Génération de la fiche pour 'legroom'...");
        var flashCard = await workflow.ExecuteAsync("legroom");
        Console.WriteLine($"✅ Fiche créée avec succès pour '{flashCard.Word}'");
        Console.WriteLine($"   Traduction: {flashCard.Content.Translation}");
        Console.WriteLine($"   Deck: {flashCard.DeckName}");
    }
    else if (choice == "2")
    {
        var deck = ReadRequired("Paquet Anki existant");
        var topic = ReadRequired("Sujet");
        var countText = ReadRequired("Nombre de notes (1 à 30)");
        if (!int.TryParse(countText, out var count) || count is < 1 or > 30)
            throw new ArgumentException("Le nombre de notes doit être compris entre 1 et 30.");
        var level = ReadRequired("Niveau (par exemple B2-C1)");
        var workflow = services.GetRequiredService<AdvancedGrammarWorkflow>();
        Console.WriteLine("Vérification d'Anki puis génération des exercices...");
        var activities = await workflow.GenerateAsync(deck, topic, level, count,
            onRetry: (attempt, reason) => Console.WriteLine($"Exercice invalide ({reason}) Nouvelle génération, tentative {attempt}/3..."));
        Console.WriteLine($"\nAperçu : {activities.Count} notes dans '{deck}' ({AdvancedGrammarActivityDefinition.ModelName})");
        Console.WriteLine("Vérifiez les réponses, les choix et la compatibilité avec votre modèle Anki.");
        for (var index = 0; index < activities.Count; index++)
        {
            var activity = activities[index];
            Console.WriteLine($"\n{index + 1}. Id : {activity.Id}");
            Console.WriteLine($"   Category : {activity.Category} | Unit : {activity.Unit}");
            Console.WriteLine($"   Rubric : {activity.Rubric}");
            Console.WriteLine($"   Question : {activity.Question}");
            Console.WriteLine($"   Audio : {activity.Audio}");
            Console.WriteLine($"   Choices : {string.Join(AdvancedGrammarActivityDefinition.ChoicesSeparator, activity.Choices)}");
            Console.WriteLine($"   Extra : {activity.Extra}");
        }
        Console.Write("\nAjouter ces notes ? (oui/non) : ");
        if (!string.Equals(Console.ReadLine()?.Trim(), "oui", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Annulé : aucune note n'a été ajoutée.");
            return;
        }

        var added = 0;
        foreach (var activity in activities)
        {
            try
            {
                var noteId = await workflow.AddAsync(deck, activity);
                added++;
                Console.WriteLine($"Note ajoutée : {activity.Id} (Anki : {noteId})");
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or System.Text.Json.JsonException or TaskCanceledException)
            {
                Console.Error.WriteLine($"Échec ou résultat inconnu pour {activity.Id} : {ex.Message}");
                Console.Error.WriteLine($"{added} ajout(s) confirmés sur {activities.Count}. Aucun autre ajout tenté.");
                Console.Error.WriteLine("Vérifiez cette note dans Anki avant de recommencer : elle peut avoir été ajoutée malgré l'erreur.");
                Environment.ExitCode = 1;
                return;
            }
        }
        Console.WriteLine($"✅ {added} note(s) ajoutée(s). Le nombre de cartes dépend du modèle Anki.");
    }
    else
    {
        throw new ArgumentException("Choix inconnu. Sélectionnez 1 ou 2.");
    }
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Erreur: {ex.Message}");
    Environment.ExitCode = 1;
}

static string ReadRequired(string label)
{
    Console.Write($"{label} : ");
    var value = Console.ReadLine()?.Trim();
    return string.IsNullOrWhiteSpace(value)
        ? throw new ArgumentException($"{label} est obligatoire.")
        : value;
}

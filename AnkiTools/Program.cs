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
    services.AddSingleton(_ => new OpenAICardGenerator(openAiApiKey));
    services.AddSingleton<ICardGenerator>(provider => provider.GetRequiredService<OpenAICardGenerator>());
    services.AddSingleton<IVocabularySuggestionGenerator>(provider => provider.GetRequiredService<OpenAICardGenerator>());
    services.AddSingleton<IVocabularyImageGenerator>(_ => new OpenAIVocabularyImageGenerator(openAiApiKey,
        configuration["OpenAI:ImageModel"] ?? throw new InvalidOperationException("Le modèle d'image OpenAI n'est pas configuré (OpenAI:ImageModel).")));
    services.AddSingleton<AdvancedGrammarActivityDefinition>();
    services.AddSingleton<IGrammarExerciseGenerator>(provider => new OpenAIGrammarExerciseGenerator(
        openAiApiKey, provider.GetRequiredService<AdvancedGrammarActivityDefinition>()));
    services.AddScoped<IAnkiConnector>(provider =>
        new AnkiConnectService(provider.GetRequiredService<HttpClient>(), configuration["AnkiConnect:Url"] ?? "http://localhost:8765"));
    services.AddScoped<CardGenerationService>();
    services.AddScoped<AnkiModelValidator>();
    services.AddScoped<VocabularyWorkflow>();
    services.AddScoped<AdvancedGrammarWorkflow>();
});

var host = builder.Build();

try
{
    using var scope = host.Services.CreateScope();
    var services = scope.ServiceProvider;
    Console.WriteLine("1. Vocabulaire");
    Console.WriteLine("2. Exercices Advanced English Grammar In Use Activities");
    var choice = ReadRequired("Votre choix");

    if (choice == "1")
    {
        Console.WriteLine("Langue : 1. Anglais  2. Allemand");
        var language = ReadRequired("Votre choix") switch
        {
            "1" => Language.English,
            "2" => Language.German,
            _ => throw new ArgumentException("Langue inconnue. Sélectionnez 1 ou 2.")
        };
        var deck = ReadRequired("Paquet Anki existant");
        Console.WriteLine("1. Un mot ou une expression");
        Console.WriteLine("2. Plusieurs mots ou expressions");
        Console.WriteLine("3. Mots proposés par l'IA");
        var mode = ReadRequired("Votre choix");
        string? level = null;
        string? domain = null;
        var count = 0;
        IReadOnlyList<string>? words = null;
        if (mode == "1")
        {
            words = new[] { ReadRequired("Mot ou expression") };
        }
        else if (mode == "2")
        {
            words = ReadRequired("Mots ou expressions séparés par des points-virgules").Split(';')
                .Select(word => word.Trim()).ToArray();
            if (words.Count is < 1 or > 30 || words.Any(string.IsNullOrWhiteSpace) ||
                words.Distinct(StringComparer.OrdinalIgnoreCase).Count() != words.Count)
                throw new ArgumentException("Saisissez entre 1 et 30 mots ou expressions non vides et distincts.");
        }
        else if (mode == "3")
        {
            if (!int.TryParse(ReadRequired("Nombre de mots (1 à 30)"), out count) || count is < 1 or > 30)
                throw new ArgumentException("Le nombre de mots doit être compris entre 1 et 30.");
            level = ReadRequired("Niveau (par exemple B2)");
            Console.Write("Domaine facultatif (Entrée pour tous les domaines) : ");
            domain = Console.ReadLine() ?? throw new InvalidOperationException("Saisie interrompue.");
            domain = string.IsNullOrWhiteSpace(domain) ? null : domain.Trim();
        }
        else
        {
            throw new ArgumentException("Choix inconnu. Sélectionnez 1, 2 ou 3.");
        }

        if (mode != "3")
            level = ReadRequired("Niveau des phrases (par exemple A1 ou B2)");
        var imageChoice = ReadRequired("Générer une image par fiche ? (oui/non)");
        if (!string.Equals(imageChoice, "oui", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(imageChoice, "non", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Répondez oui ou non pour la génération d'images.");
        var includeImages = string.Equals(imageChoice, "oui", StringComparison.OrdinalIgnoreCase);
        if (includeImages)
            Console.WriteLine("La génération d'images utilise OpenAI et entraîne des frais supplémentaires par image.");

        await services.GetRequiredService<AnkiModelValidator>().ValidateDeckAsync(deck);
        if (mode == "3")
        {
            Console.WriteLine("Recherche de mots par l'IA...");
            words = await services.GetRequiredService<IVocabularySuggestionGenerator>()
                .GenerateWordsAsync(language, level!, domain, count);
        }
        if (words is null)
            throw new InvalidOperationException("La liste des mots est absente.");
        Console.WriteLine($"\nMots à ajouter dans '{deck}' : {string.Join("; ", words)}");
        Console.Write("Générer et ajouter ces fiches ? (oui/non) : ");
        if (!string.Equals(Console.ReadLine()?.Trim(), "oui", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Annulé : aucune note n'a été ajoutée.");
            return;
        }

        var workflow = services.GetRequiredService<VocabularyWorkflow>();
        var added = 0;
        foreach (var word in words)
        {
            FlashCard flashCard;
            try
            {
                Console.WriteLine($"Génération pour '{word}'...");
                flashCard = await workflow.GenerateAsync(word, language, deck,
                    onRetry: attempt => Console.WriteLine($"Les phrases ne contiennent pas toutes la forme exacte ; nouvelle tentative {attempt}/3..."),
                    level: level!);
                if (includeImages)
                {
                    Console.WriteLine($"Génération de l'image pour '{word}'...");
                    flashCard.ImagePng = await services.GetRequiredService<IVocabularyImageGenerator>().GenerateAsync(flashCard);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or System.Text.Json.JsonException or TaskCanceledException or System.ClientModel.ClientResultException)
            {
                Console.Error.WriteLine($"Échec de génération pour '{word}' : {ex.Message}");
                Console.Error.WriteLine($"{added} ajout(s) confirmés sur {words.Count}. Aucun autre ajout tenté.");
                Environment.ExitCode = 1;
                return;
            }
            try
            {
                await workflow.AddAsync(flashCard);
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or System.Text.Json.JsonException or TaskCanceledException)
            {
                Console.Error.WriteLine($"Échec ou résultat inconnu pour '{word}' : {ex.Message}");
                Console.Error.WriteLine($"{added} ajout(s) confirmés sur {words.Count}. Aucun autre ajout tenté.");
                Console.Error.WriteLine("Vérifiez dans Anki avant de recommencer : cette note peut avoir été ajoutée malgré l'erreur.");
                Environment.ExitCode = 1;
                return;
            }
            added++;
            Console.WriteLine($"✅ Fiche ajoutée : {flashCard.Word} — {flashCard.Content.Translation}");
        }
        Console.WriteLine($"{added} fiche(s) ajoutée(s) dans '{deck}'.");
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

    Console.WriteLine("Synchronisation de la collection Anki...");
    try
    {
        await services.GetRequiredService<IAnkiConnector>().SyncAsync();
        Console.WriteLine("Demande de synchronisation acceptée par AnkiConnect. Vérifiez son état dans Anki.");
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or System.Text.Json.JsonException or TaskCanceledException)
    {
        Console.Error.WriteLine($"Les notes ont été ajoutées localement, mais la synchronisation n'a pas pu être confirmée : {ex.Message}");
        Console.Error.WriteLine("Vérifiez la synchronisation dans Anki ; il n'est pas nécessaire de recréer les notes.");
        Environment.ExitCode = 1;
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

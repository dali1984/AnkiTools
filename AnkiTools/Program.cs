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
    services.AddScoped<IAnkiConnector>(provider =>
        new AnkiConnectService(provider.GetRequiredService<HttpClient>(), configuration["AnkiConnect:Url"] ?? "http://localhost:8765"));
    services.AddScoped<CardGenerationService>();
    services.AddScoped<WorkflowFactory>();
});

var host = builder.Build();

// Exemple d'utilisation
try
{
    // ✅ Créer un SCOPE pour les services Scoped
    using var scope = host.Services.CreateScope();
    var services = scope.ServiceProvider;
    
    var workflowFactory = services.GetRequiredService<WorkflowFactory>();

    // Créer un workflow pour l'anglais
    var englishWorkflow = workflowFactory.CreateWorkflow(Language.English);

    // Générer une fiche pour le mot "legroom"
    Console.WriteLine("🔄 Génération de la fiche pour 'legroom'...");
    var flashCard = await englishWorkflow.ExecuteAsync("legroom");

    Console.WriteLine($"✅ Fiche créée avec succès pour '{flashCard.Word}'");
    Console.WriteLine($"   Traduction: {flashCard.Content.Translation}");
    Console.WriteLine($"   Deck: {flashCard.DeckName}");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Erreur: {ex.Message}");
    Environment.Exit(1);
}

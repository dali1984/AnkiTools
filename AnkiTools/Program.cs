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
        config.AddUserSecrets<Program>(optional: false);
        Console.WriteLine("[DEBUG] User Secrets ajoutés");
    }
});

builder.ConfigureServices((context, services) =>
{
    var configuration = context.Configuration;

    Console.WriteLine("[DEBUG] ===== Configuration Debug =====");
    Console.WriteLine($"[DEBUG] OpenAI:ApiKey exists: {configuration["OpenAI:ApiKey"] != null}");
    Console.WriteLine($"[DEBUG] OpenAI:ApiKey value: {configuration["OpenAI:ApiKey"]}");
    Console.WriteLine($"[DEBUG] OPENAI_API_KEY env: {Environment.GetEnvironmentVariable("OPENAI_API_KEY")}");
    Console.WriteLine("[DEBUG] ==============================");

    var openAiApiKey = configuration["OpenAI:ApiKey"] ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");

    if (string.IsNullOrWhiteSpace(openAiApiKey))
        throw new InvalidOperationException("Clé API OpenAI non configurée.");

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

    // Générer une fiche pour le mot "swing"
    Console.WriteLine("🔄 Génération de la fiche pour 'swing'...");
    var flashCard = await englishWorkflow.ExecuteAsync("swing");

    Console.WriteLine($"✅ Fiche créée avec succès pour '{flashCard.Word}'");
    Console.WriteLine($"   Traduction: {flashCard.Content.Translation}");
    Console.WriteLine($"   Deck: {flashCard.DeckName}");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Erreur: {ex.Message}");
    Environment.Exit(1);
}

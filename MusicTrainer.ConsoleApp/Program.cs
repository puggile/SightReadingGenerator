// See https://aka.ms/new-console-template for more information
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MusicTrainer.ConsoleApp;
using MusicTrainer.Core.Interfaces;
using MusicTrainer.Core.Settings;
using MusicTrainer.Infrastructure.Services;
using System.Diagnostics;

Console.WriteLine("=== Music Trainer: System Test ===");

// 1. Setup Dependency Injection
var serviceProvider = ConfigureServices();

// 2. Otteniamo i servizi
var generator = serviceProvider.GetRequiredService<IMusicGenerator>();
var converter = serviceProvider.GetRequiredService<IScoreConverter>();

// Recuperiamo la configurazione per leggere il nome del provider
var config = serviceProvider.GetRequiredService<IConfiguration>(); // Necessario using Microsoft.Extensions.Configuration
var activeProvider = config.GetValue<string>("LlmSettings:ActiveProvider");

// LOOP PRINCIPALE
while (true)
{
    try
    {
        // 1. Ottieni input utente interattivo
        var request = ConsoleMenu.GetUserOptions(activeProvider);

        Console.WriteLine("Generazione in corso... (Attendere prego)");

        // 2. Pipeline
        var score = await generator.GenerateScoreAsync(request);
        string outputDir = Path.Combine(Directory.GetCurrentDirectory(), "Output");
        string abcPath = await converter.SaveAbcFileAsync(score, outputDir);
        string xmlPath = await converter.ConvertToMusicXmlAsync(abcPath);
        string pdfPath = await converter.ConvertToPdfAsync(xmlPath);

        Console.WriteLine($"\n[SUCCESS] PDF PRONTO: {pdfPath}");

        // Apri PDF
        Process.Start(new ProcessStartInfo { FileName = pdfPath, UseShellExecute = true });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[ERROR] {ex.Message}");
    }

    Console.WriteLine("\nVuoi generare un altro spartito? (s/n)");
    if (Console.ReadLine()?.ToLower() != "s") break;
}

static ServiceProvider ConfigureServices()
{
    var services = new ServiceCollection();

    // 1. Costruiamo la Configurazione
    var configuration = new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
        .Build();

    services.AddSingleton<IConfiguration>(configuration);

    // 2. Registriamo la configurazione nel container DI
    // Questo mappa la sezione radice del JSON sulla classe AppSettings
    services.Configure<AppSettings>(configuration);


    // 3. LOGICA DI SELEZIONE PROVIDER
    // Leggiamo solo il valore "ActiveProvider" dal JSON
    var activeProvider = configuration.GetValue<string>("LlmSettings:ActiveProvider");
    if (activeProvider == null)
    {
        throw new Exception("File appsettings.json not found");
    }

    if (activeProvider.Equals("OpenRouter", StringComparison.OrdinalIgnoreCase))
    {
        // OpenROuter
        services.AddHttpClient<IMusicGenerator, OpenRouterMusicGenerator>(client =>
        {
            client.Timeout = TimeSpan.FromMinutes(15);
        });
    }
    else if (activeProvider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
    {
        // Ollama
        services.AddHttpClient<IMusicGenerator, OllamaMusicGenerator>(client =>
        {
            client.Timeout = TimeSpan.FromMinutes(15);
        });
    }
    else
    {
        throw new Exception($"Provider '{activeProvider}' non riconosciuto in appsettings.json");
    }
    
    // Registrazione Converter
    services.AddSingleton<IScoreConverter, LocalScoreConverter>();

    return services.BuildServiceProvider();
}

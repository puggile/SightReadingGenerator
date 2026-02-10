using Microsoft.Extensions.Options;
using MusicTrainer.Core.Enums;
using MusicTrainer.Core.Interfaces;
using MusicTrainer.Core.Models;
using MusicTrainer.Core.Settings;
using MusicTrainer.Infrastructure.Ollama.Models;
using MusicTrainer.Infrastructure.Utils;
using System.Text;
using System.Text.Json;

namespace MusicTrainer.Infrastructure.Services
{
    public class OllamaMusicGenerator : IMusicGenerator
    {
        private readonly HttpClient _httpClient;
        private readonly OllamaSettings _settings;
        public OllamaMusicGenerator(HttpClient httpClient, IOptions<AppSettings> options)
        {
            _httpClient = httpClient;
            _settings = options.Value.LlmSettings.Ollama;
        }

        public async Task<GeneratedScore> GenerateScoreAsync(GenerationOptions options)
        {
            var userPrompt = PromptBuilder.BuildUserPrompt(options);
            Console.WriteLine();
            Console.WriteLine(userPrompt);
            Console.WriteLine();

            var requestPayload = new OllamaRequest
            {
                Model = _settings.ModelName,
                Prompt = userPrompt,
                Stream = false,
                Options = new OllamaOptions
                {
                    Temperature = _settings.Temperature,
                }
            };

            if (_settings.Think != null)
            {
                if (bool.TryParse((string)_settings.Think, out bool value))
                {
                    requestPayload.SetThink(value);
                }
                else
                {
                    requestPayload.SetThink((string)_settings.Think);
                }
            }

            // ... Codice HTTP Standard (uguale a prima) ...
            var jsonContent = JsonSerializer.Serialize(requestPayload);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync(_settings.BaseUrl, content);
                response.EnsureSuccessStatusCode();

                var responseString = await response.Content.ReadAsStringAsync();
                var ollamaResponse = JsonSerializer.Deserialize<OllamaResponse>(responseString);

                if (ollamaResponse == null || string.IsNullOrWhiteSpace(ollamaResponse.Response))
                    throw new Exception("Ollama ha restituito una risposta vuota.");

                // 2. Pipeline di Pulizia Aggressiva
                string cleanBody = AbcTimeFixer.CleanLlmOutput(ollamaResponse.Response);
                string sanitizedBody = AbcTimeFixer.SanitizeAndFixStructure(cleanBody); // Nuova logica
                var abcFixing = AbcTimeFixer.FixTiming(sanitizedBody, options.TimeSignature == TimeSignature.FourFour ? "4/4" : "2/4");

                string finalAbc = PromptBuilder.BuildHeader(options) + abcFixing;

                Console.WriteLine();
                Console.WriteLine(finalAbc);
                Console.WriteLine();

                return new GeneratedScore(finalAbc, "Sight Reading Exercise", options.Key);
            }
            catch (Exception ex)
            {
                throw new Exception($"Errore Ollama: {ex.Message}", ex);
            }
        }
    }
}
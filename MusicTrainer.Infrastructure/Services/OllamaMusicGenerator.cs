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

            var jsonContent = JsonSerializer.Serialize(requestPayload);
            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");


            OllamaResponse? ollamaResponse;
            try
            {
                var response = await _httpClient.PostAsync(_settings.BaseUrl, content);
                response.EnsureSuccessStatusCode();

                var responseString = await response.Content.ReadAsStringAsync();
                ollamaResponse = JsonSerializer.Deserialize<OllamaResponse>(responseString);

                if (ollamaResponse == null || string.IsNullOrWhiteSpace(ollamaResponse.Response))
                    throw new Exception("Ollama ha restituito una risposta vuota.");
            }
            catch (Exception ex)
            {
                throw new Exception($"Errore Ollama: {ex.Message}", ex);
            }

            // ----------------------------------------------------------
            string abcFixing;
            try
            {
                abcFixing = AbcTimeFixer.FullCleanUp(ollamaResponse.Response,
                    options.TimeSignature == TimeSignature.FourFour ? "4/4" : "2/4");
            }
            catch (Exception e)
            {
                throw new Exception($"Errore new fixing della prima risposta da OpenRouter: {e.Message}", e);

            }

            var enrichPrompt = PromptBuilder.BuildEnrichPrompt(abcFixing, options);
            Console.WriteLine();
            Console.WriteLine(enrichPrompt);
            Console.WriteLine();

            var requestEnrichPayload = new OllamaRequest
            {
                Model = _settings.ModelName,
                Prompt = enrichPrompt,
                Stream = false,
                Options = new OllamaOptions
                {
                    Temperature = _settings.Temperature,
                }
            };

            var jsonEnrichContent = JsonSerializer.Serialize(requestEnrichPayload);
            var enrichContent = new StringContent(jsonEnrichContent, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync(_settings.BaseUrl, enrichContent);
                response.EnsureSuccessStatusCode();

                var responseString = await response.Content.ReadAsStringAsync();
                ollamaResponse = JsonSerializer.Deserialize<OllamaResponse>(responseString);

                if (ollamaResponse == null || string.IsNullOrWhiteSpace(ollamaResponse.Response))
                    throw new Exception("Ollama ha restituito una risposta vuota.");
            }
            catch (Exception ex)
            {
                throw new Exception($"Errore generazione enrich Ollama: {ex.Message}", ex);
            }

            var finalAbc = PromptBuilder.BuildHeader(options) + ollamaResponse.Response;

            Console.WriteLine();
            Console.WriteLine(finalAbc);
            Console.WriteLine();

            return new GeneratedScore(finalAbc, "Sight Reading Exercise", options.Key);
        }
    }
}
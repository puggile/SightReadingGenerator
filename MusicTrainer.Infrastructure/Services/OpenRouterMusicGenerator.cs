using MusicTrainer.Core.Enums;
using MusicTrainer.Core.Interfaces;
using MusicTrainer.Core.Models;
using MusicTrainer.Core.Settings;
using MusicTrainer.Infrastructure.OpenRouter.Models;
using MusicTrainer.Infrastructure.Utils;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace MusicTrainer.Infrastructure.Services
{
    public class OpenRouterMusicGenerator : IMusicGenerator
    {
        private readonly HttpClient _httpClient;
        private readonly OpenRouterSettings _settings;

        public OpenRouterMusicGenerator(HttpClient httpClient, IOptions<AppSettings> options)
        {
            _httpClient = httpClient;
            _settings = options.Value.LlmSettings.OpenRouter;

            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_settings.ApiKey}");
            _httpClient.DefaultRequestHeaders.Add("HTTP-Referer", "http://musictrainer.local");
            _httpClient.DefaultRequestHeaders.Add("X-Title", "MusicTrainer Console");
        }

        public async Task<GeneratedScore> GenerateScoreAsync(GenerationOptions options)
        {
            var userPrompt = PromptBuilder.BuildUserPrompt(options);
            Console.WriteLine();
            Console.WriteLine(userPrompt);
            Console.WriteLine();

            var requestBody = new OpenRouterRequest
            {
                Model = _settings.ModelName,
                Temperature = _settings.Temperature,
                Messages = new List<OpenRouterMessage>
                {
                    new OpenRouterMessage("user", userPrompt)
                }
            };

            try
            {
                var response = await _httpClient.PostAsJsonAsync(_settings.BaseUrl, requestBody);

                if (!response.IsSuccessStatusCode)
                {
                    string errorBody = await response.Content.ReadAsStringAsync();
                    throw new Exception($"OpenRouter Error ({response.StatusCode}): {errorBody}");
                }

                var result = await response.Content.ReadFromJsonAsync<OpenRouterResponse>();
                string rawContent = result?.Choices?.FirstOrDefault()?.Message?.Content
                                    ?? throw new Exception("Risposta vuota da OpenRouter");

                // 2. Pipeline di Pulizia Aggressiva
                string cleanBody = AbcTimeFixer.CleanLlmOutput(rawContent);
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
                throw new Exception($"Errore generazione OpenRouter: {ex.Message}", ex);
            }
        }
    }
}

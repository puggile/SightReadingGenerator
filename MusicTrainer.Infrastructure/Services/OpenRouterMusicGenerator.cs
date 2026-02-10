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
                Messages = [new OpenRouterMessage("user", userPrompt)]
            };

            string rawContent;
            try
            {
                var response = await _httpClient.PostAsJsonAsync(_settings.BaseUrl, requestBody);

                if (!response.IsSuccessStatusCode)
                {
                    string errorBody = await response.Content.ReadAsStringAsync();
                    throw new Exception($"OpenRouter Error ({response.StatusCode}): {errorBody}");
                }
                var result = await response.Content.ReadFromJsonAsync<OpenRouterResponse>();
                rawContent = result?.Choices?.FirstOrDefault()?.Message?.Content
                                    ?? throw new Exception("Risposta vuota da OpenRouter");
            }
            catch (Exception ex)
            {
                throw new Exception($"Errore generazione OpenRouter: {ex.Message}", ex);
            }

            // ----------------------------------------------------------
            string abcFixing;
            try
            {
                abcFixing = AbcTimeFixer.FullCleanUp(rawContent,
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

            var enrichBody = new OpenRouterRequest
            {
                Model = _settings.ModelName,
                Temperature = _settings.Temperature,
                Messages = [new OpenRouterMessage("user", enrichPrompt)]
            };

            try
            {
                var response = await _httpClient.PostAsJsonAsync(_settings.BaseUrl, enrichBody);

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    throw new Exception($"OpenRouter Error Enrich ({response.StatusCode}): {errorBody}");
                }
                var result = await response.Content.ReadFromJsonAsync<OpenRouterResponse>();
                rawContent = result?.Choices?.FirstOrDefault()?.Message?.Content
                             ?? throw new Exception("Enrich risposta vuota da OpenRouter");
            }
            catch (Exception ex)
            {
                throw new Exception($"Errore generazione enrich OpenRouter: {ex.Message}", ex);
            }

            var finalAbc = PromptBuilder.BuildHeader(options) + rawContent;

            Console.WriteLine();
            Console.WriteLine(finalAbc);
            Console.WriteLine();

            return new GeneratedScore(finalAbc, "Sight Reading Exercise", options.Key);
            
        }
    }
}

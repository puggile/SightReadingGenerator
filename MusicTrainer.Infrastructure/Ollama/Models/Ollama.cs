using System.Text.Json.Serialization;

namespace MusicTrainer.Infrastructure.Ollama.Models
{
    // DTO per la richiesta verso /api/generate
    internal class OllamaRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; }

        [JsonPropertyName("prompt")]
        public string Prompt { get; set; }

        [JsonPropertyName("system")]
        public string SystemPrompt { get; set; }

        [JsonPropertyName("stream")]
        public bool Stream { get; set; } = false; // Per ora niente streaming, vogliamo la risposta intera

        //Can be a boolean (true/false) or a string ("high", "medium", "low") for supported models.
        [JsonPropertyName("think")]
        public object? Think { get; set; }

        [JsonPropertyName("options")]
        public OllamaOptions Options { get; set; }

        public void SetThink(bool value) => Think = value;
        public void SetThink(string value) => Think = value;
        public void ClearThink() => Think = null;
    }

    internal class OllamaOptions
    {
        [JsonPropertyName("temperature")]
        public float Temperature { get; set; } // Controlleremo la creatività
    }

    // DTO per la risposta
    internal class OllamaResponse
    {
        [JsonPropertyName("response")]
        public string Response { get; set; }

        [JsonPropertyName("done")]
        public bool Done { get; set; }
    }
}
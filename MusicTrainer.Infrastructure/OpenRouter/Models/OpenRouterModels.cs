using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace MusicTrainer.Infrastructure.OpenRouter.Models
{
    // Richiesta
    public class OpenRouterRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; }

        [JsonPropertyName("messages")]
        public List<OpenRouterMessage> Messages { get; set; }

        [JsonPropertyName("temperature")]
        public float Temperature { get; set; }
    }

    public class OpenRouterMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } // "system" o "user"

        [JsonPropertyName("content")]
        public string Content { get; set; }

        public OpenRouterMessage(string role, string content)
        {
            Role = role;
            Content = content;
        }
    }

    // Risposta
    public class OpenRouterResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("choices")]
        public List<OpenRouterChoice> Choices { get; set; }
    }

    public class OpenRouterChoice
    {
        [JsonPropertyName("message")]
        public OpenRouterMessage Message { get; set; }

        [JsonPropertyName("finish_reason")]
        public string FinishReason { get; set; }
    }
}

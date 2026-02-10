namespace MusicTrainer.Core.Settings
{
    public class AppSettings
    {
        public LlmSettingsRoot LlmSettings { get; set; } // Root
        public ToolSettings ToolSettings { get; set; }
    }

    public class LlmSettingsRoot
    {
        public string ActiveProvider { get; set; } // "OpenRouter" o "Ollama"
        public OpenRouterSettings OpenRouter { get; set; }
        public OllamaSettings Ollama { get; set; }
    }

    public class OpenRouterSettings
    {
        public string ApiKey { get; set; }
        public string ModelName { get; set; }
        public string BaseUrl { get; set; }
        public float Temperature { get; set; }
    }

    public class OllamaSettings
    {
        public string ModelName { get; set; }
        public string BaseUrl { get; set; }
        public float Temperature { get; set; }
        public object? Think { get; set; }
    }

    public class ToolSettings
    {
        public string MuseScorePath { get; set; }
        public string PythonVenvPath { get; set; }
        public string Abc2XmlScriptPath { get; set; }
        public string OutputDirectory { get; set; }
    }
}

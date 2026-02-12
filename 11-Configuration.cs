using System.Text.Json;
using Zc.DotDocCN.Utils;

namespace Zc.DotDocCN;

public class DotDocConfig
{
    public AiConfig Ai { get; set; } = new();
    public OutputConfig Output { get; set; } = new();

    public class AiConfig
    {
        public string Endpoint { get; set; } = "http://localhost:11434/v1";
        public string ModelId { get; set; } = "llama3.2:latest";
        public int TimeoutSeconds { get; set; } = 60;
    }

    public class OutputConfig
    {
        public string TranslationsFolder { get; set; } = "translations";
        public string DocsFolder { get; set; } = "docs";
    }

    public static DotDocConfig Load()
    {
        var configPath = Path.Combine(PathHelper.DataRoot, "config.json");
        if (!File.Exists(configPath))
        {
            var defaultConfig = new DotDocConfig();
            var json = JsonSerializer.Serialize(defaultConfig, new JsonSerializerOptions { WriteIndented = true });
            Directory.CreateDirectory(Path.GetDirectoryName(configPath)!);
            File.WriteAllText(configPath, json);
            return defaultConfig;
        }

        var jsonText = File.ReadAllText(configPath);
        return JsonSerializer.Deserialize<DotDocConfig>(jsonText) ?? new DotDocConfig();
    }
}
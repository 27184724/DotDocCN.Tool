namespace Zc.DotDocCN;

public class TranslationIndexEntry
{
    public string TranslationFile { get; set; } = string.Empty;
    public DateTime LastUpdated { get; set; }
    public List<string> TranslatedClasses { get; set; } = new();
}
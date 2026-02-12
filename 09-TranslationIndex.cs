using System.Text.Encodings.Web;
using System.Text.Json;
using Zc.DotDocCN.Utils;

namespace Zc.DotDocCN.Cache;

public class TranslationIndex
{
    private Dictionary<string, Dictionary<string, TranslationIndexEntry>> _index;
    private readonly string _indexPath;

    public TranslationIndex()
    {
        _indexPath = PathHelper.IndexFilePath;
        Load();
    }

    private void Load()
    {
        if (File.Exists(_indexPath))
        {
            var json = File.ReadAllText(_indexPath);
            _index = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, TranslationIndexEntry>>>(json)
                     ?? new();
        }
        else
        {
            _index = new();
        }
    }

    public void Save()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        var json = JsonSerializer.Serialize(_index, options);
        File.WriteAllText(_indexPath, json);
    }

    public HashSet<string> GetTranslatedClasses(string assemblyName, string version)
    {
        if (_index.TryGetValue(assemblyName, out var versions) &&
            versions.TryGetValue(version, out var entry))
            return new HashSet<string>(entry.TranslatedClasses);
        return new HashSet<string>();
    }

    public void AddTranslatedClasses(string assemblyName, string version, List<string> classNames, string translationFilePath)
    {
        if (!_index.ContainsKey(assemblyName))
            _index[assemblyName] = new();
        if (!_index[assemblyName].ContainsKey(version))
        {
            _index[assemblyName][version] = new TranslationIndexEntry
            {
                TranslationFile = translationFilePath,
                LastUpdated = DateTime.Now,
                TranslatedClasses = new List<string>()
            };
        }

        var entry = _index[assemblyName][version];
        entry.TranslatedClasses.AddRange(classNames.Except(entry.TranslatedClasses));
        entry.LastUpdated = DateTime.Now;
        Save();
    }
}
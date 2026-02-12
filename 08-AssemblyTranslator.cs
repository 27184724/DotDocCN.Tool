using System.Xml.Linq;
using Zc.DocDocCN.Translators;
using Zc.DotDocCN.Cache;
using Zc.DotDocCN.Utils;

namespace Zc.DotDocCN.Translators;

public class AssemblyTranslator
{
    private readonly AITranslator _aiTranslator;
    private readonly TranslationIndex _index = new();

    public AssemblyTranslator(DotDocConfig.AiConfig aiConfig)
    {
        _aiTranslator = new AITranslator(aiConfig);
    }

    public async Task<bool> TranslateAssemblyAsync(AssemblyReferenceInfo asm, HashSet<string> usedTypeNames)
    {
        if (string.IsNullOrEmpty(asm.XmlDocPath) || !File.Exists(asm.XmlDocPath))
        {
            Console.WriteLine($"   ⚠️ 未找到 {asm.AssemblyName} 的XML文档，跳过");
            return false;
        }

        var translatedClasses = _index.GetTranslatedClasses(asm.AssemblyName, asm.Version);
        var typesToTranslate = usedTypeNames.Except(translatedClasses).ToList();
        if (typesToTranslate.Count == 0)
        {
            Console.WriteLine($"   ✅ {asm.AssemblyName} v{asm.Version} 所有需要的类均已翻译");
            return true;
        }
        Console.WriteLine($"  示例类名: {typesToTranslate.FirstOrDefault()}");
        Console.WriteLine($"   🔍 需翻译 {typesToTranslate.Count} 个类");

        var xmlDoc = XDocument.Load(asm.XmlDocPath);
        var members = xmlDoc.Descendants("member").ToDictionary(m => m.Attribute("name")?.Value ?? "");

        int translatedCount = 0;
        foreach (var typeName in typesToTranslate)
        {
            //var classMemberKey = $"T:{typeName}";
            var classMemberKey = $"T:{typeName}";  // 此时 typeName = "System.String"
            if (members.TryGetValue(classMemberKey, out var classNode))
            {
                await TranslateElementAsync(classNode);
                translatedCount++;
            }
        }

        if (translatedCount > 0)
        {
            var outputPath = PathHelper.GetAssemblyTranslationPath(asm);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            xmlDoc.Save(outputPath);
            _index.AddTranslatedClasses(asm.AssemblyName, asm.Version, typesToTranslate, outputPath);
            Console.WriteLine($"   💾 已保存翻译缓存: {Path.GetFileName(outputPath)}");
        }
        return true;
    }

    private async Task TranslateElementAsync(XElement element)
    {
        foreach (var child in element.DescendantNodes().OfType<XElement>())
        {
            if (!child.HasElements && !string.IsNullOrWhiteSpace(child.Value))
            {
                var original = child.Value.Trim();
                if (!original.ContainsChinese())
                {
                    child.Value = await _aiTranslator.TranslateAsync(original);
                    await Task.Delay(50);
                }
            }
        }
    }
}
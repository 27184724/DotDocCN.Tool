using System.Text;
using System.Xml.Linq;
using Zc.DotDocCN.Utils;

namespace Zc.DotDocCN.Generators;

public class DocumentationGenerator
{
    /// <summary>
    /// 为指定程序集生成一个包含所有已翻译类的综合 Markdown 文档
    /// </summary>
    public void GenerateAssemblyMarkdown(AssemblyReferenceInfo asm, IEnumerable<string> classNames)
    {
        var translationPath = PathHelper.GetAssemblyTranslationPath(asm);
        if (!File.Exists(translationPath))
        {
            Console.WriteLine($"   ⚠️ 翻译缓存不存在，无法生成文档: {translationPath}");
            return;
        }

        var xmlDoc = XDocument.Load(translationPath);
        var members = xmlDoc.Descendants("member").ToDictionary(
            m => m.Attribute("name")?.Value ?? "",
            m => m);

        var sb = new StringBuilder();
        sb.AppendLine($"# {asm.AssemblyName} v{asm.Version} API 参考（中文）");
        sb.AppendLine();

        foreach (var className in classNames.OrderBy(c => c))
        {
            var classKey = $"T:{className}";
            if (!members.TryGetValue(classKey, out var classNode))
                continue;

            // 类摘要
            var summary = classNode.Element("summary")?.Value.Trim() ?? "*无摘要*";
            sb.AppendLine($"## {className}");
            sb.AppendLine();
            sb.AppendLine(summary);
            sb.AppendLine();

            // 收集属性
            var properties = members
                .Where(m => m.Key.StartsWith($"P:{className}."))
                .Select(m => new
                {
                    Name = m.Key,
                    Summary = m.Value.Element("summary")?.Value.Trim() ?? ""
                })
                .OrderBy(m => m.Name)
                .ToList();

            if (properties.Any())
            {
                sb.AppendLine("### 属性");
                foreach (var p in properties)
                {
                    var simpleName = p.Name.Substring(p.Name.LastIndexOf('.') + 1);
                    sb.AppendLine($"- **{simpleName}**：{p.Summary}");
                }
                sb.AppendLine();
            }

            // 收集方法
            var methods = members
                .Where(m => m.Key.StartsWith($"M:{className}.") && !m.Key.Contains(".ctor"))
                .Select(m => new
                {
                    Name = m.Key,
                    Summary = m.Value.Element("summary")?.Value.Trim() ?? ""
                })
                .OrderBy(m => m.Name)
                .ToList();

            if (methods.Any())
            {
                sb.AppendLine("### 方法");
                foreach (var m in methods)
                {
                    var signature = m.Name.ToSimpleSignature();
                    sb.AppendLine($"- **{signature}**：{m.Summary}");
                }
                sb.AppendLine();
            }
        }

        var outputPath = PathHelper.GetAssemblyDocPath(asm);
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
        Console.WriteLine($"   📘 已生成程序集文档: {outputPath}");
    }

    // 保持兼容旧调用（如果你在 Program.cs 里调用了 GenerateAll）
    public void GenerateAll(AssemblyReferenceInfo asm, IEnumerable<string> classNames)
        => GenerateAssemblyMarkdown(asm, classNames);
}
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using Zc.DotDocCN.Analyzers;
using Zc.DotDocCN.Cache;
using Zc.DotDocCN.Generators;
using Zc.DotDocCN.Translators;
using Zc.DotDocCN.Utils;

namespace Zc.DotDocCN;

class Program
{
    static async Task Main(string[] args)
    {
        Environment.SetEnvironmentVariable("MSBUILD_EXE_PATH", null);
        Environment.SetEnvironmentVariable("MSBUILDUSERPROFILE", Path.GetTempPath());

        Console.WriteLine("Zc.DotDocCN - .NET API 文档中文翻译工具");
        Console.WriteLine("==========================================");
        Console.WriteLine();

        if (args.Length == 0)
        {
            Console.WriteLine("❌ 错误：没有指定要分析的项目文件。");
            Console.WriteLine();
            Console.WriteLine("用法：");
            Console.WriteLine("  dotdoc-cn <项目文件.csproj 或 解决方案.sln>");
            Console.WriteLine();
            Console.WriteLine("示例：");
            Console.WriteLine("  dotdoc-cn \"C:\\MyProject\\MyApp.csproj\"");
            Console.WriteLine("  dotdoc-cn \".\\src\\MyApp\\MyApp.csproj\"");
            Console.WriteLine();
            Console.WriteLine("📁 配置文件位置: " + Path.Combine(PathHelper.DataRoot, "config.json"));
            Console.WriteLine("💡 首次使用请先修改配置文件中的 AI 端点（默认 Ollama）");
            return;
        }

        var targetPath = args[0];
        if (!File.Exists(targetPath))
        {
            Console.WriteLine($"❌ 错误：文件不存在 '{targetPath}'");
            return;
        }

        Console.WriteLine($"🔍 目标项目: {targetPath}");
        Console.WriteLine();

        var config = DotDocConfig.Load();
        Console.WriteLine($"⚙️  AI 配置: {config.Ai.ModelId} @ {config.Ai.Endpoint}");
        Console.WriteLine($"📁 数据目录: {PathHelper.DataRoot}");
        Console.WriteLine();

        Console.WriteLine("⏳ 正在分析项目引用...");
        await ProcessProject(targetPath, config);
    }

    private static async Task ProcessProject(string projectPath, DotDocConfig config)
    {
        // 1. 分析引用程序集
        Console.Write("   ⏳ 正在加载 MSBuild 工作区...");
        var refAnalyzer = new ProjectReferenceAnalyzer();
        var references = await refAnalyzer.GetReferencedAssembliesAsync(projectPath);
        Console.WriteLine($" 完成（共 {references.Count} 个引用）");

        var withXml = references.Count(r => r.XmlDocPath != null);
        Console.WriteLine($"   📄 其中 {withXml} 个程序集包含 XML 文档");

        // 2. 收集实际使用的类型
        Console.Write("   ⏳ 正在扫描源代码中实际使用的类型...");
        var workspace = MSBuildWorkspace.Create();

        var project = await workspace.OpenProjectAsync(projectPath);
        var docs = project.Documents.Where(d =>
            d.SourceCodeKind == SourceCodeKind.Regular &&
            !d.Name.EndsWith(".g.cs") &&
            !d.Name.EndsWith(".designer.cs")).ToList();

        Console.WriteLine($" 找到 {docs.Count} 个源码文件");

        var typesByAssembly = new Dictionary<string, HashSet<string>>();
        int processed = 0;
        foreach (var doc in docs)
        {
            processed++;
            if (processed % 10 == 0)
                Console.Write($"      ⏳ 已处理 {processed}/{docs.Count} 个文件...\r");

            var perDocDict = await UsedSymbolCollector.CollectUsedTypesAsync(doc);
            foreach (var kv in perDocDict)
            {
                if (!typesByAssembly.ContainsKey(kv.Key))
                    typesByAssembly[kv.Key] = new HashSet<string>();
                typesByAssembly[kv.Key].UnionWith(kv.Value);
            }
        }
        Console.WriteLine($"      ✅ 所有文件处理完成，共涉及 {typesByAssembly.Sum(kv => kv.Value.Count)} 个类型，分布在 {typesByAssembly.Count} 个程序集");

        // 调试输出
        Console.WriteLine("\n=== 调试: 按程序集分组的类型 ===");
        foreach (var kv in typesByAssembly.Take(10))
            Console.WriteLine($"  程序集: {kv.Key} -> {kv.Value.Count} 个类型 (例: {kv.Value.First()})");
        if (typesByAssembly.Count > 10)
            Console.WriteLine($"  ... 还有 {typesByAssembly.Count - 10} 个程序集");
        // 4. 翻译
        var translator = new AssemblyTranslator(config.Ai);
        var docGenerator = new DocumentationGenerator();

        int totalAssemblies = references.Count(r => r.XmlDocPath != null &&
            typesByAssembly.ContainsKey(r.AssemblyName));
        int processedAsm = 0;

        foreach (var asm in references.Where(r => r.XmlDocPath != null))
        {
            var prefix = asm.AssemblyName;
            if (typesByAssembly.TryGetValue(prefix, out var typesInThisAsm))
            {
                processedAsm++;
                Console.WriteLine($"\n[{processedAsm}/{totalAssemblies}] 处理程序集: {asm.AssemblyName} v{asm.Version}");

                var success = await translator.TranslateAssemblyAsync(asm, typesInThisAsm);
                if (success)
                {
                    docGenerator.GenerateAll(asm, typesInThisAsm);
                }
            }
        }

        Console.WriteLine("\n✅ 全部处理完成！");
        Console.WriteLine($"📁 翻译缓存: {PathHelper.TranslationsFolder}");
        Console.WriteLine($"📘 中文文档: {PathHelper.DocsFolder}");
        Console.WriteLine($"🗂️  全局索引: {PathHelper.IndexFilePath}");
    }
}
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using Zc.DotDocCN;

namespace Zc.DotDocCN.Analyzers;

public class ProjectReferenceAnalyzer
{
    public async Task<List<AssemblyReferenceInfo>> GetReferencedAssembliesAsync(string projectPath)
    {
        var workspace = MSBuildWorkspace.Create();
        var project = await workspace.OpenProjectAsync(projectPath);
        var compilation = await project.GetCompilationAsync();

        var results = new List<AssemblyReferenceInfo>();
        foreach (var reference in compilation!.References)
        {
            if (reference is PortableExecutableReference peRef && File.Exists(peRef.FilePath))
            {
                try
                {
                    // ✅ 使用 AssemblyName.GetAssemblyName，不加载程序集，只读元数据
                    var assemblyName = System.Reflection.AssemblyName.GetAssemblyName(peRef.FilePath);
                    results.Add(new AssemblyReferenceInfo
                    {
                        AssemblyName = assemblyName.Name!,
                        Version = assemblyName.Version?.ToString() ?? "0.0.0.0",
                        AssemblyPath = peRef.FilePath,
                        XmlDocPath = FindXmlDocFile(peRef.FilePath)
                    });
                }
                catch
                {
                    // 极少数情况（如纯C++/CLI模块），至少保留文件名
                    var fileName = Path.GetFileNameWithoutExtension(peRef.FilePath);
                    results.Add(new AssemblyReferenceInfo
                    {
                        AssemblyName = fileName,
                        Version = "0.0.0.0",
                        AssemblyPath = peRef.FilePath,
                        XmlDocPath = FindXmlDocFile(peRef.FilePath)
                    });
                }
            }
        }

        return results;
    }

    private string? FindXmlDocFile(string dllPath)
    {
        // 1. 与 DLL 同目录的 .xml
        var localXml = Path.ChangeExtension(dllPath, ".xml");
        if (File.Exists(localXml)) return localXml;

        // 2. NuGet 包缓存中（通常就在 DLL 旁边）
        var dir = Path.GetDirectoryName(dllPath);
        var fileName = Path.GetFileNameWithoutExtension(dllPath) + ".xml";
        var nugetXml = Path.Combine(dir!, fileName);
        if (File.Exists(nugetXml)) return nugetXml;

        // 3. 针对 .NET 运行时，尝试标准文档路径（备选）
        if (dllPath.Contains("dotnet") || dllPath.Contains("Microsoft.NET"))
        {
            var runtimeXml = dllPath.Replace(".dll", ".xml");
            if (File.Exists(runtimeXml)) return runtimeXml;
        }

        return null;
    }
}
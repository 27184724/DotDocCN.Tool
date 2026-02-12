namespace Zc.DotDocCN.Utils;

public static class PathHelper
{
    // 数据根目录：用户目录/.dotdoc-cn
    public static string DataRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".dotdoc-cn");

    public static string IndexFilePath =>
        Path.Combine(DataRoot, "translation_index.json");

    public static string TranslationsFolder =>
        Path.Combine(DataRoot, DotDocConfig.Load().Output.TranslationsFolder);

    public static string DocsFolder =>
        Path.Combine(DataRoot, DotDocConfig.Load().Output.DocsFolder);

    public static string GetAssemblyTranslationPath(AssemblyReferenceInfo asm) =>
        Path.Combine(TranslationsFolder, $"{asm.AssemblyName}.{asm.Version}.zh-CN.xml");

    public static string GetClassDocPath(AssemblyReferenceInfo asm, string className)
    {
        // 将完全限定类名中的点替换为下划线，避免文件系统歧义
        var safeClassName = className.Replace('.', '_');
        var fileName = $"{asm.AssemblyName}.{asm.Version}.{safeClassName}.zh-CN.md";
        return Path.Combine(DocsFolder, fileName);
    }
    static PathHelper()
    {
        Directory.CreateDirectory(DataRoot);
        Directory.CreateDirectory(TranslationsFolder);
        Directory.CreateDirectory(DocsFolder);
    }
    /// <summary>
    /// 获取程序集中文文档的 Markdown 文件路径（一个程序集一个文件）
    /// </summary>
    public static string GetAssemblyDocPath(AssemblyReferenceInfo asm)
    {
        var fileName = $"{asm.AssemblyName}.{asm.Version}.zh-CN.md";
        return Path.Combine(DocsFolder, fileName);
    }
}
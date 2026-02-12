using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Zc.DotDocCN.Analyzers;

public class UsedSymbolCollector : CSharpSyntaxWalker
{
    private readonly SemanticModel _semanticModel;
    public Dictionary<string, HashSet<string>> TypesByAssembly { get; } = new();

    public UsedSymbolCollector(SemanticModel semanticModel) : base(SyntaxWalkerDepth.Token)
    {
        _semanticModel = semanticModel;
    }

    public override void VisitIdentifierName(IdentifierNameSyntax node)
    {
        AddSymbol(_semanticModel.GetSymbolInfo(node).Symbol);
        base.VisitIdentifierName(node);
    }

    public override void VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
    {
        AddSymbol(_semanticModel.GetSymbolInfo(node).Symbol);
        base.VisitMemberAccessExpression(node);
    }

    private void AddSymbol(ISymbol? symbol)
    {
        if (symbol == null) return;

        // 1. 获取包含此符号的类型
        var containingType = symbol.ContainingType;
        if (containingType != null)
        {
            AddTypeToAssembly(containingType);
        }

        // 2. 如果符号本身是类型
        if (symbol is ITypeSymbol typeSymbol)
        {
            AddTypeToAssembly(typeSymbol);
        }
    }

    private void AddTypeToAssembly(ITypeSymbol type)
    {
        var assemblyName = type.ContainingAssembly?.Name ?? "Unknown";
        var fullyQualifiedName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        // 清理 global:: 前缀，同时保留完整命名空间
        var cleanName = fullyQualifiedName.Replace("global::", "");

        if (!TypesByAssembly.ContainsKey(assemblyName))
            TypesByAssembly[assemblyName] = new HashSet<string>();

        TypesByAssembly[assemblyName].Add(cleanName);
    }

    public static async Task<Dictionary<string, HashSet<string>>> CollectUsedTypesAsync(Document document)
    {
        var tree = await document.GetSyntaxTreeAsync();
        var root = await tree!.GetRootAsync();
        var compilation = await document.Project.GetCompilationAsync();
        var model = compilation!.GetSemanticModel(tree!);
        var collector = new UsedSymbolCollector(model);
        collector.Visit(root);
        return collector.TypesByAssembly;
    }
}
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace VeluriyamMagicNumber;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class IdTypeAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "VLIB001";

    private static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
        DiagnosticId,
        "使用 ID 常量代替魔法数字",
        "数值 {0} 可以替换为 ID 常量 {1}",
        "VeluriyamLib.Usage",
        DiagnosticSeverity.Info,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationContext =>
        {
            // 没有引用 VeluriyamLib 的普通 C# 项目不需要承担任何语法检查开销。
            if (compilationContext.Compilation.GetTypeByMetadataName(IdTypeAnalysis.AttributeMetadataName) is null)
            {
                return;
            }

            compilationContext.RegisterSyntaxNodeAction(
                AnalyzeInvocation,
                SyntaxKind.InvocationExpression);
        });
    }

    private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
    {
        var invocation = (InvocationExpressionSyntax)context.Node;

        foreach (var argument in invocation.ArgumentList.Arguments)
        {
            if (!IdTypeAnalysis.TryAnalyzeArgument(
                    argument,
                    context.SemanticModel,
                    context.CancellationToken,
                    out var match))
            {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                match.Argument.Expression.GetLocation(),
                match.Value,
                IdTypeAnalysis.GetFieldDisplayName(match.Fields[0])));
        }
    }
}

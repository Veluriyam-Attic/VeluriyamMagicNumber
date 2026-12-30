using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;

namespace VeluriyamMagicNumber;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(IdTypeCodeFixProvider))]
[Shared]
public sealed class IdTypeCodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds =>
        ImmutableArray.Create(IdTypeAnalyzer.DiagnosticId);

    public override FixAllProvider GetFixAllProvider()
    {
        return WellKnownFixAllProviders.BatchFixer;
    }

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken)
            .ConfigureAwait(false);
        if (root is null || semanticModel is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        var argument = node as ArgumentSyntax ?? node.FirstAncestorOrSelf<ArgumentSyntax>();
        if (argument is null
            || !IdTypeAnalysis.TryAnalyzeArgument(
                argument,
                semanticModel,
                context.CancellationToken,
                out var match))
        {
            return;
        }

        foreach (var field in match.Fields)
        {
            var displayName = IdTypeAnalysis.GetFieldDisplayName(field);
            var equivalenceKey = "VeluriyamLib.UseIdConstant:"
                + IdTypeAnalysis.GetFullyQualifiedFieldAccess(field);

            context.RegisterCodeFix(
                CodeAction.Create(
                    "使用 " + displayName,
                    cancellationToken => ReplaceWithConstantAsync(
                        context.Document,
                        argument,
                        field,
                        cancellationToken),
                    equivalenceKey),
                diagnostic);
        }
    }

    private static async Task<Document> ReplaceWithConstantAsync(
        Document document,
        ArgumentSyntax argument,
        IFieldSymbol field,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var originalExpression = argument.Expression;
        var replacement = SyntaxFactory.ParseExpression(IdTypeAnalysis.GetFullyQualifiedFieldAccess(field))
            .WithTriviaFrom(originalExpression)
            .WithAdditionalAnnotations(Simplifier.Annotation, Formatter.Annotation);

        var newDocument = document.WithSyntaxRoot(root.ReplaceNode(originalExpression, replacement));
        newDocument = await Simplifier.ReduceAsync(
                newDocument,
                Simplifier.Annotation,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        newDocument = await Formatter.FormatAsync(
                newDocument,
                Formatter.Annotation,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return newDocument;
    }
}

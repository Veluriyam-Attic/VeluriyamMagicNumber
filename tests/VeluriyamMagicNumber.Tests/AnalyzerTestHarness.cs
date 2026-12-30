using System.Collections.Immutable;
using System.Reflection;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using VeluriyamMagicNumber;

namespace VeluriyamMagicNumber.Tests;

internal static class AnalyzerTestHarness
{
    private static readonly ImmutableArray<MetadataReference> MetadataReferences = CreateMetadataReferences();

    public static async Task<Document> CreateDocumentAsync(string source)
    {
        using var workspace = new AdhocWorkspace();
        var projectId = ProjectId.CreateNewId();
        var documentId = DocumentId.CreateNewId(projectId);
        var solution = workspace.CurrentSolution
            .AddProject(projectId, "AnalyzerTests", "AnalyzerTests", LanguageNames.CSharp)
            .WithProjectCompilationOptions(
                projectId,
                new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    nullableContextOptions: NullableContextOptions.Enable))
            .WithProjectParseOptions(
                projectId,
                new CSharpParseOptions(LanguageVersion.Preview))
            .AddMetadataReferences(projectId, MetadataReferences)
            .AddDocument(documentId, "Test.cs", SourceText.From(source, Encoding.UTF8));

        return await Task.FromResult(solution.GetDocument(documentId)!);
    }

    public static async Task<ImmutableArray<Diagnostic>> GetAnalyzerDiagnosticsAsync(Project project)
    {
        var compilation = await project.GetCompilationAsync();
        if (compilation is null)
        {
            return ImmutableArray<Diagnostic>.Empty;
        }

        var withAnalyzers = compilation.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(new IdTypeAnalyzer()));
        return await withAnalyzers.GetAnalyzerDiagnosticsAsync();
    }

    public static async Task<ImmutableArray<CodeAction>> GetCodeActionsAsync(
        Document document,
        Diagnostic diagnostic)
    {
        var actions = new List<CodeAction>();
        var provider = new IdTypeCodeFixProvider();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await provider.RegisterCodeFixesAsync(context);
        return actions.ToImmutableArray();
    }

    public static async Task<Document> ApplyCodeActionAsync(Document document, CodeAction action)
    {
        var operations = await action.GetOperationsAsync(CancellationToken.None);
        var applyChanges = operations.OfType<ApplyChangesOperation>().Single();
        return applyChanges.ChangedSolution.GetDocument(document.Id)!;
    }

    public static async Task<string> GetTextAsync(Document document)
    {
        return (await document.GetTextAsync()).ToString();
    }

    public static async Task<ImmutableArray<Diagnostic>> GetCompilerErrorsAsync(Document document)
    {
        var compilation = await document.Project.GetCompilationAsync();
        if (compilation is null)
        {
            return ImmutableArray<Diagnostic>.Empty;
        }

        return compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToImmutableArray();
    }

    private static ImmutableArray<MetadataReference> CreateMetadataReferences()
    {
        var trustedPlatformAssemblies =
            (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")
            ?? throw new InvalidOperationException("Could not locate the runtime assemblies.");

        return trustedPlatformAssemblies
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(File.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .Append(MetadataReference.CreateFromFile(typeof(MagicNumberAttribute).Assembly.Location))
            .ToImmutableArray();
    }
}

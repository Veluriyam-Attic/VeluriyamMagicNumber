using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Xunit;

namespace VeluriyamMagicNumber.Tests;

public sealed class IdTypeAnalyzerTests
{
    [Fact]
    public async Task AnnotatedIntegerLiteral_ProducesDiagnosticAndFix()
    {
        var source = TestSources.Program("""
            var recipe = new Recipe();
            recipe.AddIngredient(9, 5);
            """);
        var document = await AnalyzerTestHarness.CreateDocumentAsync(source);
        Assert.Empty(await AnalyzerTestHarness.GetCompilerErrorsAsync(document));

        var diagnostics = await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project);
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(IdTypeAnalyzer.DiagnosticId, diagnostic.Id);
        Assert.Contains("9", diagnostic.GetMessage());
        Assert.Contains("DirtBlock", diagnostic.GetMessage());

        var actions = await AnalyzerTestHarness.GetCodeActionsAsync(document, diagnostic);
        var action = Assert.Single(actions);
        Assert.Contains("ItemID.DirtBlock", action.Title);

        var fixedDocument = await AnalyzerTestHarness.ApplyCodeActionAsync(document, action);
        var result = await AnalyzerTestHarness.GetTextAsync(fixedDocument);
        Assert.Contains("recipe.AddIngredient(ItemID.DirtBlock, 5);", result);
        Assert.Empty(await AnalyzerTestHarness.GetCompilerErrorsAsync(fixedDocument));
    }

    [Fact]
    public async Task UnmarkedParameter_ProducesNoDiagnostic()
    {
        var diagnostics = await GetDiagnosticsAsync("""
            var recipe = new Recipe();
            recipe.AddUnmarked(9, 5);
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task ValueWithoutMatchingConstant_ProducesNoDiagnostic()
    {
        var diagnostics = await GetDiagnosticsAsync("""
            var recipe = new Recipe();
            recipe.AddIngredient(999, 5);
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DuplicateValues_ProvideEveryConstantAsAFix()
    {
        var document = await CreateDocumentAsync("""
            var recipe = new Recipe();
            recipe.AddDuplicate(77);
            """);
        var diagnostic = Assert.Single(await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project));
        var actions = await AnalyzerTestHarness.GetCodeActionsAsync(document, diagnostic);

        Assert.Equal(2, actions.Length);
        Assert.Contains(actions, action => action.Title.Contains("DuplicateID.First"));
        Assert.Contains(actions, action => action.Title.Contains("DuplicateID.Second"));

        foreach (var action in actions)
        {
            var fixedDocument = await AnalyzerTestHarness.ApplyCodeActionAsync(document, action);
            var result = await AnalyzerTestHarness.GetTextAsync(fixedDocument);
            Assert.Contains("recipe.AddDuplicate(DuplicateID.", result);
            Assert.Empty(await AnalyzerTestHarness.GetCompilerErrorsAsync(fixedDocument));
        }
    }

    [Fact]
    public async Task AnotherIdType_WorksWithoutChangingTheAnalyzer()
    {
        var document = await CreateDocumentAsync("""
            var recipe = new Recipe();
            recipe.AddTile(0, 5);
            """);
        var diagnostic = Assert.Single(await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project));
        var action = Assert.Single(await AnalyzerTestHarness.GetCodeActionsAsync(document, diagnostic));
        var fixedDocument = await AnalyzerTestHarness.ApplyCodeActionAsync(document, action);
        var result = await AnalyzerTestHarness.GetTextAsync(fixedDocument);

        Assert.Contains("recipe.AddTile(TileID.Dirt, 5);", result);
        Assert.Empty(await AnalyzerTestHarness.GetCompilerErrorsAsync(fixedDocument));
    }

    [Fact]
    public async Task NamedArguments_AreMatchedToTheAnnotatedParameter()
    {
        var document = await CreateDocumentAsync("""
            var recipe = new Recipe();
            recipe.AddIngredient(stack: 5, itemID: 9);
            """);
        var diagnostic = Assert.Single(await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project));
        var action = Assert.Single(await AnalyzerTestHarness.GetCodeActionsAsync(document, diagnostic));
        var fixedDocument = await AnalyzerTestHarness.ApplyCodeActionAsync(document, action);
        var result = await AnalyzerTestHarness.GetTextAsync(fixedDocument);

        Assert.Contains("recipe.AddIngredient(stack: 5, itemID: ItemID.DirtBlock);", result);
        Assert.Empty(await AnalyzerTestHarness.GetCompilerErrorsAsync(fixedDocument));
    }

    [Fact]
    public async Task CommentsAndOtherArguments_ArePreserved()
    {
        var document = await CreateDocumentAsync("""
            var recipe = new Recipe();
            recipe.AddIngredient(/* which block? */ 9, 5);
            """);
        var diagnostic = Assert.Single(await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project));
        var action = Assert.Single(await AnalyzerTestHarness.GetCodeActionsAsync(document, diagnostic));
        var fixedDocument = await AnalyzerTestHarness.ApplyCodeActionAsync(document, action);
        var result = await AnalyzerTestHarness.GetTextAsync(fixedDocument);

        Assert.Contains("/* which block? */", result);
        Assert.Contains("ItemID.DirtBlock", result);
        Assert.Contains(", 5);", result);
        Assert.Empty(await AnalyzerTestHarness.GetCompilerErrorsAsync(fixedDocument));
    }

    [Fact]
    public async Task MissingUsing_UsesAQualifiedNameAndStillCompiles()
    {
        var source = TestSources.Program(
            """
            var recipe = new Recipe();
            recipe.AddIngredient(9, 5);
            """,
            importTerrariaId: false);
        var document = await AnalyzerTestHarness.CreateDocumentAsync(source);
        var diagnostic = Assert.Single(await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project));
        var action = Assert.Single(await AnalyzerTestHarness.GetCodeActionsAsync(document, diagnostic));
        var fixedDocument = await AnalyzerTestHarness.ApplyCodeActionAsync(document, action);
        var result = await AnalyzerTestHarness.GetTextAsync(fixedDocument);

        Assert.Contains("Terraria.ID.ItemID.DirtBlock", result);
        Assert.Empty(await AnalyzerTestHarness.GetCompilerErrorsAsync(fixedDocument));
    }

    [Fact]
    public async Task NonPublicConstants_AreNotSuggested()
    {
        Assert.Empty(await GetDiagnosticsAsync("""
            var recipe = new Recipe();
            recipe.AddNonPublic(123);
            recipe.AddNonPublic(124);
            """));

        var document = await CreateDocumentAsync("""
            var recipe = new Recipe();
            recipe.AddNonPublic(125);
            """);
        var diagnostic = Assert.Single(await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project));
        var action = Assert.Single(await AnalyzerTestHarness.GetCodeActionsAsync(document, diagnostic));
        var fixedDocument = await AnalyzerTestHarness.ApplyCodeActionAsync(document, action);
        var result = await AnalyzerTestHarness.GetTextAsync(fixedDocument);

        Assert.Contains("recipe.AddNonPublic(NonPublicID.Public);", result);
    }

    [Fact]
    public async Task NegativeLiteral_IsMatchedAndFixed()
    {
        var document = await CreateDocumentAsync("""
            var recipe = new Recipe();
            recipe.AddNegative(-1);
            """);
        var diagnostic = Assert.Single(await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project));
        var action = Assert.Single(await AnalyzerTestHarness.GetCodeActionsAsync(document, diagnostic));
        var fixedDocument = await AnalyzerTestHarness.ApplyCodeActionAsync(document, action);
        var result = await AnalyzerTestHarness.GetTextAsync(fixedDocument);

        Assert.Contains("recipe.AddNegative(NegativeID.None);", result);
        Assert.Empty(await AnalyzerTestHarness.GetCompilerErrorsAsync(fixedDocument));
    }

    [Fact]
    public async Task ParamsArguments_UseTheAttributeOnTheParamsParameter()
    {
        var document = await CreateDocumentAsync("""
            var recipe = new Recipe();
            recipe.AddParams(9, 999, 9);
            """);
        var diagnostics = await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, diagnostic => Assert.Contains("9", diagnostic.GetMessage()));
    }

    [Fact]
    public async Task TwoAnnotatedArgumentsInOneCall_AreBothFound()
    {
        var document = await CreateDocumentAsync("""
            var recipe = new Recipe();
            recipe.AddPair(9, 0, 5);
            """);
        var diagnostics = await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project);

        Assert.Equal(2, diagnostics.Length);
        Assert.Contains(diagnostics, diagnostic => diagnostic.GetMessage().Contains("DirtBlock"));
        Assert.Contains(diagnostics, diagnostic => diagnostic.GetMessage().Contains("TileID.Dirt"));
    }

    [Fact]
    public async Task ExpressionsThatAreNotLiterals_AreLeftAlone()
    {
        var diagnostics = await GetDiagnosticsAsync("""
            var recipe = new Recipe();
            const int id = 9;
            recipe.AddIngredient(id, 5);
            recipe.AddIngredient(4 + 5, 5);
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void CodeFixProvider_SupportsBatchFixing()
    {
        var provider = new IdTypeCodeFixProvider();

        Assert.NotNull(provider.GetFixAllProvider());
        Assert.Equal(
            WellKnownFixAllProviders.BatchFixer.GetType(),
            provider.GetFixAllProvider().GetType());
    }

    private static async Task<System.Collections.Immutable.ImmutableArray<Diagnostic>> GetDiagnosticsAsync(
        string body)
    {
        var document = await CreateDocumentAsync(body);
        Assert.Empty(await AnalyzerTestHarness.GetCompilerErrorsAsync(document));
        return await AnalyzerTestHarness.GetAnalyzerDiagnosticsAsync(document.Project);
    }

    private static async Task<Document> CreateDocumentAsync(string body)
    {
        var source = TestSources.Program(body);
        var document = await AnalyzerTestHarness.CreateDocumentAsync(source);
        Assert.Empty(await AnalyzerTestHarness.GetCompilerErrorsAsync(document));
        return document;
    }
}

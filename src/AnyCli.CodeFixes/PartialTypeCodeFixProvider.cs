// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Collections.Immutable;
using System.Composition;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AnyCli.CodeFixes;

/// <summary>
/// Adds the <c>partial</c> modifier to types that require generated command bindings.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PartialTypeCodeFixProvider))]
[Shared]
public sealed class PartialTypeCodeFixProvider : CodeFixProvider
{
    private const string NestedTypeId = "ANYCLI027";
    private const string ParameterTypeId = "ANYCLI028";
    private const string GlobalOptionsTypeId = "ANYCLI029";

    public override ImmutableArray<string> FixableDiagnosticIds =>
        [NestedTypeId, ParameterTypeId, GlobalOptionsTypeId];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document
            .GetSyntaxRootAsync(context.CancellationToken)
            .ConfigureAwait(false);
        if (root is null) return;

        foreach (var diagnostic in context.Diagnostics)
        {
            if (diagnostic.Id != NestedTypeId &&
                diagnostic.Id != ParameterTypeId &&
                diagnostic.Id != GlobalOptionsTypeId) continue;

            var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            var declaration = node.FirstAncestorOrSelf<TypeDeclarationSyntax>();
            if (declaration is null) continue;

            var isNested = diagnostic.Id == NestedTypeId;
            context.RegisterCodeFix(
                CodeAction.Create(
                    isNested ? "Make containing types partial" : "Make type partial",
                    cancellationToken => FixAsync(
                        context.Document,
                        declaration,
                        diagnostic.Id,
                        cancellationToken),
                    isNested
                        ? "AnyCli.MakeContainingTypesPartial"
                        : "AnyCli.MakeTypePartial"),
                diagnostic);
        }
    }

    private static async Task<Solution> FixAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        string diagnosticId,
        CancellationToken cancellationToken)
    {
        var semanticModel = await document
            .GetSemanticModelAsync(cancellationToken)
            .ConfigureAwait(false);
        if (semanticModel is null) return document.Project.Solution;

        if (semanticModel.GetDeclaredSymbol(declaration, cancellationToken) is not INamedTypeSymbol type)
        {
            return document.Project.Solution;
        }

        var types = new List<INamedTypeSymbol>();
        if (diagnosticId == NestedTypeId)
        {
            for (var containing = type.ContainingType;
                 containing is not null;
                 containing = containing.ContainingType) types.Add(containing);
        }
        else types.Add(type);

        return await MakePartialAsync(
            document.Project.Solution,
            types,
            cancellationToken).ConfigureAwait(false);
    }

    private static async Task<Solution> MakePartialAsync(
        Solution solution,
        IReadOnlyList<INamedTypeSymbol> types,
        CancellationToken cancellationToken)
    {
        var spansByDocument = new Dictionary<DocumentId, List<TextSpan>>();
        foreach (var type in types)
        {
            foreach (var reference in type.DeclaringSyntaxReferences)
            {
                if (reference.GetSyntax(cancellationToken) is not TypeDeclarationSyntax declaration ||
                    declaration.Modifiers.Any(SyntaxKind.PartialKeyword)) continue;

                var document = solution.GetDocument(reference.SyntaxTree);
                if (document is null) continue;

                if (!spansByDocument.TryGetValue(document.Id, out var spans))
                {
                    spans = [];
                    spansByDocument.Add(document.Id, spans);
                }

                spans.Add(declaration.Span);
            }
        }

        foreach (var pair in spansByDocument)
        {
            var documentId = pair.Key;
            var spans = pair.Value;
            var document = solution.GetDocument(documentId);
            if (document is null) continue;

            var root = await document
                .GetSyntaxRootAsync(cancellationToken)
                .ConfigureAwait(false);
            if (root is null) continue;

            var newRoot = new PartialModifierRewriter(spans).Visit(root);
            if (newRoot is null) continue;

            solution = solution.WithDocumentSyntaxRoot(documentId, newRoot);
        }

        return solution;
    }

    private sealed class PartialModifierRewriter(IReadOnlyCollection<TextSpan> spans) : CSharpSyntaxRewriter
    {
        public override SyntaxNode? Visit(SyntaxNode? node)
        {
            var visited = base.Visit(node);
            if (node is not TypeDeclarationSyntax declaration ||
                visited is not TypeDeclarationSyntax visitedDeclaration ||
                !spans.Contains(declaration.Span) ||
                visitedDeclaration.Modifiers.Any(SyntaxKind.PartialKeyword)) return visited;

            if (visitedDeclaration.Modifiers.Count > 0)
            {
                return visitedDeclaration.WithModifiers(visitedDeclaration.Modifiers.Add(
                    SyntaxFactory.Token(SyntaxKind.PartialKeyword)
                        .WithTrailingTrivia(SyntaxFactory.Space)));
            }

            var leadingTrivia = visitedDeclaration.Keyword.LeadingTrivia;
            var partial = SyntaxFactory.Token(
                leadingTrivia,
                SyntaxKind.PartialKeyword,
                SyntaxFactory.TriviaList(SyntaxFactory.Space));
            return visitedDeclaration
                .WithModifiers(SyntaxFactory.TokenList(partial))
                .WithKeyword(visitedDeclaration.Keyword.WithLeadingTrivia());
        }
    }
}

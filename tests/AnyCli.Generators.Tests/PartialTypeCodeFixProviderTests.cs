// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Collections.Immutable;

using AnyCli.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AnyCli.Generators.Tests;

public class PartialTypeCodeFixProviderTests
{
    private static readonly ImmutableArray<MetadataReference> References = CreateReferences();

    [Test]
    public async Task MakesParameterTypePartial()
    {
        var text = await ApplyCodeFixAsync(
            """
            using AnyCli.Commands.Execution;
            using AnyCli.Parameters.Arguments;

            public sealed class ArmCommand : ICommand<ArmCommand.Parameters>
            {
                public sealed class Parameters
                {
                    [Argument(0)]
                    public string Name { get; set; } = "";
                }

                public int Execute(CommandContext context, ArmCommand.Parameters parameters) => 0;
            }
            """,
            "ANYCLI028");

        await Assert.That(text).Contains("public sealed partial class Parameters");
    }

    [Test]
    public async Task MakesParameterTypeWithNoModifiersPartial()
    {
        var text = await ApplyCodeFixAsync(
            """
            using AnyCli.Commands.Execution;
            using AnyCli.Parameters.Arguments;

            sealed class Command : ICommand<Parameters>
            {
                public int Execute(CommandContext context, Parameters parameters) => 0;
            }

            record Parameters
            {
                [Argument(0)]
                public string Name { get; set; } = "";
            }
            """,
            "ANYCLI028");

        await Assert.That(text).Contains("partial record Parameters");
    }

    [Test]
    public async Task MakesSealedRecordParameterTypePartial()
    {
        var text = await ApplyCodeFixAsync(
            """
            using AnyCli.Parameters.Arguments;

            public sealed record ArmParameters
            {
                [Argument(0)]
                public int Value { get; init; }
            }
            """,
            "ANYCLI028");

        await Assert.That(text).Contains("public sealed partial record ArmParameters");
    }

    [Test]
    public async Task MakesGlobalOptionsTypePartial()
    {
        var text = await ApplyCodeFixAsync(
            """
            using AnyCli.Parameters.Options;

            [GlobalOptions]
            public sealed class AppOptions
            {
                [Option("--name")]
                public string Name { get; set; } = "";
            }
            """,
            "ANYCLI029");

        await Assert.That(text).Contains("public sealed partial class AppOptions");
    }

    [Test]
    public async Task MakesAllContainingTypesPartial()
    {
        var text = await ApplyCodeFixAsync(
            """
            using AnyCli.Commands.Execution;
            using AnyCli.Parameters.Arguments;

            public sealed class Outer
            {
                public sealed class ArmCommand : ICommand<ArmCommand.Parameters>
                {
                    public sealed partial record Parameters
                    {
                        [Argument(0)]
                        public string Name { get; set; } = "";
                    }

                    public int Execute(CommandContext context, ArmCommand.Parameters parameters) => 0;
                }
            }
            """,
            "ANYCLI027");

        await Assert.That(text).Contains("public sealed partial class Outer");
        await Assert.That(text).Contains("public sealed partial class ArmCommand");
    }

    private static async Task<string> ApplyCodeFixAsync(string source, string diagnosticId)
    {
        using var workspace = new AdhocWorkspace();
        var project = workspace
            .AddProject("CodeFixTests", LanguageNames.CSharp)
            .AddMetadataReferences(References)
            .WithParseOptions(new CSharpParseOptions(LanguageVersion.Latest))
            .WithCompilationOptions(new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
        var document = project.AddDocument("Test.cs", SourceText.From(source));

        var compilation = await document.Project.GetCompilationAsync();
        var withAnalyzers = compilation!.WithAnalyzers([new PartialTypeAnalyzer()]);
        var diagnostics = await withAnalyzers.GetAnalyzerDiagnosticsAsync();
        var diagnostic = diagnostics.First(diagnostic => diagnostic.Id == diagnosticId);

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);
        await new PartialTypeCodeFixProvider().RegisterCodeFixesAsync(context);

        var operations = await actions.Single().GetOperationsAsync(CancellationToken.None);
        var changedSolution = operations
            .OfType<ApplyChangesOperation>()
            .Single()
            .ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)!;

        return (await changedDocument.GetTextAsync()).ToString();
    }

    private static ImmutableArray<MetadataReference> CreateReferences()
    {
        var trustedPlatformAssemblies =
            (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;

        return
        [
            .. trustedPlatformAssemblies
                .Split(Path.PathSeparator)
                .Select(path => MetadataReference.CreateFromFile(path)),
            MetadataReference.CreateFromFile(typeof(ArgumentAttribute).Assembly.Location),
        ];
    }
}

// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnyCli.Generators.Tests;

public class PartialTypeAnalyzerTests
{
    private static readonly ImmutableArray<MetadataReference> References = CreateReferences();

    [Test]
    public async Task ReportsNonPartialParameterType()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using System.Threading;
            using System.Threading.Tasks;
            using AnyCli.Commands.Execution;
            using AnyCli.Parameters.Arguments;

            public sealed class ArmCommand : IAsyncCommand<ArmCommand.Parameters>
            {
                public sealed class Parameters
                {
                    [Argument(0)]
                    public string Name { get; set; } = "";
                }

                public Task<int> ExecuteAsync(
                    CommandContext context,
                    ArmCommand.Parameters parameters,
                    CancellationToken cancellationToken) => Task.FromResult(0);
            }
            """);

        var diagnostic = diagnostics.Single(diagnostic => diagnostic.Id == "ANYCLI028");
        var containingTypeDiagnostic = diagnostics.Single(diagnostic => diagnostic.Id == "ANYCLI027");

        await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        await Assert.That(diagnostic.GetMessage()).Contains("Parameters");
        await Assert.That(diagnostic.GetMessage()).Contains("partial");
        await Assert.That(containingTypeDiagnostic.GetMessage()).Contains("ArmCommand");
        await Assert.That(containingTypeDiagnostic.GetMessage()).Contains("partial");
    }

    [Test]
    public async Task ReportsNonPartialContainingType()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using AnyCli.Commands.Execution;
            using AnyCli.Parameters.Arguments;

            public sealed class ArmCommand : ICommand<ArmCommand.Parameters>
            {
                public sealed partial record Parameters
                {
                    [Argument(0)]
                    public string Name { get; set; } = "";
                }

                public int Execute(CommandContext context, ArmCommand.Parameters parameters) => 0;
            }
            """);

        var diagnostic = diagnostics.Single(diagnostic => diagnostic.Id == "ANYCLI027");

        await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        await Assert.That(diagnostic.GetMessage()).Contains("Parameters");
        await Assert.That(diagnostic.GetMessage()).Contains("ArmCommand");
        await Assert.That(diagnostic.GetMessage()).Contains("partial");
    }

    [Test]
    public async Task ReportsNonPartialGlobalOptionsType()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using AnyCli.Parameters.Options;

            [GlobalOptions]
            public sealed class BadOptions
            {
                [Option("--name")]
                public string Name { get; set; } = "";
            }
            """);

        var diagnostic = diagnostics.Single(diagnostic => diagnostic.Id == "ANYCLI029");

        await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        await Assert.That(diagnostic.GetMessage()).Contains("BadOptions");
        await Assert.That(diagnostic.GetMessage()).Contains("partial");
    }

    [Test]
    public async Task ReportsNonPartialDerivedParameterType()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using AnyCli.Commands.Execution;
            using AnyCli.Parameters.Arguments;

            public partial class BaseParameters
            {
                [Argument(0)]
                public string Name { get; set; } = "";
            }

            public sealed class DerivedParameters : BaseParameters
            {
            }

            public sealed class DerivedCommand : ICommand<DerivedParameters>
            {
                public int Execute(CommandContext context, DerivedParameters parameters) => 0;
            }
            """);

        var diagnostic = diagnostics.Single(diagnostic => diagnostic.Id == "ANYCLI028");

        await Assert.That(diagnostic.GetMessage()).Contains("DerivedParameters");
        await Assert.That(diagnostic.GetMessage()).Contains("partial");
    }

    [Test]
    public async Task ReportsNonPartialContainingTypeForGlobalOptions()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using AnyCli.Parameters.Options;

            public sealed class Outer
            {
                [GlobalOptions]
                public sealed partial class AppOptions
                {
                    [Option("--name")]
                    public string Name { get; set; } = "";
                }
            }
            """);

        var diagnostic = diagnostics.Single(diagnostic => diagnostic.Id == "ANYCLI027");

        await Assert.That(diagnostic.GetMessage()).Contains("AppOptions");
        await Assert.That(diagnostic.GetMessage()).Contains("Outer");
        await Assert.That(diagnostic.GetMessage()).Contains("partial");
    }

    [Test]
    public async Task ReportsNonPartialBaseParameterType()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using AnyCli.Commands.Execution;
            using AnyCli.Parameters.Arguments;

            public class BaseParameters
            {
                [Argument(0)]
                public string Name { get; set; } = "";
            }

            public sealed partial class DerivedParameters : BaseParameters
            {
            }

            public sealed class DerivedCommand : ICommand<DerivedParameters>
            {
                public int Execute(CommandContext context, DerivedParameters parameters) => 0;
            }
            """);

        var diagnostic = diagnostics.Single(diagnostic => diagnostic.Id == "ANYCLI028");

        await Assert.That(diagnostic.GetMessage()).Contains("BaseParameters");
        await Assert.That(diagnostic.GetMessage()).Contains("partial");
    }

    [Test]
    public async Task ReportsNonPartialUnusedParameterType()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using AnyCli.Parameters.Arguments;

            public record ArmParameters
            {
                [Argument(0)]
                public int Value { get; init; }
            }
            """);

        var diagnostic = diagnostics.Single(diagnostic => diagnostic.Id == "ANYCLI028");

        await Assert.That(diagnostic.GetMessage()).Contains("ArmParameters");
        await Assert.That(diagnostic.GetMessage()).Contains("partial");
    }

    [Test]
    public async Task ReportsNonPartialAbstractParameterType()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using AnyCli.Parameters.Arguments;

            public abstract record BaseParameters
            {
                [Argument(0)]
                public int Value { get; init; }
            }
            """);

        var diagnostic = diagnostics.Single(diagnostic => diagnostic.Id == "ANYCLI028");

        await Assert.That(diagnostic.GetMessage()).Contains("BaseParameters");
        await Assert.That(diagnostic.GetMessage()).Contains("partial");
    }

    [Test]
    public async Task ReportsNonPartialAbstractGlobalOptionsType()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using AnyCli.Parameters.Options;

            [GlobalOptions]
            public abstract record AppOptions
            {
                [Option("--value")]
                public int Value { get; init; }
            }
            """);

        var diagnostic = diagnostics.Single(diagnostic => diagnostic.Id == "ANYCLI029");

        await Assert.That(diagnostic.GetMessage()).Contains("AppOptions");
        await Assert.That(diagnostic.GetMessage()).Contains("partial");
    }

    [Test]
    public async Task IgnoresValidPartialParameterType()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using AnyCli.Commands.Execution;
            using AnyCli.Parameters.Arguments;

            public partial class ArmCommand : ICommand<ArmCommand.Parameters>
            {
                public sealed partial record Parameters
                {
                    [Argument(0)]
                    public string Name { get; set; } = "";
                }

                public int Execute(CommandContext context, ArmCommand.Parameters parameters) => 0;
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(0);
    }

    [Test]
    public async Task IgnoresNonPartialManuallyImplementedParameterType()
    {
        var diagnostics = await RunAnalyzerAsync(
            """
            using System;
            using System.Threading;
            using System.Threading.Tasks;
            using AnyCli.Commands.Execution;
            using AnyCli.Parameters.Binding;
            using AnyCli.Parameters.Options;

            public sealed class ManualParameters : ICommandParameters<ManualParameters>
            {
                public static void Configure(CommandParameterDefinitionBuilder parameters)
                {
                }

                public static ValueTask<ManualParameters> BindAsync(
                    ParsedCommandParameters parameterValues,
                    CommandOptionValues globalOptionValues,
                    CancellationToken cancellationToken,
                    IServiceProvider? services) =>
                    ValueTask.FromResult(new ManualParameters());
            }

            public sealed class ManualCommand : ICommand<ManualParameters>
            {
                public int Execute(CommandContext context, ManualParameters parameters) => 0;
            }
            """);

        await Assert.That(diagnostics.Length).IsEqualTo(0);
    }

    private static async Task<ImmutableArray<Diagnostic>> RunAnalyzerAsync(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var compilation = CSharpCompilation.Create(
            "AnalyzerTests",
            [syntaxTree],
            References,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
        var withAnalyzers = compilation.WithAnalyzers([new PartialTypeAnalyzer()]);
        return await withAnalyzers.GetAnalyzerDiagnosticsAsync();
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

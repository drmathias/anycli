// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnyCli.Generators;

[Generator(LanguageNames.CSharp)]
public sealed partial class CommandParametersGenerator : IIncrementalGenerator
{
    private const string ArgumentAttributeName = "AnyCli.Parameters.Arguments.ArgumentAttribute";
    private const string OptionalArgumentAttributeName = "AnyCli.Parameters.Arguments.OptionalArgumentAttribute";
    private const string VariadicArgumentAttributeName = "AnyCli.Parameters.Arguments.VariadicArgumentAttribute";
    private const string OptionAttributeName = "AnyCli.Parameters.Options.OptionAttribute";
    private const string RequiredOptionAttributeName = "AnyCli.Parameters.Options.RequiredOptionAttribute";
    private const string GlobalOptionsAttributeName = "AnyCli.Parameters.Options.GlobalOptionsAttribute";
    private const string HelpDescriptionAttributeName = "AnyCli.Help.HelpDescriptionAttribute";
    private const string HelpDefaultValueAttributeName = "AnyCli.Help.HelpDefaultValueAttribute";
    private const string HintValuesAttributeName = "AnyCli.Help.HintValuesAttribute";
    private const string ParametersInterfaceName = "ICommandParameters`1";
    private const string GlobalOptionsInterfaceName = "IGlobalOptions`1";
    private const string DefaultValueProviderInterfaceName = "IDefaultValueProvider`1";
    private const string AsyncDefaultValueProviderInterfaceName = "IAsyncDefaultValueProvider`1";
    private const string ParameterValueParserAttributeName = "ParameterValueParserAttribute`2";
    private const string EnumParameterParserAttributeName = "EnumParameterParserAttribute`1";
    private const string ParameterParserInterfaceName = "IParameterParser`1";
    private const string AsyncParameterParserInterfaceName = "IAsyncParameterParser`1";
    private const string EnumParameterParserInterfaceName = "IEnumParameterParser";
    private const string AsyncEnumParameterParserInterfaceName = "IAsyncEnumParameterParser";
    private const string ParsableInterfaceName = "IParsable`1";
    private const string SpanParsableInterfaceName = "ISpanParsable`1";
    private const string SetsRequiredMembersAttributeName =
        "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => IsCandidate(node),
                static (syntaxContext, cancellationToken) => GetModel(syntaxContext, cancellationToken))
            .Where(static model => model is not null)
            .Collect()
            .SelectMany(static (models, _) => Deduplicate(models));

        var registrations = context.CompilationProvider.Select(
            static (compilation, cancellationToken) =>
                GetParameterParserRegistrations(compilation, cancellationToken));

        context.RegisterSourceOutput(
            models,
            static (productionContext, model) => Emit(productionContext, model!));

        context.RegisterSourceOutput(
            registrations,
            static (productionContext, registrationSet) =>
                ReportRegistrationDiagnostics(productionContext, registrationSet));
    }

    private static IEnumerable<ParametersModel> Deduplicate(
        ImmutableArray<ParametersModel?> models)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var model in models)
        {
            if (model is not null && seen.Add(model.FullTypeName))
            {
                yield return model;
            }
        }
    }

    private static bool IsCandidate(SyntaxNode node) =>
        node is TypeDeclarationSyntax declaration &&
        declaration is ClassDeclarationSyntax or RecordDeclarationSyntax &&
        declaration.Modifiers.Any(SyntaxKind.PartialKeyword) &&
        (declaration.BaseList is not null ||
         declaration.Members
             .OfType<PropertyDeclarationSyntax>()
             .Any(property => property.AttributeLists.Count > 0) ||
         HasGlobalOptionsAttributeSyntax(declaration));

    private static bool HasGlobalOptionsAttributeSyntax(TypeDeclarationSyntax declaration) =>
        declaration.AttributeLists
            .SelectMany(list => list.Attributes)
            .Any(attribute =>
            {
                var name = attribute.Name switch
                {
                    QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
                    AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
                    SimpleNameSyntax simple => simple.Identifier.ValueText,
                    _ => string.Empty,
                };

                return name is "GlobalOptions" or "GlobalOptionsAttribute";
            });
}

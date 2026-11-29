// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using Microsoft.CodeAnalysis;

namespace AnyCli.Generators;

public sealed partial class CommandParametersGenerator
{
    private static readonly DiagnosticDescriptor UnsupportedParameterTypeDiagnostic = new(
        id: "ANYCLI001",
        title: "Unsupported parameter type",
        messageFormat:
            "Parameter property '{0}' has unsupported type '{1}'; use a type that implements IParsable<T>, an enum, specify Parser = typeof(...), or register a ParameterValueParserAttribute<{1}, TParser>",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI001"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidParameterParserDiagnostic = new(
        id: "ANYCLI002",
        title: "Invalid parameter parser",
        messageFormat:
            "Parser '{1}' for parameter property '{0}' must implement IParameterParser<{2}> or IAsyncParameterParser<{2}>",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI002"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidVariadicArgumentDiagnostic = new(
        id: "ANYCLI003",
        title: "Invalid variadic parameter",
        messageFormat:
            "Variadic parameter property '{0}' must be a supported collection type; actual type '{1}'",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI003"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor DuplicateParameterParserDiagnostic = new(
        id: "ANYCLI004",
        title: "Duplicate parameter parser registration",
        messageFormat:
            "Parser for type '{0}' is registered more than once; the last registration overrides the previous one",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Warning,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI004"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidOptionNameDiagnostic = new(
        id: "ANYCLI009",
        title: "Invalid option name",
        messageFormat:
            "Option property '{0}' has invalid option name '{1}'; use a short name such as '-o' or a long name such as '--output'",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI009"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidArgumentPositionDiagnostic = new(
        id: "ANYCLI007",
        title: "Invalid argument position",
        messageFormat:
            "Argument property '{0}' has invalid position {1}; argument positions must be unique, non-negative, and contiguous starting at 0",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI007"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidOptionAliasDiagnostic = new(
        id: "ANYCLI013",
        title: "Invalid option alias",
        messageFormat:
            "Option property '{0}' has invalid alias '{1}'; use a short name such as '-o' or a long name such as '--output'",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI013"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor DuplicateOptionNameDiagnostic = new(
        id: "ANYCLI014",
        title: "Duplicate option name",
        messageFormat:
            "Option property '{0}' uses option name or alias '{1}' more than once",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI014"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidDefaultValueProviderDiagnostic = new(
        id: "ANYCLI020",
        title: "Invalid default value provider",
        messageFormat:
            "DefaultValueProvider type '{1}' for parameter property '{0}' must be a non-abstract class implementing IDefaultValueProvider<{2}> or IAsyncDefaultValueProvider<{2}>",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI020"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor AmbiguousDefaultValueProviderDiagnostic = new(
        id: "ANYCLI025",
        title: "Ambiguous default value provider",
        messageFormat:
            "DefaultValueProvider type '{1}' for parameter property '{0}' implements both IDefaultValueProvider<{2}> and IAsyncDefaultValueProvider<{2}>; the async provider will be used",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Warning,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI025"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor AmbiguousParameterParserDiagnostic = new(
        id: "ANYCLI026",
        title: "Ambiguous parameter parser",
        messageFormat:
            "Parser '{1}' for parameter property '{0}' implements both sync and async parser interfaces for '{2}'; async parsing is preferred",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Warning,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI026"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor DefaultValueDisplayOnRequiredParameterDiagnostic = new(
        id: "ANYCLI022",
        title: "Help default value on required parameter",
        messageFormat:
            "Help default value metadata on required parameter property '{0}' is ignored",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Warning,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI022"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor DefaultValueDisplayWithoutDefaultDiagnostic = new(
        id: "ANYCLI023",
        title: "Help default value without default value",
        messageFormat:
            "Help default value metadata on parameter property '{0}' is ignored because no default value source is configured",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Warning,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI023"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidVariadicMinimumCountDiagnostic = new(
        id: "ANYCLI005",
        title: "Invalid variadic minimum count",
        messageFormat:
            "Variadic parameter property '{0}' has MinimumCount {1}; it must be non-negative",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI005"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidVariadicMaximumCountDiagnostic = new(
        id: "ANYCLI017",
        title: "Invalid variadic maximum count",
        messageFormat:
            "Variadic parameter property '{0}' has MaximumCount {1}; it must be greater than 1 and at least MinimumCount {2}",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI017"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor GlobalOptionCannotBeArgumentDiagnostic = new(
        id: "ANYCLI015",
        title: "Global option declared as argument",
        messageFormat:
            "Global option property '{0}' cannot be declared as a positional argument",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI015"),
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor ConflictingParametersKindDiagnostic = new(
        id: "ANYCLI016",
        title: "Conflicting parameters kind",
        messageFormat:
            "Type '{0}' cannot be both global options and command parameters",
        category: "AnyCli",
        defaultSeverity: DiagnosticSeverity.Error,
        helpLinkUri: DiagnosticHelpLinks.For("ANYCLI016"),
        isEnabledByDefault: true);
}

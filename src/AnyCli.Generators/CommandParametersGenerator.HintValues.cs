// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Text;

using Microsoft.CodeAnalysis;

namespace AnyCli.Generators;

public sealed partial class CommandParametersGenerator
{
    private static IReadOnlyList<string> GetHintValues(ITypeSymbol valueType)
    {
        if (valueType.TypeKind != TypeKind.Enum)
        {
            return [];
        }

        var values = new List<string>();
        foreach (var member in valueType.GetMembers().OfType<IFieldSymbol>())
        {
            if (!member.IsConst || !member.IsStatic || !member.HasConstantValue)
            {
                continue;
            }

            values.Add(ToEnumValueKebabCase(member.Name));
        }

        return values;
    }

    private static string ToEnumValueKebabCase(string value)
    {
        if (value.Length == 0) return value;

        var builder = new StringBuilder(value.Length + 4);
        for (var index = 0; index < value.Length; index++)
        {
            var current = value[index];
            if (index == 0)
            {
                builder.Append(char.ToLowerInvariant(current));
                continue;
            }

            if (!char.IsUpper(current))
            {
                builder.Append(current);
                continue;
            }

            var previous = value[index - 1];
            var nextIsLower = index + 1 < value.Length && char.IsLower(value[index + 1]);
            if (char.IsLower(previous) ||
                char.IsDigit(previous) ||
                (char.IsUpper(previous) && nextIsLower))
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(current));
        }

        return builder.ToString();
    }
}

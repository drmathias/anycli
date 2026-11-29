// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Text;

namespace AnyCli.Generators;

public sealed partial class CommandParametersGenerator
{
    private static bool TryNormalizeOptionName(string? name, out string normalizedName)
    {
        normalizedName = string.Empty;
        if (name is null ||
            string.IsNullOrWhiteSpace(name) ||
            !string.Equals(name, name.Trim(), StringComparison.Ordinal))
        {
            return false;
        }

        normalizedName = name[0] == '-'
            ? name
            : name.Length == 1
                ? "-" + name
                : "--" + name;

        return normalizedName.Length >= 2
            && (normalizedName[1] == '-'
                ? normalizedName.Length > 2 && IsValidLongOptionBody(normalizedName.Substring(2))
                : normalizedName.Length == 2 && char.IsLetterOrDigit(normalizedName[1]));
    }

    private static bool IsValidLongOptionBody(string body)
    {
        if (body.Length == 0 ||
            body[0] == '-' ||
            body[body.Length - 1] == '-')
        {
            return false;
        }

        var previousWasHyphen = false;
        foreach (var character in body)
        {
            if (character == '-')
            {
                if (previousWasHyphen)
                {
                    return false;
                }

                previousWasHyphen = true;
                continue;
            }

            if (!char.IsLetterOrDigit(character) && character != '_')
            {
                return false;
            }

            previousWasHyphen = false;
        }

        return true;
    }

    private static string ToKebabCase(string value)
    {
        var builder = new StringBuilder(value.Length + 4);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (index > 0 && char.IsUpper(character))
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }

    private static string ToCamelCase(string value)
    {
        if (value.Length == 0 || char.IsLower(value[0]))
        {
            return value;
        }

        var characters = value.ToCharArray();
        characters[0] = char.ToLowerInvariant(characters[0]);
        return new string(characters);
    }
}

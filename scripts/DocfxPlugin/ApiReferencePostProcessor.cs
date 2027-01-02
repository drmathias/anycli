// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Collections.Immutable;
using System.Composition;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Docfx.Plugins;

namespace AnyCli.DocsPlugin;

/// <summary>
/// Normalizes generated API reference pages so they are easier to index and navigate.
/// </summary>
[Export("AnyCliDocs", typeof(IPostProcessor))]
public sealed class ApiReferencePostProcessor : IPostProcessor
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public ImmutableDictionary<string, object> PrepareMetadata(ImmutableDictionary<string, object> metadata) => metadata;

    public Manifest Process(Manifest manifest, string outputFolder, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(outputFolder);

        foreach (var item in manifest.Files ?? [])
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var output in item.Output)
            {
                if (!output.Key.Equals(".html", StringComparison.OrdinalIgnoreCase)) continue;

                var relativePath = output.Value.RelativePath.Replace('\\', '/').TrimStart('.', '/');
                if (!relativePath.StartsWith("api/", StringComparison.Ordinal)) continue;

                var filePath = Path.Combine(outputFolder, relativePath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(filePath)) continue;

                var html = File.ReadAllText(filePath, Encoding.UTF8);
                var updated = ProcessApiPage(html);
                if (!string.Equals(html, updated, StringComparison.Ordinal)) File.WriteAllText(filePath, updated, Utf8NoBom);
            }
        }

        return manifest;
    }

    private static string ProcessApiPage(string html)
    {
        html = ShortenTitle(html);
        html = AddFallbackDescription(html);
        html = NormalizeHeadings(html);
        html = DeduplicateOverloadAnchors(html);
        return html;
    }

    private static string ShortenTitle(string html)
    {
        var titleMatch = Regex.Match(
            html,
            "<title>(.*?)</title>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
        if (!titleMatch.Success) return html;

        var title = WebUtility.HtmlDecode(titleMatch.Groups[1].Value);
        var shortened = RemoveGenericArguments(title);
        var encoded = WebUtility.HtmlEncode(shortened);

        html = html.Remove(titleMatch.Index, titleMatch.Length).Insert(titleMatch.Index, $"<title>{encoded}</title>");

        return Regex.Replace(
            html,
            "(<meta\\s+name=\"title\"\\s+content=\")([^\"]*)(\">)",
            match =>
            {
                var value = WebUtility.HtmlDecode(match.Groups[2].Value);
                var encodedValue = WebUtility.HtmlEncode(RemoveGenericArguments(value));
                return match.Groups[1].Value + encodedValue + match.Groups[3].Value;
            },
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static string RemoveGenericArguments(string value)
    {
        var builder = new StringBuilder(value.Length);
        var depth = 0;
        foreach (var character in value)
        {
            if (character == '<') depth++;
            else if (character == '>' && depth > 0) depth--;
            else if (depth == 0) builder.Append(character);
        }

        return Regex.Replace(builder.ToString(), "\\s+", " ").Trim();
    }

    private static string AddFallbackDescription(string html)
    {
        if (Regex.IsMatch(
            html,
            "<meta\\s+name=\"description\"",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)) return html;

        var h1Match = Regex.Match(
            html,
            "<h1\\b[^>]*>(.*?)</h1>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
        if (!h1Match.Success) return html;

        var headline = WebUtility.HtmlDecode(Regex.Replace(h1Match.Groups[1].Value, "<[^>]+>", string.Empty)).Trim();
        if (headline.Length == 0) return html;

        var description = headline.StartsWith("Namespace ", StringComparison.Ordinal)
            ? $"API reference for the {headline["Namespace ".Length..]} namespace and its types."
            : $"API reference for {headline}.";
        var meta = $"    <meta name=\"description\" content=\"{WebUtility.HtmlEncode(description)}\">\n";

        var headCloseIndex = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
        return headCloseIndex < 0
            ? html
            : html.Insert(headCloseIndex, meta);
    }

    private static string NormalizeHeadings(string html)
    {
        var h1Match = Regex.Match(
            html,
            "<h1\\b[^>]*>(.*?)</h1>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
        var h1Text = h1Match.Success
            ? WebUtility.HtmlDecode(Regex.Replace(h1Match.Groups[1].Value, "<[^>]+>", string.Empty)).Trim()
            : string.Empty;

        if (h1Text.StartsWith("Namespace ", StringComparison.Ordinal))
        {
            html = Regex.Replace(
                html,
                "<h3(\\s+[^>]*)?>(.*?)</h3>",
                match =>
                {
                    var attributes = match.Groups[1].Value;
                    if (!Regex.IsMatch(attributes, "\\bclass=", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                    {
                        attributes += " class=\"h3\"";
                    }

                    return $"<h2{attributes}>{match.Groups[2].Value}</h2>";
                },
                RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
        }

        // Section labels inside reference pages are visual labels, not document sections.
        // Rendering them as div.h4 avoids skipped heading levels and repeated heading text.
        return Regex.Replace(
            html,
            "<h4\\s+class=\"section\"([^>]*)>(.*?)</h4>",
            "<div class=\"h4 section\"$1>$2</div>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
    }

    private static string DeduplicateOverloadAnchors(string html)
    {
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        return Regex.Replace(
            html,
            "<a\\b[^>]*\\bdata-overload\\b[^>]*>",
            match =>
            {
                var tag = match.Value;
                var idMatch = Regex.Match(
                    tag,
                    "\\bid=\"([^\"]+)\"",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                if (!idMatch.Success) return tag;

                if (seenIds.Add(idMatch.Groups[1].Value)) return tag;

                return Regex.Replace(
                    tag,
                    "\\s+id=\"[^\"]*\"",
                    string.Empty,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            },
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}

#:property TargetFramework=net10.0

// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

const string baseUrl = "https://drmathias.github.io/anycli/";
const string repositoryUrl = "https://github.com/drmathias/anycli";

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet run scripts/generate-llms-txt.cs -- <docs-dir> <output-dir>");
    return 1;
}

var docsDirectory = Path.GetFullPath(args[0]);
var outputDirectory = Path.GetFullPath(args[1]);

if (!Directory.Exists(docsDirectory))
{
    Console.Error.WriteLine($"Docs directory not found: {docsDirectory}");
    return 1;
}

if (!Directory.Exists(outputDirectory))
{
    Console.Error.WriteLine($"Output directory not found: {outputDirectory}");
    return 1;
}

var tocPath = Path.Combine(docsDirectory, "toc.yml");
if (!File.Exists(tocPath))
{
    Console.Error.WriteLine($"TOC file not found: {tocPath}");
    return 1;
}

var sections = ParseToc(File.ReadAllLines(tocPath, Encoding.UTF8));
var pagesByPath = new Dictionary<string, DocPage>(StringComparer.OrdinalIgnoreCase);

foreach (var section in sections)
{
    foreach (var entry in section.Entries)
    {
        LoadPage(docsDirectory, entry.Href, entry.Name, pagesByPath);
        foreach (var child in entry.Children)
        {
            LoadPage(docsDirectory, child.Href, child.Name, pagesByPath);
        }
    }
}

LoadPage(docsDirectory, "changelog.md", "Changelog", pagesByPath);

var llmsTxt = BuildLlmsTxt(sections, pagesByPath, baseUrl, repositoryUrl);
var llmsFullTxt = BuildLlmsFullTxt(sections, pagesByPath, baseUrl);

var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
File.WriteAllText(Path.Combine(outputDirectory, "llms.txt"), llmsTxt, utf8NoBom);
File.WriteAllText(Path.Combine(outputDirectory, "llms-full.txt"), llmsFullTxt, utf8NoBom);

Console.WriteLine(
    string.Format(
        CultureInfo.InvariantCulture,
        "Generated llms.txt ({0} bytes) and llms-full.txt ({1} bytes).",
        Encoding.UTF8.GetByteCount(llmsTxt),
        Encoding.UTF8.GetByteCount(llmsFullTxt)));
return 0;

static void LoadPage(
    string docsDirectory,
    string href,
    string fallbackTitle,
    Dictionary<string, DocPage> pagesByPath)
{
    if (string.IsNullOrWhiteSpace(href) || pagesByPath.ContainsKey(href)) return;

    var fullPath = Path.Combine(docsDirectory, href.Replace('/', Path.DirectorySeparatorChar));
    if (!File.Exists(fullPath)) return;

    var raw = File.ReadAllText(fullPath, Encoding.UTF8);
    var (title, description, body) = ParseMarkdown(raw, fallbackTitle);
    pagesByPath[href] = new DocPage(href, title, description, body);
}

static List<TocSection> ParseToc(string[] lines)
{
    var sections = new List<TocSection>();
    TocSection? currentSection = null;
    TocEntry? currentEntry = null;
    var overviewEntries = new List<TocEntry>();

    for (var i = 0; i < lines.Length; i++)
    {
        var raw = lines[i];
        var trimmed = raw.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith('#')) continue;

        var indent = raw.Length - raw.TrimStart(' ').Length;
        if (!trimmed.StartsWith("- name:", StringComparison.Ordinal)) continue;

        var name = UnquoteYaml(trimmed["- name:".Length..].Trim());
        string? href = null;

        for (var j = i + 1; j < lines.Length; j++)
        {
            var nextRaw = lines[j];
            var nextTrimmed = nextRaw.Trim();
            if (nextTrimmed.Length == 0 || nextTrimmed.StartsWith('#')) continue;

            var nextIndent = nextRaw.Length - nextRaw.TrimStart(' ').Length;
            if (nextIndent <= indent) break;

            if (nextTrimmed.StartsWith("href:", StringComparison.Ordinal) && nextIndent == indent + 2)
            {
                href = UnquoteYaml(nextTrimmed["href:".Length..].Trim());
                break;
            }

            if (nextTrimmed.StartsWith("items:", StringComparison.Ordinal) && nextIndent == indent + 2) break;
        }

        if (indent == 0)
        {
            if (href is not null)
            {
                overviewEntries.Add(new TocEntry(name, href, []));
                currentSection = null;
                currentEntry = null;
            }
            else
            {
                currentSection = new TocSection(name, []);
                sections.Add(currentSection);
                currentEntry = null;
            }
        }
        else if (indent == 4 && currentSection is not null && href is not null)
        {
            currentEntry = new TocEntry(name, href, []);
            currentSection.Entries.Add(currentEntry);
        }
        else if (indent == 8 && currentEntry is not null && href is not null)
        {
            currentEntry.Children.Add(new TocEntry(name, href, []));
        }
    }

    if (overviewEntries.Count > 0) sections.Insert(0, new TocSection("Overview", overviewEntries));

    return sections;
}

static (string Title, string Description, string Body) ParseMarkdown(string content, string fallbackTitle)
{
    var normalized = content.Replace("\r\n", "\n", StringComparison.Ordinal);
    var title = fallbackTitle;
    var description = string.Empty;
    var body = normalized;

    if (normalized.StartsWith("---\n", StringComparison.Ordinal))
    {
        var endFrontmatter = normalized.IndexOf("\n---\n", 4, StringComparison.Ordinal);
        if (endFrontmatter >= 0)
        {
            var frontmatter = normalized[4..endFrontmatter];
            foreach (var line in frontmatter.Split('\n'))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("title:", StringComparison.Ordinal)) title = UnquoteYaml(trimmed["title:".Length..].Trim());
                else if (trimmed.StartsWith("description:", StringComparison.Ordinal)) description = UnquoteYaml(trimmed["description:".Length..].Trim());
            }

            body = normalized[(endFrontmatter + 5)..];
        }
    }

    body = Regex.Replace(
        body.TrimStart(),
        @"^<!--[\s\S]*?-->\s*",
        string.Empty,
        RegexOptions.CultureInvariant);

    return (title, description, body.Trim());
}

static string UnquoteYaml(string value)
{
    return value.Length >= 2 &&
        ((value[0] == '"' && value[^1] == '"') ||
         (value[0] == '\'' && value[^1] == '\''))
        ? value[1..^1]
        : value;
}

static string ToPageUrl(string href, string baseUrl)
{
    var htmlPath = href.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
        ? href[..^3] + ".html"
        : href;

    return htmlPath.Equals("index.html", StringComparison.OrdinalIgnoreCase)
        ? baseUrl
        : baseUrl + htmlPath;
}

static string BuildLlmsTxt(
    List<TocSection> sections,
    Dictionary<string, DocPage> pagesByPath,
    string baseUrl,
    string repositoryUrl)
{
    var builder = new StringBuilder();
    builder.AppendLine("# AnyCLI");
    builder.AppendLine();
    builder.AppendLine(
        "> AnyCLI is a source-generated, Native AOT-ready command-line framework for C# and .NET 10 and 11 with strongly typed parameters, built-in help and structured errors, provider-agnostic dependency injection, localization in seven languages, end-to-end testing harnesses, and a Native AOT-compatible Spectre.Console adapter.");
    builder.AppendLine();
    builder.AppendLine("- Targets: .NET 10 and .NET 11 (C#)");
    builder.AppendLine("- License: MIT");
    builder.AppendLine("- Packages: `AnyCli`, `AnyCli.SpectreConsole`, `AnyCli.Testing`, `AnyCli.SpectreConsole.Testing`");
    builder.Append("- GitHub: ").AppendLine(repositoryUrl);
    builder.Append("- Full documentation (single Markdown file): ").Append(baseUrl).AppendLine("llms-full.txt");

    var preferredOrder = new[]
    {
        "Overview",
        "Comparison",
        "Getting started",
        "Explanation",
        "How-to guides",
        "Reference",
    };

    var orderedSections = sections
        .OrderBy(section =>
        {
            var index = Array.IndexOf(preferredOrder, section.Name);
            return index < 0 ? int.MaxValue : index;
        })
        .ToList();

    var optionalDiagnostics = new List<TocEntry>();

    foreach (var section in orderedSections)
    {
        builder.AppendLine();
        builder.Append("## ").AppendLine(section.Name);
        builder.AppendLine();

        foreach (var entry in section.Entries)
        {
            AppendLinkLine(builder, entry.Href, entry.Name, pagesByPath, baseUrl);
            if (entry.Children.Count > 0)
            {
                optionalDiagnostics.AddRange(entry.Children);
            }
        }
    }

    builder.AppendLine();
    builder.AppendLine("## Optional");
    builder.AppendLine();
    builder.Append("- [API Reference](").Append(baseUrl).AppendLine("api/AnyCli.html): Generated XML API reference for `AnyCli`, `AnyCli.SpectreConsole`, `AnyCli.Testing`, and `AnyCli.SpectreConsole.Testing`.");
    AppendLinkLine(builder, "changelog.md", "Changelog", pagesByPath, baseUrl);

    foreach (var diagnostic in optionalDiagnostics)
    {
        AppendLinkLine(builder, diagnostic.Href, diagnostic.Name, pagesByPath, baseUrl);
    }

    return builder.ToString();
}

static void AppendLinkLine(
    StringBuilder builder,
    string href,
    string fallbackTitle,
    Dictionary<string, DocPage> pagesByPath,
    string baseUrl)
{
    var url = ToPageUrl(href, baseUrl);
    if (pagesByPath.TryGetValue(href, out var page))
    {
        builder.Append("- [").Append(page.Title).Append("](").Append(url).Append(')');
        if (!string.IsNullOrWhiteSpace(page.Description))
        {
            builder.Append(": ").Append(page.Description);
        }

        builder.AppendLine();
    }
    else
    {
        builder.Append("- [").Append(fallbackTitle).Append("](").Append(url).AppendLine(")");
    }
}

static string BuildLlmsFullTxt(
    List<TocSection> sections,
    Dictionary<string, DocPage> pagesByPath,
    string baseUrl)
{
    var builder = new StringBuilder();
    builder.AppendLine("# AnyCLI Documentation (Full)");
    builder.AppendLine();
    builder.AppendLine(
        "> Complete conceptual documentation for AnyCLI, a source-generated, Native AOT-ready command-line framework for C# and .NET 10 and 11.");
    builder.AppendLine();
    builder.Append("Site: ").AppendLine(baseUrl);
    builder.Append("Index: ").Append(baseUrl).AppendLine("llms.txt");

    var preferredOrder = new[]
    {
        "Overview",
        "Comparison",
        "Getting started",
        "Explanation",
        "How-to guides",
        "Reference",
    };

    var orderedSections = sections
        .OrderBy(section =>
        {
            var index = Array.IndexOf(preferredOrder, section.Name);
            return index < 0 ? int.MaxValue : index;
        })
        .ToList();

    foreach (var section in orderedSections)
    {
        foreach (var entry in section.Entries)
        {
            if (!pagesByPath.TryGetValue(entry.Href, out var page)) continue;

            builder.AppendLine();
            builder.AppendLine("---");
            builder.AppendLine();
            builder.Append("Source: ").AppendLine(ToPageUrl(page.Href, baseUrl));
            builder.AppendLine();
            builder.AppendLine(page.Body);
        }
    }

    return builder.ToString();
}

internal sealed record TocSection(string Name, List<TocEntry> Entries);

internal sealed record TocEntry(string Name, string Href, List<TocEntry> Children);

internal sealed record DocPage(string Href, string Title, string Description, string Body);

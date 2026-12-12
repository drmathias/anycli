#:property TargetFramework=net10.0

// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

const string baseUrl = "https://drmathias.github.io/anycli/";
const string imageUrl = baseUrl + "branding/anycli-social.png";
const string description = "A source-generated, Native AOT-ready command-line framework for .NET.";
const string siteName = "AnyCLI";
const string repositoryUrl = "https://github.com/drmathias/anycli";
const string nugetUrl = "https://www.nuget.org/packages/AnyCli";
const string licenseUrl = "https://github.com/drmathias/anycli/blob/main/LICENSES/MIT.txt";
const string authorName = "Adam Shirt";
const string authorUrl = "https://github.com/drmathias";
const string latestVersionPrefix = "v2/";
const string marker = "<!-- anycli:social-meta -->";

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet run scripts/add-social-meta.cs -- <output-dir>");
    return 1;
}

var outputDirectory = Path.GetFullPath(args[0]);
if (!Directory.Exists(outputDirectory))
{
    Console.Error.WriteLine($"Output directory not found: {outputDirectory}");
    return 1;
}

var updated = 0;
foreach (var filePath in Directory.EnumerateFiles(outputDirectory, "*.html", SearchOption.AllDirectories))
{
    var document = File.ReadAllText(filePath, Encoding.UTF8);
    if (document.Contains(marker, StringComparison.Ordinal)) continue;

    var headCloseIndex = document.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
    if (headCloseIndex < 0) continue;

    var relativePath = Path.GetRelativePath(outputDirectory, filePath).Replace('\\', '/');
    var title = GetPageTitle(document, siteName);
    var language = GetPageLanguage(document);
    var existingDescription = GetPageDescription(document);
    var pageDescription = existingDescription ?? description;
    var isVersionedPath = Regex.IsMatch(relativePath, @"^v\d+/", RegexOptions.CultureInvariant);
    var canonicalRelativePath = relativePath.StartsWith(latestVersionPrefix, StringComparison.Ordinal)
        ? relativePath[latestVersionPrefix.Length..]
        : relativePath;
    var url = GetCanonicalUrl(canonicalRelativePath, baseUrl);
    var jsonLd = GetJsonLd(
        relativePath,
        isVersionedPath,
        title,
        pageDescription,
        language,
        url,
        baseUrl,
        siteName,
        repositoryUrl,
        nugetUrl,
        licenseUrl,
        authorName,
        authorUrl);
    var meta = GetSocialMeta(
        title,
        pageDescription,
        url,
        imageUrl,
        siteName,
        includeMetaDescription: existingDescription is null,
        noIndex: isVersionedPath,
        jsonLd: jsonLd);

    document = document[..headCloseIndex] + meta + document[headCloseIndex..];
    File.WriteAllText(filePath, document, new UTF8Encoding(false));
    updated++;
}

NormalizeSitemap(outputDirectory, baseUrl);

Console.WriteLine($"Added social metadata to {updated} HTML file(s).");
return 0;

static string GetCanonicalUrl(string relativePath, string baseUrl)
{
    return relativePath == "index.html"
        ? baseUrl
        : relativePath.EndsWith("/index.html", StringComparison.Ordinal)
            ? baseUrl + relativePath[..^"index.html".Length]
            : baseUrl + relativePath;
}

static string GetPageTitle(string document, string siteName)
{
    var match = Regex.Match(document, "<title>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
    return !match.Success ? siteName : WebUtility.HtmlDecode(match.Groups[1].Value.Trim());
}

static string GetPageLanguage(string document)
{
    var match = Regex.Match(
        document,
        "<html\\s+lang=\"([^\"]+)\"",
        RegexOptions.IgnoreCase);
    return match.Success ? match.Groups[1].Value : "en";
}

static string? GetPageDescription(string document)
{
    var match = Regex.Match(document, "<meta\\s+name=\"description\"\\s+content=\"([^\"]*)\"", RegexOptions.IgnoreCase);
    if (!match.Success) return null;

    var value = WebUtility.HtmlDecode(match.Groups[1].Value.Trim());
    return string.IsNullOrWhiteSpace(value) ? null : value;
}

static string GetSocialMeta(
    string title,
    string description,
    string url,
    string imageUrl,
    string siteName,
    bool includeMetaDescription,
    bool noIndex,
    string? jsonLd)
{
    var encodedTitle = HtmlEncoder.Default.Encode(title);
    var encodedDescription = HtmlEncoder.Default.Encode(description);
    var encodedUrl = HtmlEncoder.Default.Encode(url);
    var encodedImage = HtmlEncoder.Default.Encode(imageUrl);
    var encodedSite = HtmlEncoder.Default.Encode(siteName);

    var descriptionLine = includeMetaDescription
        ? $"\n    <meta name=\"description\" content=\"{encodedDescription}\">"
        : string.Empty;
    var robotsLine = noIndex
        ? "\n    <meta name=\"robots\" content=\"noindex, follow\">"
        : string.Empty;
    var jsonLdLine = jsonLd is null
        ? string.Empty
        : $"\n    <script type=\"application/ld+json\">{jsonLd}</script>";

    return $"""
    {marker}{descriptionLine}{robotsLine}
    <link rel="canonical" href="{encodedUrl}">
    <meta property="og:type" content="website">
    <meta property="og:site_name" content="{encodedSite}">
    <meta property="og:title" content="{encodedTitle}">
    <meta property="og:description" content="{encodedDescription}">
    <meta property="og:url" content="{encodedUrl}">
    <meta property="og:image" content="{encodedImage}">
    <meta property="og:image:type" content="image/png">
    <meta property="og:image:width" content="1280">
    <meta property="og:image:height" content="640">
    <meta property="og:image:alt" content="{encodedSite} terminal logo">
    <meta name="twitter:card" content="summary_large_image">
    <meta name="twitter:title" content="{encodedTitle}">
    <meta name="twitter:description" content="{encodedDescription}">
    <meta name="twitter:image" content="{encodedImage}">{jsonLdLine}

""";
}

static string? GetJsonLd(
    string relativePath,
    bool isVersionedPath,
    string title,
    string description,
    string language,
    string url,
    string baseUrl,
    string siteName,
    string repositoryUrl,
    string nugetUrl,
    string licenseUrl,
    string authorName,
    string authorUrl)
{
    if (isVersionedPath || relativePath.StartsWith("api/", StringComparison.Ordinal)) return null;

    static void WriteAuthor(Utf8JsonWriter writer, string name, string url)
    {
        writer.WriteStartObject("author");
        writer.WriteString("@type", "Person");
        writer.WriteString("name", name);
        writer.WriteString("url", url);
        writer.WriteEndObject();
    }

    using var stream = new MemoryStream();
    using (var writer = new Utf8JsonWriter(stream))
    {
        writer.WriteStartObject();
        writer.WriteString("@context", "https://schema.org");

        if (relativePath == "index.html")
        {
            writer.WriteStartArray("@graph");

            writer.WriteStartObject();
            writer.WriteString("@type", "SoftwareSourceCode");
            writer.WriteString("name", siteName);
            writer.WriteString("description", description);
            writer.WriteString("url", baseUrl);
            writer.WriteString("codeRepository", repositoryUrl);
            writer.WriteString("programmingLanguage", "C#");
            writer.WriteString("runtimePlatform", ".NET 10, .NET 11");
            writer.WriteString("license", licenseUrl);
            WriteAuthor(writer, authorName, authorUrl);
            writer.WriteStartArray("sameAs");
            writer.WriteStringValue(repositoryUrl);
            writer.WriteStringValue(nugetUrl);
            writer.WriteEndArray();
            writer.WriteEndObject();

            writer.WriteStartObject();
            writer.WriteString("@type", "WebSite");
            writer.WriteString("name", siteName);
            writer.WriteString("url", baseUrl);
            writer.WriteString("description", description);
            writer.WriteString("inLanguage", language);
            writer.WriteEndObject();

            writer.WriteEndArray();
        }
        else
        {
            writer.WriteString("@type", "TechArticle");
            writer.WriteString("headline", StripSiteSuffix(title, siteName));
            writer.WriteString("description", description);
            writer.WriteString("url", url);
            writer.WriteString("inLanguage", language);
            WriteAuthor(writer, authorName, authorUrl);
            writer.WriteStartObject("isPartOf");
            writer.WriteString("@type", "WebSite");
            writer.WriteString("name", siteName);
            writer.WriteString("url", baseUrl);
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
    }

    return Encoding.UTF8.GetString(stream.ToArray());
}

static string StripSiteSuffix(string title, string siteName)
{
    var suffix = $" | {siteName}";
    return title.EndsWith(suffix, StringComparison.Ordinal)
        ? title[..^suffix.Length].Trim()
        : title;
}

static void NormalizeSitemap(string outputDirectory, string baseUrl)
{
    var sitemapPath = Path.Combine(outputDirectory, "sitemap.xml");
    if (!File.Exists(sitemapPath)) return;

    var content = File.ReadAllText(sitemapPath, Encoding.UTF8);
    var normalized = content.Replace(
        $"<loc>{baseUrl}index.html</loc>",
        $"<loc>{baseUrl}</loc>",
        StringComparison.Ordinal);

    if (!string.Equals(content, normalized, StringComparison.Ordinal))
    {
        File.WriteAllText(sitemapPath, normalized, new UTF8Encoding(false));
    }
}

#:property TargetFramework=net10.0

// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

const string baseUrl = "https://drmathias.github.io/anycli/";
const string imageUrl = baseUrl + "branding/anycli-social.png";
const string description = "A source-generated, Native AOT-ready command-line framework for .NET.";
const string siteName = "AnyCLI";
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
    var existingDescription = GetPageDescription(document);
    var pageDescription = existingDescription ?? description;
    var isVersionedPath = Regex.IsMatch(relativePath, @"^v\d+/", RegexOptions.CultureInvariant);
    var canonicalRelativePath = relativePath.StartsWith(latestVersionPrefix, StringComparison.Ordinal)
        ? relativePath[latestVersionPrefix.Length..]
        : relativePath;
    var url = GetCanonicalUrl(canonicalRelativePath, baseUrl);
    var meta = GetSocialMeta(
        title,
        pageDescription,
        url,
        imageUrl,
        siteName,
        includeMetaDescription: existingDescription is null,
        noIndex: isVersionedPath);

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
    bool noIndex)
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
    <meta name="twitter:image" content="{encodedImage}">

""";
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

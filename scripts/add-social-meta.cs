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
    document = EnhanceContent(document, outputDirectory, Path.GetDirectoryName(filePath)!, title, siteName);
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
    if (isVersionedPath) return null;

    var isHomepage = relativePath == "index.html";
    var isApi = relativePath.StartsWith("api/", StringComparison.Ordinal);
    var websiteId = baseUrl + "#website";
    var personId = authorUrl + "#person";
    var headline = StripSiteSuffix(title, siteName);

    static void WriteWebsite(Utf8JsonWriter writer, string websiteId, string siteName, string baseUrl, string description, string language, string personId)
    {
        writer.WriteStartObject();
        writer.WriteString("@type", "WebSite");
        writer.WriteString("@id", websiteId);
        writer.WriteString("name", siteName);
        writer.WriteString("url", baseUrl);
        writer.WriteString("description", description);
        writer.WriteString("inLanguage", language);
        writer.WriteStartObject("publisher");
        writer.WriteString("@id", personId);
        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    static void WritePerson(Utf8JsonWriter writer, string personId, string authorName, string authorUrl)
    {
        writer.WriteStartObject();
        writer.WriteString("@type", "Person");
        writer.WriteString("@id", personId);
        writer.WriteString("name", authorName);
        writer.WriteString("url", authorUrl);
        writer.WriteEndObject();
    }

    using var stream = new MemoryStream();
    using (var writer = new Utf8JsonWriter(stream))
    {
        writer.WriteStartObject();
        writer.WriteString("@context", "https://schema.org");
        writer.WriteStartArray("@graph");

        if (isHomepage)
        {
            writer.WriteStartObject();
            writer.WriteString("@type", "SoftwareSourceCode");
            writer.WriteString("@id", baseUrl + "#software");
            writer.WriteString("name", siteName);
            writer.WriteString("description", description);
            writer.WriteString("url", baseUrl);
            writer.WriteString("codeRepository", repositoryUrl);
            writer.WriteString("programmingLanguage", "C#");
            writer.WriteString("runtimePlatform", ".NET 10, .NET 11");
            writer.WriteString("license", licenseUrl);
            writer.WriteStartObject("author");
            writer.WriteString("@id", personId);
            writer.WriteEndObject();
            writer.WriteStartArray("sameAs");
            writer.WriteStringValue(repositoryUrl);
            writer.WriteStringValue(nugetUrl);
            writer.WriteEndArray();
            writer.WriteEndObject();

            WriteWebsite(writer, websiteId, siteName, baseUrl, description, language, personId);
            WritePerson(writer, personId, authorName, authorUrl);
        }
        else
        {
            writer.WriteStartObject();
            writer.WriteString("@type", isApi ? "WebPage" : "TechArticle");
            writer.WriteString("@id", url + (isApi ? "#webpage" : "#article"));
            if (isApi)
            {
                writer.WriteString("name", headline);
            }
            else
            {
                writer.WriteString("headline", headline);
            }

            writer.WriteString("description", description);
            writer.WriteString("url", url);
            writer.WriteString("inLanguage", language);
            writer.WriteStartObject("author");
            writer.WriteString("@id", personId);
            writer.WriteEndObject();
            writer.WriteStartObject("isPartOf");
            writer.WriteString("@id", websiteId);
            writer.WriteEndObject();
            writer.WriteEndObject();

            writer.WriteStartObject();
            writer.WriteString("@type", "BreadcrumbList");
            writer.WriteString("@id", url + "#breadcrumb");
            writer.WriteStartArray("itemListElement");

            writer.WriteStartObject();
            writer.WriteString("@type", "ListItem");
            writer.WriteNumber("position", 1);
            writer.WriteString("name", "Home");
            writer.WriteString("item", baseUrl);
            writer.WriteEndObject();

            writer.WriteStartObject();
            writer.WriteString("@type", "ListItem");
            writer.WriteNumber("position", 2);
            writer.WriteString("name", headline);
            writer.WriteString("item", url);
            writer.WriteEndObject();

            writer.WriteEndArray();
            writer.WriteEndObject();

            WriteWebsite(writer, websiteId, siteName, baseUrl, description, language, personId);
            WritePerson(writer, personId, authorName, authorUrl);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    return Encoding.UTF8.GetString(stream.ToArray());
}

static string EnhanceContent(
    string document,
    string outputDirectory,
    string pageDirectory,
    string title,
    string siteName)
{
    var heroImageIndex = -1;
    var h1Match = Regex.Match(document, "<h1\\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    if (h1Match.Success)
    {
        var firstImage = Regex.Match(
            document[h1Match.Index..],
            "<img\\b[^>]*>",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (firstImage.Success &&
            TryGetLocalImageWidth(firstImage.Value, outputDirectory, pageDirectory, out var heroWidth) &&
            heroWidth >= 300)
        {
            heroImageIndex = h1Match.Index + firstImage.Index;
        }
    }

    document = Regex.Replace(
        document,
        "<img\\b[^>]*>",
        match => EnhanceImageTag(
            match.Value,
            outputDirectory,
            pageDirectory,
            skipLazy: match.Index == heroImageIndex),
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    var tableLabel = StripSiteSuffix(title, siteName);
    var builder = new StringBuilder();
    var lastIndex = 0;
    foreach (Match match in Regex.Matches(document, "<table\\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
    {
        var tag = match.Value;
        builder.Append(document, lastIndex, match.Index - lastIndex);
        lastIndex = match.Index + tag.Length;

        var afterTag = document.AsSpan(lastIndex).TrimStart();
        if (tag.Contains("aria-label=", StringComparison.OrdinalIgnoreCase) ||
            afterTag.StartsWith("<caption", StringComparison.OrdinalIgnoreCase))
        {
            builder.Append(tag);
            continue;
        }

        var heading = Regex.Matches(
            document[..match.Index],
            "<h[1-6]\\b[^>]*>(.*?)</h[1-6]>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
        var label = tableLabel;
        if (heading.Count > 0)
        {
            var text = Regex.Replace(heading[^1].Groups[1].Value, "<[^>]+>", string.Empty);
            text = WebUtility.HtmlDecode(text).Trim();
            if (text.Length > 0) label = text;
        }

        var closing = tag.LastIndexOf('>');
        builder.Append(tag, 0, closing);
        builder.Append(" aria-label=\"");
        builder.Append(HtmlEncoder.Default.Encode(label));
        builder.Append("\"");
        builder.Append(tag, closing, tag.Length - closing);
    }

    builder.Append(document, lastIndex, document.Length - lastIndex);
    return builder.ToString();
}

static string EnhanceImageTag(string tag, string outputDirectory, string pageDirectory, bool skipLazy)
{
    if (Regex.IsMatch(tag, "\\bid=\"logo\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
    {
        return tag;
    }

    var result = tag;
    if (!skipLazy && !Regex.IsMatch(result, "\\bloading=", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
    {
        result = result[..^1] + " loading=\"lazy\">";
    }

    if (!TryGetLocalImageSource(result, outputDirectory, pageDirectory, out var imagePath))
    {
        return result;
    }

    if (!TryGetImageDimensions(imagePath, out var width, out var height))
    {
        return result;
    }

    result = Regex.Replace(
        result,
        "\\bwidth=\"[^\"]*\"",
        $"width=\"{width}\"",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    if (!Regex.IsMatch(result, "\\bwidth=", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
    {
        result = result[..^1] + $" width=\"{width}\">";
    }

    result = Regex.Replace(
        result,
        "\\bheight=\"[^\"]*\"",
        string.Empty,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    result = result[..^1] + $" height=\"{height}\">";
    return result;
}

static bool TryGetLocalImageSource(
    string tag,
    string outputDirectory,
    string pageDirectory,
    out string imagePath)
{
    imagePath = string.Empty;
    var srcMatch = Regex.Match(tag, "\\bsrc=\"([^\"]+)\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    if (!srcMatch.Success) return false;

    var src = WebUtility.HtmlDecode(srcMatch.Groups[1].Value);
    if (src.Contains("://", StringComparison.Ordinal) ||
        src.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
        src.StartsWith('/'))
    {
        return false;
    }

    imagePath = Path.GetFullPath(Path.Combine(pageDirectory, src));
    var outputRoot = Path.GetFullPath(outputDirectory);
    return imagePath.StartsWith(outputRoot, StringComparison.Ordinal) && File.Exists(imagePath);
}

static bool TryGetLocalImageWidth(
    string tag,
    string outputDirectory,
    string pageDirectory,
    out int width)
{
    width = 0;
    return TryGetLocalImageSource(tag, outputDirectory, pageDirectory, out var imagePath) &&
        TryGetImageDimensions(imagePath, out width, out _);
}

static bool TryGetImageDimensions(string path, out int width, out int height)
{
    width = 0;
    height = 0;
    try
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length >= 24 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
        {
            width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            return true;
        }

        if (bytes.Length >= 10 && bytes[0] == 'G' && bytes[1] == 'I' && bytes[2] == 'F')
        {
            width = bytes[6] | (bytes[7] << 8);
            height = bytes[8] | (bytes[9] << 8);
            return true;
        }

        if (bytes.Length >= 30 &&
            bytes[0] == 'R' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == 'F' &&
            bytes[8] == 'W' && bytes[9] == 'E' && bytes[10] == 'B' && bytes[11] == 'P')
        {
            var chunk = Encoding.ASCII.GetString(bytes, 12, 4);
            if (chunk == "VP8X")
            {
                width = 1 + (bytes[24] | (bytes[25] << 8) | (bytes[26] << 16));
                height = 1 + (bytes[27] | (bytes[28] << 8) | (bytes[29] << 16));
                return true;
            }

            if (chunk == "VP8L" && bytes.Length >= 25 && bytes[20] == 0x2F)
            {
                var bits = bytes[21] | (bytes[22] << 8) | (bytes[23] << 16) | (bytes[24] << 24);
                width = 1 + (bits & 0x3FFF);
                height = 1 + ((bits >> 14) & 0x3FFF);
                return true;
            }

            if (chunk == "VP8 " && bytes.Length >= 30 &&
                bytes[23] == 0x9D && bytes[24] == 0x01 && bytes[25] == 0x2A)
            {
                width = (bytes[26] | (bytes[27] << 8)) & 0x3FFF;
                height = (bytes[28] | (bytes[29] << 8)) & 0x3FFF;
                return true;
            }
        }

        if (Path.GetExtension(path).Equals(".svg", StringComparison.OrdinalIgnoreCase))
        {
            var text = Encoding.UTF8.GetString(bytes);
            var tag = Regex.Match(text, "<svg\\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (!tag.Success) return false;

            var widthMatch = Regex.Match(tag.Value, "\\bwidth=\"([0-9.]+)", RegexOptions.IgnoreCase);
            var heightMatch = Regex.Match(tag.Value, "\\bheight=\"([0-9.]+)", RegexOptions.IgnoreCase);
            if (widthMatch.Success && heightMatch.Success &&
                double.TryParse(widthMatch.Groups[1].Value, out var w) &&
                double.TryParse(heightMatch.Groups[1].Value, out var h))
            {
                width = (int)Math.Round(w);
                height = (int)Math.Round(h);
                return width > 0 && height > 0;
            }

            var viewBox = Regex.Match(tag.Value, "\\bviewBox=\"\\s*[0-9.-]+[ ,]+[0-9.-]+[ ,]+([0-9.]+)[ ,]+([0-9.]+)", RegexOptions.IgnoreCase);
            if (viewBox.Success &&
                double.TryParse(viewBox.Groups[1].Value, out var vw) &&
                double.TryParse(viewBox.Groups[2].Value, out var vh))
            {
                width = (int)Math.Round(vw);
                height = (int)Math.Round(vh);
                return width > 0 && height > 0;
            }
        }
    }
    catch (IOException)
    {
    }

    return false;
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

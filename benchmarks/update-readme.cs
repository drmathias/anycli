// SPDX-FileCopyrightText: 2026 Adam Shirt <adamshirt@outlook.com>
//
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

var repoRoot = args.Length > 0
    ? Path.GetFullPath(args[0])
    : Directory.GetCurrentDirectory();

var readmePath = Path.Combine(repoRoot, "README.md");
var resultsDirectory = Path.Combine(repoRoot, "benchmarks", "results", "latest");

var scenarios = new (string ClassName, string Title, bool IncludeAllocation)[]
{
    ("InvokeTypicalBenchmarks", "Invocation", true),
    ("ColdStartJitBenchmarks", "Cold start (JIT)", false),
    ("ColdStartAotBenchmarks", "Cold start (NativeAOT)", false),
};

var frameworkNames = new Dictionary<string, string>(StringComparer.Ordinal)
{
    ["AnyCli"] = "AnyCLI",
    ["SystemCommandLine"] = "System.CommandLine",
    ["SpectreConsoleCli"] = "Spectre.Console.Cli",
    ["ConsoleAppFramework"] = "ConsoleAppFramework",
    ["CliFx"] = "CliFx",
    ["XenoAtomCommandLine"] = "XenoAtom.CommandLine",
};

const string startMarker = "<!-- benchmarks:start -->";
const string endMarker = "<!-- benchmarks:end -->";
const string takeawaysStartMarker = "<!-- key-takeaways:start -->";
const string takeawaysEndMarker = "<!-- key-takeaways:end -->";
const string performanceSummaryStartMarker = "<!-- performance-summary:start -->";
const string performanceSummaryEndMarker = "<!-- performance-summary:end -->";
const string anyCliPerformanceStartMarker = "<!-- anycli-performance:start -->";
const string anyCliPerformanceEndMarker = "<!-- anycli-performance:end -->";

var section = BuildSection();
UpdateSection(readmePath, startMarker, endMarker, section);

var benchmarksDocPath = Path.Combine(
    repoRoot,
    "docs",
    "comparison",
    "benchmarks.md");
if (File.Exists(benchmarksDocPath))
{
    UpdateSection(benchmarksDocPath, startMarker, endMarker, section);
    UpdateSection(
        benchmarksDocPath,
        takeawaysStartMarker,
        takeawaysEndMarker,
        BuildKeyTakeaways());
}

var indexPath = Path.Combine(repoRoot, "docs", "index.md");
if (File.Exists(indexPath))
{
    UpdateSection(
        indexPath,
        performanceSummaryStartMarker,
        performanceSummaryEndMarker,
        BuildIndexPerformanceSummary());
}

var otherFrameworksPath = Path.Combine(
    repoRoot,
    "docs",
    "comparison",
    "other-cli-frameworks.md");
if (File.Exists(otherFrameworksPath))
{
    UpdateSection(
        otherFrameworksPath,
        anyCliPerformanceStartMarker,
        anyCliPerformanceEndMarker,
        BuildOtherFrameworksPerformanceBullet());
}

void UpdateSection(
    string path,
    string start,
    string end,
    string replacementSection)
{
    var content = File.ReadAllText(path);
    var startIndex = content.IndexOf(start, StringComparison.Ordinal);
    var endIndex = content.IndexOf(end, StringComparison.Ordinal);
    if (startIndex < 0 || endIndex < startIndex)
    {
        throw new InvalidOperationException($"Section markers were not found in '{path}'.");
    }

    startIndex += start.Length;
    var replacement = $"\n{replacementSection}\n";
    content = string.Concat(content.AsSpan(0, startIndex), replacement, content.AsSpan(endIndex));
    File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
}

string BuildSection()
{
    var lines = new List<string>();
    var environment = ReadEnvironment();
    if (environment is not null) lines.Add($"_Environment: {environment}._");

    foreach (var (className, title, includeAllocation) in scenarios)
    {
        var reportPath = Path.Combine(resultsDirectory, $"AnyCli.Benchmarks.{className}-report.csv");

        if (!File.Exists(reportPath)) continue;

        var rows = ReadRows(reportPath);
        if (rows.Count == 0) continue;

        lines.Add(string.Empty);
        lines.Add($"### {title}");
        lines.Add(string.Empty);
        lines.AddRange(FormatTable(rows, includeAllocation));
    }

    if (lines.Count == 0) lines.Add("_No benchmark results are available yet._");
    else
    {
        lines.Add(string.Empty);
        lines.Add("_Ranks are BenchmarkDotNet statistical ranks; ties indicate statistically similar results._");
    }

    return string.Join('\n', lines);
}

string BuildKeyTakeaways()
{
    var bullets = new List<string>();

    var invocationRows = ReadScenarioRows("InvokeTypicalBenchmarks");
    if (invocationRows is not null &&
        FindRow(invocationRows, "AnyCli") is { } invocationAny)
    {
        var anyNs = ParseDuration(invocationAny["Mean"]);
        var allocated = FormatAllocation(invocationAny.GetValueOrDefault("Allocated"));
        var title = GetInvocationTitle(anyNs);

        var faster = new List<(string Name, double Ratio)>();
        var slower = new List<(string Name, double Mean)>();

        foreach (var row in invocationRows)
        {
            var method = row["Method"];
            if (method == "AnyCli") continue;

            var mean = ParseDuration(row["Mean"]);
            var name = frameworkNames.GetValueOrDefault(method, method);

            if (mean > anyNs && anyNs > 0) faster.Add((name, mean / anyNs));
            else if (mean < anyNs) slower.Add((name, mean));
        }

        faster.Sort(static (left, right) => left.Ratio.CompareTo(right.Ratio));
        slower.Sort(static (left, right) => left.Mean.CompareTo(right.Mean));

        var bullet =
            $"- **{title}:** AnyCLI binds parameters and dispatches a command in " +
            $"~{FormatNanoseconds(anyNs)} ({allocated} allocated)";
        var clauses = new List<string>();

        if (faster.Count > 0)
        {
            var phrases = faster
                .Select(item => $"{FormatRatio(item.Ratio)}× faster than `{item.Name}`")
                .ToList();
            clauses.Add($"roughly {JoinWithAnd(phrases)}");
        }

        if (slower.Count > 0)
        {
            var names = slower.Select(item => item.Name).ToList();
            var phrase = JoinNames(names);
            clauses.Add(faster.Count > 0 ? $"while trailing {phrase}" : $"trailing {phrase}");
        }

        if (clauses.Count > 0) bullet += " — " + string.Join(", ", clauses);
        bullet += ".";
        bullets.Add(bullet);
    }

    var jitRows = ReadScenarioRows("ColdStartJitBenchmarks");
    var aotRows = ReadScenarioRows("ColdStartAotBenchmarks");
    var jitAny = jitRows is null ? null : FindRow(jitRows, "AnyCli");
    var aotAny = aotRows is null ? null : FindRow(aotRows, "AnyCli");

    if (jitAny is not null && aotAny is not null)
    {
        var jitMs = ParseMilliseconds(jitAny["Mean"]);
        var aotMs = ParseMilliseconds(aotAny["Mean"]);
        var speedup = aotMs > 0 ? jitMs / aotMs : 0;
        var aotRank = ParseRank(aotAny);
        var peers = aotRows!
            .Where(row => row["Method"] != "AnyCli" && ParseRank(row) == aotRank)
            .OrderBy(row => ParseDuration(row["Mean"]))
            .Select(row => frameworkNames.GetValueOrDefault(row["Method"], row["Method"]))
            .ToList();

        var peerPhrase = peers.Count > 0
            ? $"sharing statistical rank {aotRank} with {JoinNames(peers)}"
            : $"achieving statistical rank {aotRank}";
        var title = speedup >= 1
            ? $"**~{FormatRatio(speedup)}× faster startup with Native AOT:**"
            : "**Native AOT startup:**";
        var verb = speedup >= 1 ? "drops" : "changes";

        bullets.Add(
            $"- {title} Publishing with `PublishAot=true` {verb} AnyCLI's cold start from " +
            $"~{FormatMilliseconds(jitMs)} ms under JIT to ~{FormatMilliseconds(aotMs)} ms under " +
            $"Native AOT, {peerPhrase}.");
    }

    if (jitRows is not null && jitAny is not null)
    {
        var anyMs = ParseMilliseconds(jitAny["Mean"]);
        var anyRank = ParseRank(jitAny);
        var faster = new List<(string Name, double Mean)>();
        var peers = new List<(string Name, double Mean)>();
        var slower = new List<(string Name, double Mean)>();

        foreach (var row in jitRows)
        {
            var method = row["Method"];
            if (method == "AnyCli") continue;

            var mean = ParseDuration(row["Mean"]);
            var rank = ParseRank(row);
            var name = frameworkNames.GetValueOrDefault(method, method);
            var entry = (Name: name, Mean: mean);

            if (rank < anyRank) faster.Add(entry);
            else if (rank == anyRank) peers.Add(entry);
            else slower.Add(entry);
        }

        faster.Sort(static (left, right) => left.Mean.CompareTo(right.Mean));
        peers.Sort(static (left, right) => left.Mean.CompareTo(right.Mean));
        slower.Sort(static (left, right) => left.Mean.CompareTo(right.Mean));

        var clauses = new List<string>();
        if (faster.Count > 0)
        {
            clauses.Add($"behind {JoinNames(faster.Select(item => item.Name).ToList())}");
        }

        if (peers.Count > 0)
        {
            clauses.Add($"comparable to {JoinNames(peers.Select(item => item.Name).ToList())}");
        }

        if (slower.Count > 0)
        {
            clauses.Add($"ahead of {JoinNames(slower.Select(item => item.Name).ToList())}");
        }

        var bullet =
            $"- **Competitive JIT startup:** Under standard JIT execution, AnyCLI starts in " +
            $"~{FormatMilliseconds(anyMs)} ms";
        if (clauses.Count > 0) bullet += " — " + JoinWithAnd(clauses);
        bullet += ".";
        bullets.Add(bullet);
    }

    if (bullets.Count == 0) return "_No benchmark results are available yet._";
    return string.Join('\n', bullets);
}

string BuildIndexPerformanceSummary()
{
    var invocationRows = ReadScenarioRows("InvokeTypicalBenchmarks");
    var aotRows = ReadScenarioRows("ColdStartAotBenchmarks");
    var invocationAny = invocationRows is null
        ? null
        : FindRow(invocationRows, "AnyCli");
    var aotAny = aotRows is null ? null : FindRow(aotRows, "AnyCli");

    var sentences = new List<string>
    {
        "AnyCLI supports Native AOT and trimming across both the core package and the Spectre.Console adapter.",
    };

    if (invocationAny is not null)
    {
        sentences.Add(BuildIndexInvocationSentence(ParseDuration(invocationAny["Mean"])));
    }

    if (aotAny is not null)
    {
        sentences.Add(
            $"Native AOT cold start takes ~{FormatMilliseconds(ParseMilliseconds(aotAny["Mean"]))} ms.");
    }

    sentences.Add("See the [benchmarks](comparison/benchmarks.md) for full details.");
    return string.Join(' ', sentences);
}

static string BuildIndexInvocationSentence(double nanoseconds) =>
    nanoseconds switch
    {
        < 1_000 =>
            $"On the repository benchmark suite, in-process command invocation runs in under one microsecond (~{FormatNanoseconds(nanoseconds)}).",
        < 1_500 =>
            $"On the repository benchmark suite, in-process command invocation takes around one microsecond (~{FormatNanoseconds(nanoseconds)}).",
        _ =>
            $"On the repository benchmark suite, in-process command invocation takes ~{FormatNanoseconds(nanoseconds)}.",
    };

string BuildOtherFrameworksPerformanceBullet()
{
    var invocationRows = ReadScenarioRows("InvokeTypicalBenchmarks");
    var invocationAny = invocationRows is null
        ? null
        : FindRow(invocationRows, "AnyCli");

    if (invocationRows is null || invocationAny is null)
    {
        return "- AnyCLI provides a stronger built-in help, error, and localization layer.";
    }

    var anyNs = ParseDuration(invocationAny["Mean"]);
    var faster = new List<(string Name, double Mean)>();
    var slower = new List<(string Name, double Mean)>();
    var comparedMethods = new HashSet<string>(StringComparer.Ordinal)
    {
        "ConsoleAppFramework",
        "SystemCommandLine",
        "SpectreConsoleCli",
    };

    foreach (var row in invocationRows)
    {
        var method = row["Method"];
        if (!comparedMethods.Contains(method)) continue;

        var mean = ParseDuration(row["Mean"]);
        var name = frameworkNames.GetValueOrDefault(method, method);
        if (mean > anyNs) faster.Add((name, mean));
        else if (mean < anyNs) slower.Add((name, mean));
    }

    faster.Sort(static (left, right) => left.Mean.CompareTo(right.Mean));
    slower.Sort(static (left, right) => left.Mean.CompareTo(right.Mean));

    var fasterNames = faster.Select(item => item.Name).ToList();
    var slowerNames = slower.Select(item => item.Name).ToList();
    var comparison = fasterNames.Count > 0 && slowerNames.Count > 0
        ? $" — slower than {JoinNames(slowerNames)}, yet faster than {JoinNames(fasterNames)}"
        : slowerNames.Count > 0
            ? $" — slower than {JoinNames(slowerNames)}"
            : fasterNames.Count > 0
                ? $" — faster than {JoinNames(fasterNames)}"
                : string.Empty;

    return $"- {BuildInvocationPhrase(anyNs)}{comparison}, while providing a stronger built-in help, error, and localization layer.";
}

static string BuildInvocationPhrase(double nanoseconds) =>
    nanoseconds switch
    {
        < 1_000 =>
            $"AnyCLI invokes in under one microsecond (~{FormatNanoseconds(nanoseconds)})",
        < 1_500 =>
            $"AnyCLI invokes in around one microsecond (~{FormatNanoseconds(nanoseconds)})",
        _ => $"AnyCLI invokes in ~{FormatNanoseconds(nanoseconds)}",
    };

static string GetInvocationTitle(double nanoseconds) =>
    nanoseconds switch
    {
        < 1_000 => "Under one microsecond",
        < 1_500 => "Around one microsecond",
        _ => "Low-overhead invocation",
    };

List<Dictionary<string, string>>? ReadScenarioRows(string className)
{
    var reportPath = Path.Combine(
        resultsDirectory,
        $"AnyCli.Benchmarks.{className}-report.csv");
    if (!File.Exists(reportPath)) return null;

    var rows = ReadRows(reportPath);
    return rows.Count == 0 ? null : rows;
}

static Dictionary<string, string>? FindRow(
    List<Dictionary<string, string>> rows,
    string method) =>
    rows.FirstOrDefault(row =>
        row.TryGetValue("Method", out var value) && value == method);

static int ParseRank(Dictionary<string, string> row) =>
    int.Parse(row["Rank"], CultureInfo.InvariantCulture);

static double ParseMilliseconds(string value) =>
    ParseDuration(value) / 1_000_000.0;

static string FormatNanoseconds(double nanoseconds) =>
    $"{nanoseconds.ToString("N0", CultureInfo.InvariantCulture)} ns";

static string FormatMilliseconds(double milliseconds) =>
    milliseconds.ToString("0.#", CultureInfo.InvariantCulture);

static string FormatRatio(double ratio) =>
    ratio >= 10
        ? Math.Round(ratio, MidpointRounding.AwayFromZero)
            .ToString("0", CultureInfo.InvariantCulture)
        : ratio.ToString("0.#", CultureInfo.InvariantCulture);

static string FormatAllocation(string? value)
{
    if (string.IsNullOrWhiteSpace(value)) return "0 B";

    var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length == 2 &&
        parts[1] == "B" &&
        double.TryParse(
            parts[0].Replace(",", string.Empty),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var bytes))
    {
        return $"{bytes.ToString("N0", CultureInfo.InvariantCulture)} B";
    }

    return value;
}

static string JoinNames(IReadOnlyList<string> names) =>
    JoinWithAnd(names.Select(name => $"`{name}`").ToList());

static string JoinWithAnd(IReadOnlyList<string> values)
{
    if (values.Count == 0) return string.Empty;
    if (values.Count == 1) return values[0];
    if (values.Count == 2) return $"{values[0]} and {values[1]}";

    return string.Join(", ", values.Take(values.Count - 1)) + ", and " + values[^1];
}

string? ReadEnvironment()
{
    var report = Directory
        .GetFiles(resultsDirectory, "*-report-github.md")
        .OrderBy(path => path, StringComparer.Ordinal)
        .FirstOrDefault();

    if (report is null) return null;

    string? osName = null;
    string? cpu = null;
    string? cores = null;
    string? sdk = null;
    string? runtime = null;
    string? architecture = null;

    foreach (var rawLine in File.ReadLines(report))
    {
        var line = rawLine.Trim();
        if (line.StartsWith("BenchmarkDotNet v", StringComparison.Ordinal))
        {
            var separatorIndex = line.IndexOf(", ", StringComparison.Ordinal);
            var environment = separatorIndex >= 0 ? line[(separatorIndex + 2)..] : line;
            var parenthesisIndex = environment.IndexOf(" (", StringComparison.Ordinal);
            osName = parenthesisIndex >= 0 ? environment[..parenthesisIndex] : environment;
        }
        else if (line.Contains("logical", StringComparison.Ordinal) &&
                 line.Contains("CPU", StringComparison.Ordinal))
        {
            var commaIndex = line.IndexOf(',');
            var cpuPart = commaIndex >= 0 ? line[..commaIndex] : line;
            var cpuIndex = cpuPart.IndexOf(" CPU", StringComparison.OrdinalIgnoreCase);
            cpu = (cpuIndex >= 0 ? cpuPart[..cpuIndex] : cpuPart).Trim();

            var coreMatch = Regex.Match(line, @"(\d+)\s+logical");
            if (coreMatch.Success) cores = $"{coreMatch.Groups[1].Value} logical cores";
        }
        else if (line.StartsWith(".NET SDK ", StringComparison.Ordinal)) sdk = line;
        else if (line.Contains("[Host]", StringComparison.Ordinal))
        {
            var runtimeMatch = Regex.Match(line, @":\s*(\.NET\s+[^,\s]+)");
            if (runtimeMatch.Success) runtime = runtimeMatch.Groups[1].Value;

            var architectureMatch = Regex.Match(line, @"\b(X64|X86|Arm64)\b", RegexOptions.IgnoreCase);

            if (architectureMatch.Success) architecture = architectureMatch.Groups[1].Value;
        }
    }

    var parts = new[] { osName, cpu, cores, sdk, runtime, architecture }
        .Where(part => !string.IsNullOrWhiteSpace(part))
        .ToArray();

    return parts.Length == 0 ? null : string.Join(", ", parts);
}

List<Dictionary<string, string>> ReadRows(string reportPath)
{
    var lines = File.ReadAllLines(reportPath);
    if (lines.Length == 0) return [];

    var headers = ParseCsvLine(lines[0].TrimStart('\uFEFF'));
    var rows = new List<Dictionary<string, string>>();

    foreach (var line in lines.Skip(1))
    {
        if (string.IsNullOrWhiteSpace(line)) continue;

        var fields = ParseCsvLine(line);
        var row = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < headers.Count && index < fields.Count; index++) row[headers[index]] = fields[index];

        rows.Add(row);
    }

    rows = [.. rows.Where(row => row.TryGetValue("Job", out var job) && job != "Dry")];

    if (rows.Count == 0) return [];

    var selectedJob = rows[0]["Job"];
    return rows.Where(row => row["Job"] == selectedJob).ToList();
}

List<string> FormatTable(List<Dictionary<string, string>> rows, bool includeAllocation)
{
    var sortedRows = rows
        .OrderBy(row => int.Parse(row["Rank"], CultureInfo.InvariantCulture))
        .ThenBy(row => ParseDuration(row["Mean"]))
        .ToList();

    List<string> lines = includeAllocation
        ?
        [
            "| Rank | Framework | Mean | Median | Ratio | Allocated |",
            "| ---: | --- | ---: | ---: | ---: | ---: |",
        ]
        :
        [
            "| Rank | Framework | Mean | Median | Ratio |",
            "| ---: | --- | ---: | ---: | ---: |",
        ];

    foreach (var row in sortedRows)
    {
        var method = frameworkNames.GetValueOrDefault(row["Method"], row["Method"]);
        var fields = new List<string>
        {
            row["Rank"],
            method,
            row["Mean"],
            row["Median"],
            row["Ratio"],
        };

        if (includeAllocation) fields.Add(row["Allocated"]);

        if (row["Method"] == "AnyCli") fields = [.. fields.Select(field => $"**{field}**")];

        lines.Add("| " + string.Join(" | ", fields) + " |");
    }

    return lines;
}

static double ParseDuration(string value)
{
    var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    var number = double.Parse(parts[0].Replace(",", string.Empty), CultureInfo.InvariantCulture);
    var multiplier = parts[1] switch
    {
        "ns" => 1.0,
        "us" => 1_000.0,
        "ms" => 1_000_000.0,
        "s" => 1_000_000_000.0,
        _ => throw new InvalidOperationException($"Unknown duration unit '{parts[1]}'."),
    };

    return number * multiplier;
}

static List<string> ParseCsvLine(string line)
{
    var fields = new List<string>();
    var builder = new StringBuilder();
    var inQuotes = false;

    for (var index = 0; index < line.Length; index++)
    {
        var character = line[index];
        if (character == '"')
        {
            if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
            {
                builder.Append('"');
                index++;
            }
            else inQuotes = !inQuotes;
        }
        else if (character == ',' && !inQuotes)
        {
            fields.Add(builder.ToString());
            builder.Clear();
        }
        else builder.Append(character);
    }

    fields.Add(builder.ToString());
    return fields;
}

using System.Text.RegularExpressions;

namespace ProLyric.Services;

/// <summary>
/// Cleans unwanted leading verse numbers and punctuation/symbols from lyrics
/// while preserving '-' word breaks and trailing repetition numbers/markers (e.g., "(2)", "x2", "2").
/// </summary>
public static class LyricCleanerService
{
    private static readonly Regex StandaloneRepetitionRegex = new(
        @"^\s*(\(\s*(?:x\s*\d+|\d+\s*x?)\s*\)|\[\s*(?:x\s*\d+|\d+\s*x?)\s*\]|x\s*\d+|\d+\s*x|\d+(?=\s*[;,:\|/\\~^_*•●▪◦·…]*\s*$))\s*[;,:\|/\\~^_*•●▪◦·…]*\s*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex TrailingRepetitionRegex = new(
        @"^(.+?)(?:(?:\s*|[;,:\.\|/\\~^_*•●▪◦·…]+)(\(\s*(?:x\s*\d+|\d+\s*x?)\s*\)|\[\s*(?:x\s*\d+|\d+\s*x?)\s*\])|\s+(x\s*\d+|\d+\s*x|\d+))\s*[;,:\.\|/\\~^_*•●▪◦·…]*\s*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex LeadingNumberRegex = new(
        @"^\s*(?:[\(\[]?\d{1,3}\s*[\)\]\.:\-]+|\d{1,2}(?=\s+\p{L}))\s*",
        RegexOptions.Compiled);

    private static readonly Regex LeadingSymbolsRegex = new(
        @"^\s*[;,:.\|/~^_*•●▪◦·…¤¦§¶†‡\\]+\s*",
        RegexOptions.Compiled);

    // Removes stray symbols anywhere in a line while preserving '-', '\'', '’', '(', ')', '?', '!', letters, combining marks, and ZWNJ/ZWJ.
    private static readonly Regex StraySymbolsRegex = new(
        @"[;|~^_*•●▪◦·…¤¦§¶†‡\\]+",
        RegexOptions.Compiled);

    private static readonly Regex TrailingPunctuationRegex = new(
        @"[;,:\.\|/\\~^_*•●▪◦·…]+$",
        RegexOptions.Compiled);

    private static readonly Regex MultiSpaceRegex = new(
        @"[ \t]{2,}",
        RegexOptions.Compiled);

    public static string CleanText(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        string[] rawLines = normalized.Split('\n');
        var cleanedLines = new List<string>(rawLines.Length);

        foreach (string rawLine in rawLines)
        {
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                cleanedLines.Add(string.Empty);
                continue;
            }

            string cleaned = CleanLine(rawLine);
            if (!string.IsNullOrEmpty(cleaned))
            {
                cleanedLines.Add(cleaned);
            }
        }

        // Trim leading/trailing empty lines introduced by stripped symbol-only lines
        while (cleanedLines.Count > 0 && string.IsNullOrEmpty(cleanedLines[0]))
            cleanedLines.RemoveAt(0);
        while (cleanedLines.Count > 0 && string.IsNullOrEmpty(cleanedLines[^1]))
            cleanedLines.RemoveAt(cleanedLines.Count - 1);

        return string.Join("\n", cleanedLines);
    }

    public static string CleanLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return string.Empty;

        var standaloneMatch = StandaloneRepetitionRegex.Match(line);
        if (standaloneMatch.Success)
        {
            return MultiSpaceRegex.Replace(standaloneMatch.Groups[1].Value.Trim(), " ");
        }

        string body = line;
        string repetition = string.Empty;

        var repMatch = TrailingRepetitionRegex.Match(line);
        if (repMatch.Success)
        {
            body = repMatch.Groups[1].Value;
            repetition = repMatch.Groups[2].Success
                ? repMatch.Groups[2].Value.Trim()
                : repMatch.Groups[3].Value.Trim();
        }

        // Strip leading verse numbers and leading symbols (e.g., "1. • Lyric" -> "Lyric")
        for (int i = 0; i < 3; i++)
        {
            string before = body;
            body = LeadingNumberRegex.Replace(body, string.Empty);
            body = LeadingSymbolsRegex.Replace(body, string.Empty);
            if (body == before)
                break;
        }

        body = StraySymbolsRegex.Replace(body, " ");
        body = MultiSpaceRegex.Replace(body, " ").Trim();
        body = TrailingPunctuationRegex.Replace(body, string.Empty).Trim();

        if (string.IsNullOrEmpty(body))
            return repetition;

        return string.IsNullOrEmpty(repetition)
            ? body
            : $"{body} {repetition}";
    }
}

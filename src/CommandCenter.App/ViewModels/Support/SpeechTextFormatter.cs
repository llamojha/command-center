using System.Text.RegularExpressions;

namespace CommandCenter.App.ViewModels.Support;

internal static partial class SpeechTextFormatter
{
    public static string ToSpeechText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var normalized = text
            .Replace("\r\n", "\n")
            .Replace('\r', '\n');

        normalized = CodeFenceRegex().Replace(normalized, " code block ");
        normalized = InlineCodeRegex().Replace(normalized, "$1");
        normalized = MarkdownLinkRegex().Replace(normalized, "$1");
        normalized = HeaderRegex().Replace(normalized, string.Empty);
        normalized = EmphasisRegex().Replace(normalized, "$1");
        normalized = ListMarkerRegex().Replace(normalized, string.Empty);
        normalized = BlockQuoteRegex().Replace(normalized, string.Empty);
        normalized = WhitespaceRegex().Replace(normalized, " ");

        return normalized.Trim();
    }

    [GeneratedRegex("```[\\s\\S]*?```", RegexOptions.Compiled)]
    private static partial Regex CodeFenceRegex();

    [GeneratedRegex("`([^`]+)`", RegexOptions.Compiled)]
    private static partial Regex InlineCodeRegex();

    [GeneratedRegex("\\[([^\\]]+)\\]\\(([^)]+)\\)", RegexOptions.Compiled)]
    private static partial Regex MarkdownLinkRegex();

    [GeneratedRegex("(?m)^#{1,6}\\s*", RegexOptions.Compiled)]
    private static partial Regex HeaderRegex();

    [GeneratedRegex("(\\*\\*|__|\\*|_)(.*?)\\1", RegexOptions.Compiled)]
    private static partial Regex EmphasisRegex();

    [GeneratedRegex("(?m)^\\s*([-*+]\\s+|\\d+\\.\\s+)", RegexOptions.Compiled)]
    private static partial Regex ListMarkerRegex();

    [GeneratedRegex("(?m)^>\\s?", RegexOptions.Compiled)]
    private static partial Regex BlockQuoteRegex();

    [GeneratedRegex("\\s+", RegexOptions.Compiled)]
    private static partial Regex WhitespaceRegex();
}

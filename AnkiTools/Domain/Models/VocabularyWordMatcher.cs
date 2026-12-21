namespace AnkiTools.Domain.Models;

using System.Text.RegularExpressions;

public static class VocabularyWordMatcher
{
    public static Regex CreatePattern(string word)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(word);
        return new Regex($@"(?<![\p{{L}}\p{{M}}\p{{N}}]){Regex.Escape(word)}(?![\p{{L}}\p{{M}}\p{{N}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}

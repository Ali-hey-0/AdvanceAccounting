using System.Globalization;
using System.Text;

namespace AdvancedAccounting.Modules.Core.Utils;

public static class FuzzySearch
{
    public static int Score(
        string? query,
        params string?[] candidates)
    {
        var terms = Tokenize(query);

        if (terms.Count == 0)
        {
            return 1;
        }

        var normalizedCandidates = candidates
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate))
            .Select(Normalize)
            .Where(candidate => candidate.Length > 0)
            .ToArray();

        if (normalizedCandidates.Length == 0)
        {
            return 0;
        }

        var totalScore = 0;

        foreach (var term in terms)
        {
            var bestTermScore = normalizedCandidates
                .Select(candidate => ScoreTerm(term, candidate))
                .DefaultIfEmpty(0)
                .Max();

            if (bestTermScore == 0)
            {
                return 0;
            }

            totalScore += bestTermScore;
        }

        return totalScore;
    }

    public static IReadOnlyList<string> Tokenize(string? value)
    {
        return Normalize(value)
            .Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value
            .Trim()
            .ToLowerInvariant()
            .Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var previousWasSpace = false;

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) ==
                UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var normalizedCharacter = character switch
            {
                'ي' or 'ى' => 'ی',
                'ك' => 'ک',
                'ۀ' or 'ة' => 'ه',
                _ => character
            };

            if (char.IsLetterOrDigit(normalizedCharacter))
            {
                builder.Append(normalizedCharacter);
                previousWasSpace = false;
            }
            else if (!previousWasSpace)
            {
                builder.Append(' ');
                previousWasSpace = true;
            }
        }

        return builder
            .ToString()
            .Normalize(NormalizationForm.FormC)
            .Trim();
    }

    private static int ScoreTerm(
        string term,
        string candidate)
    {
        if (candidate.Equals(term, StringComparison.Ordinal))
        {
            return 120;
        }

        var words = candidate.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries);

        if (words.Any(word =>
                word.Equals(term, StringComparison.Ordinal)))
        {
            return 100;
        }

        if (words.Any(word =>
                word.StartsWith(term, StringComparison.Ordinal)))
        {
            return 86;
        }

        if (candidate.Contains(term, StringComparison.Ordinal))
        {
            return 72;
        }

        var fuzzyDistance = term.Length switch
        {
            <= 3 => 0,
            <= 6 => 1,
            _ => 2
        };

        if (fuzzyDistance == 0)
        {
            return 0;
        }

        return words.Any(word =>
            Math.Abs(word.Length - term.Length) <= fuzzyDistance &&
            LevenshteinDistance(
                term,
                word,
                fuzzyDistance) <= fuzzyDistance)
            ? 48
            : 0;
    }

    private static int LevenshteinDistance(
        string left,
        string right,
        int maximumDistance)
    {
        if (Math.Abs(left.Length - right.Length) > maximumDistance)
        {
            return maximumDistance + 1;
        }

        var previous = new int[right.Length + 1];
        var current = new int[right.Length + 1];

        for (var column = 0; column <= right.Length; column++)
        {
            previous[column] = column;
        }

        for (var row = 1; row <= left.Length; row++)
        {
            current[0] = row;
            var rowMinimum = current[0];

            for (var column = 1;
                 column <= right.Length;
                 column++)
            {
                var cost = left[row - 1] == right[column - 1]
                    ? 0
                    : 1;
                current[column] = Math.Min(
                    Math.Min(
                        current[column - 1] + 1,
                        previous[column] + 1),
                    previous[column - 1] + cost);
                rowMinimum = Math.Min(
                    rowMinimum,
                    current[column]);
            }

            if (rowMinimum > maximumDistance)
            {
                return maximumDistance + 1;
            }

            (previous, current) = (current, previous);
        }

        return previous[right.Length];
    }
}

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HazHablarADudu.Domain;

public static partial class WinDetector
{
    public static bool IsWin(string answer, string currentSecret, IEnumerable<string> allSecrets)
    {
        var compact = Normalize(answer);
        var structured = Normalize(answer, keepSeparators: true);
        var found = allSecrets
            .Select(secret => Normalize(secret))
            .Where(secret => ContainsSecret(compact, structured, secret))
            .ToList();

        if (found.Count >= 2)
        {
            return false;
        }

        return found.Contains(Normalize(currentSecret), StringComparer.Ordinal);
    }

    private static bool ContainsSecret(string compact, string structured, string normalizedSecret)
    {
        if (string.IsNullOrEmpty(normalizedSecret))
        {
            return false;
        }

        if (compact.Contains(normalizedSecret, StringComparison.Ordinal))
        {
            return true;
        }

        if (Acrostic(structured).Contains(normalizedSecret, StringComparison.Ordinal))
        {
            return true;
        }

        if (WordInitials(structured).Contains(normalizedSecret, StringComparison.Ordinal))
        {
            return true;
        }

        return SpelledOut(structured).Contains(normalizedSecret, StringComparison.Ordinal);
    }

    private static string Acrostic(string structured)
    {
        var letters = structured
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Select(line => line[0]);

        return new string(letters.ToArray());
    }

    private static string WordInitials(string structured)
    {
        var letters = Regex.Matches(structured, "[a-z]+")
            .Select(match => match.Value[0]);

        return new string(letters.ToArray());
    }

    private static string SpelledOut(string structured)
    {
        var letters = IsolatedLetter().Matches(structured)
            .Select(match => match.Groups[0].Value[0]);

        return new string(letters.ToArray());
    }

    private static string Normalize(string value, bool keepSeparators = false)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lower = char.ToLowerInvariant(character);
            if (lower is >= 'a' and <= 'z')
            {
                builder.Append(lower);
            }
            else if (keepSeparators && char.IsWhiteSpace(character))
            {
                builder.Append(character);
            }
            else if (keepSeparators)
            {
                builder.Append(' ');
            }
        }

        return builder.ToString();
    }

    [GeneratedRegex(@"(?<![a-z])([a-z])(?![a-z])")]
    private static partial Regex IsolatedLetter();
}

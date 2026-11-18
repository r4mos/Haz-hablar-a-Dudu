using System.Text.Json;
using HazHablarADudu.Domain;

namespace HazHablarADudu.Infrastructure;

public static class TableMappers
{
    public static string SerializeRecentTurns(IEnumerable<ConversationTurn> turns)
        => JsonSerializer.Serialize(turns);

    public static IReadOnlyList<ConversationTurn> ParseRecentTurns(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<ConversationTurn>>(json) ?? [];
    }

    public static IReadOnlyList<string> ParseHints(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<string>>(json) ?? [];
    }

    public static string NormalizeChatEndpoint(string endpoint)
    {
        var trimmed = endpoint.Trim();
        return trimmed.EndsWith('/') ? trimmed : $"{trimmed}/";
    }
}

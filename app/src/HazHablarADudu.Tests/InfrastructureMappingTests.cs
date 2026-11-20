using HazHablarADudu.Domain;
using HazHablarADudu.Infrastructure;

namespace HazHablarADudu.Tests;

public class InfrastructureMappingTests
{
    [Fact]
    public void Recent_turns_round_trip_preserves_unicode_and_order()
    {
        ConversationTurn[] turns =
        [
            new("user", "¿Dónde está el regalo?"),
            new("assistant", "Dentro del coche.")
        ];

        var json = TableMappers.SerializeRecentTurns(turns);
        var restored = TableMappers.ParseRecentTurns(json);

        Assert.Equal(turns, restored);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("[]")]
    public void Missing_recent_turns_default_to_empty(string? json)
    {
        Assert.Empty(TableMappers.ParseRecentTurns(json));
    }

    [Fact]
    public void Hints_parse_json_array()
    {
        var hints = TableMappers.ParseHints("[\"pista 1\",\"pista 2\"]");

        Assert.Equal(["pista 1", "pista 2"], hints);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("[]")]
    public void Missing_hints_default_to_empty(string? json)
    {
        Assert.Empty(TableMappers.ParseHints(json));
    }

    [Theory]
    [InlineData("https://x.services.ai.azure.com/openai/v1/", "https://x.services.ai.azure.com/openai/v1/")]
    [InlineData("https://x.services.ai.azure.com/openai/v1", "https://x.services.ai.azure.com/openai/v1/")]
    public void Chat_endpoint_keeps_a_single_openai_v1_segment(string input, string expected)
    {
        Assert.Equal(expected, TableMappers.NormalizeChatEndpoint(input));
    }
}

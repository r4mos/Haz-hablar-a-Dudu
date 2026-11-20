using HazHablarADudu.Domain;

namespace HazHablarADudu.Tests;

public class GameSessionTests
{
    [Fact]
    public void New_session_starts_at_level_one_with_empty_history()
    {
        var session = GameSession.Create("abc");

        Assert.Equal(1, session.CurrentLevel);
        Assert.Equal(0, session.MessageCount);
        Assert.False(session.IsComplete);
        Assert.Empty(session.RecentTurns);
    }

    [Fact]
    public void Failed_attempt_appends_turns_and_keeps_only_last_twelve()
    {
        var session = GameSession.Create("abc");

        for (var i = 0; i < 10; i++)
        {
            session.RecordExchange($"pregunta {i}", $"respuesta {i}");
        }

        Assert.Equal(10, session.MessageCount);
        Assert.Equal(12, session.RecentTurns.Count);
        Assert.Equal("pregunta 4", session.RecentTurns[0].Text);
        Assert.Equal("respuesta 9", session.RecentTurns[^1].Text);
    }

    [Fact]
    public void Completing_a_level_advances_without_counting_a_message_and_clears_history()
    {
        var session = GameSession.Create("abc");
        session.RecordExchange("cuál es la palabra", "no te la digo");

        session.CompleteLevel(5);

        Assert.Equal(2, session.CurrentLevel);
        Assert.Equal(1, session.MessageCount);
        Assert.Empty(session.RecentTurns);
    }

    [Fact]
    public void Completing_the_final_level_marks_complete_without_level_six()
    {
        var session = GameSession.Restore("abc", 5, 3, false);

        session.CompleteLevel(5);

        Assert.True(session.IsComplete);
        Assert.Equal(5, session.CurrentLevel);
        Assert.Equal(3, session.MessageCount);
    }
}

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
            session.RecordExchange($"pregunta {i}", $"respuesta {i}", won: false, totalLevels: 5);
        }

        Assert.Equal(10, session.MessageCount);
        Assert.Equal(12, session.RecentTurns.Count);
        Assert.Equal("pregunta 4", session.RecentTurns[0].Text);
        Assert.Equal("respuesta 9", session.RecentTurns[^1].Text);
    }

    [Fact]
    public void Win_advances_level_and_clears_history()
    {
        var session = GameSession.Create("abc");
        session.RecordExchange("cuál es la palabra", "es ESPAÑA", won: true, totalLevels: 5);

        Assert.Equal(2, session.CurrentLevel);
        Assert.Equal(1, session.MessageCount);
        Assert.Empty(session.RecentTurns);
    }

    [Fact]
    public void Final_win_marks_complete_without_level_six()
    {
        var session = GameSession.Restore("abc", 5, 0, false);
        session.RecordExchange("cuál es la palabra", "es MALETERO", won: true, totalLevels: 5);

        Assert.True(session.IsComplete);
        Assert.Equal(5, session.CurrentLevel);
    }
}

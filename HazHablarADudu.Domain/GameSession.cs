namespace HazHablarADudu.Domain;

public sealed class GameSession
{
    private List<ConversationTurn> _recentTurns = [];

    private GameSession(string id, int currentLevel, int messageCount, bool isComplete)
    {
        Id = id;
        CurrentLevel = currentLevel;
        MessageCount = messageCount;
        IsComplete = isComplete;
    }

    public string Id { get; }

    public int CurrentLevel { get; private set; }

    public int MessageCount { get; private set; }

    public bool IsComplete { get; private set; }

    public IReadOnlyList<ConversationTurn> RecentTurns => _recentTurns;

    public static GameSession Create(string id) => new(id, 1, 0, false);

    public static GameSession Restore(
        string id,
        int currentLevel,
        int messageCount,
        bool isComplete,
        IEnumerable<ConversationTurn>? recentTurns = null)
    {
        var session = new GameSession(id, currentLevel, messageCount, isComplete);
        session._recentTurns = recentTurns?.Take(GameRules.MaxRecentTurns).ToList() ?? [];
        return session;
    }

    public void RecordExchange(string userMessage, string assistantReply, bool won, int totalLevels)
    {
        MessageCount++;

        if (won)
        {
            if (CurrentLevel >= totalLevels)
            {
                IsComplete = true;
            }
            else
            {
                CurrentLevel++;
            }

            _recentTurns = [];
            return;
        }

        _recentTurns.Add(new ConversationTurn("user", userMessage));
        _recentTurns.Add(new ConversationTurn("assistant", assistantReply));

        if (_recentTurns.Count > GameRules.MaxRecentTurns)
        {
            _recentTurns = _recentTurns.TakeLast(GameRules.MaxRecentTurns).ToList();
        }
    }
}

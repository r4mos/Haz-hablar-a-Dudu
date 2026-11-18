using HazHablarADudu.Domain;

namespace HazHablarADudu.App.Ports;

public sealed record SessionRecord(GameSession Session, string ETag);

public sealed record SessionView(
    int Level,
    string Title,
    string Story,
    IReadOnlyList<string> Hints,
    int MessageCount,
    bool IsComplete);

public sealed record ChatResult(
    string Reply,
    bool Won,
    int Level,
    bool IsComplete,
    int MessageCount);

public interface ISessionStore
{
    Task<SessionRecord?> GetAsync(string sessionId, CancellationToken cancellationToken = default);

    Task SaveAsync(SessionRecord record, CancellationToken cancellationToken = default);
}

public interface IChallengeStore
{
    Task<Challenge?> GetAsync(int level, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetAllSecretsAsync(CancellationToken cancellationToken = default);
}

public interface ILanguageModel
{
    Task<string> CompleteAsync(
        string systemPrompt,
        IReadOnlyList<ConversationTurn> history,
        string userMessage,
        CancellationToken cancellationToken = default);
}

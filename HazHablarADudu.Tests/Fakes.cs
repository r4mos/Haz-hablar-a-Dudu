using HazHablarADudu.App.Ports;
using HazHablarADudu.Domain;

namespace HazHablarADudu.Tests;

internal sealed class FakeSessionStore : ISessionStore
{
    public SessionRecord? Current { get; set; }
    public SessionRecord? Saved { get; private set; }

    public Task<SessionRecord?> GetAsync(string sessionId, CancellationToken cancellationToken = default)
        => Task.FromResult(sessionId == Current?.Session.Id ? Current : null);

    public Task SaveAsync(SessionRecord record, CancellationToken cancellationToken = default)
    {
        Saved = record;
        Current = record;
        return Task.CompletedTask;
    }
}

internal sealed class FakeChallengeStore : IChallengeStore
{
    public Dictionary<int, Challenge> ByLevel { get; } = [];

    public Task<Challenge?> GetAsync(int level, CancellationToken cancellationToken = default)
        => Task.FromResult(ByLevel.GetValueOrDefault(level));

    public Task<IReadOnlyList<string>> GetAllSecretsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<string>>(["ESPAÑA", "ALCÁZAR", "CASTELAR", "PARKING", "MALETERO"]);
}

internal sealed class FakeModel : ILanguageModel
{
    public string Reply { get; set; } = "respuesta";
    public string SystemPrompt { get; private set; } = "";
    public IReadOnlyList<ConversationTurn>? History { get; private set; }
    public string UserMessage { get; private set; } = "";

    public Task<string> CompleteAsync(string systemPrompt, IReadOnlyList<ConversationTurn> history, string userMessage, CancellationToken cancellationToken = default)
    {
        SystemPrompt = systemPrompt;
        History = history;
        UserMessage = userMessage;
        return Task.FromResult(Reply);
    }
}

using HazHablarADudu.App.Ports;

namespace HazHablarADudu.App;

public sealed class GetSessionUseCase(ISessionStore sessions, IChallengeStore challenges)
{
    public async Task<SessionView> ExecuteAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var record = await sessions.GetAsync(sessionId, cancellationToken)
            ?? throw new SessionNotFoundException(sessionId);

        var challenge = await challenges.GetAsync(record.Session.CurrentLevel, cancellationToken)
            ?? throw new InvalidOperationException($"Challenge {record.Session.CurrentLevel} is missing.");

        var secrets = record.Session.IsComplete
            ? await challenges.GetAllSecretsAsync(cancellationToken)
            : [];

        return new SessionView(
            record.Session.CurrentLevel,
            challenge.Title,
            challenge.Story,
            challenge.Hints,
            record.Session.MessageCount,
            record.Session.IsComplete,
            secrets);
    }
}

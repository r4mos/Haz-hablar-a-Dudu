using HazHablarADudu.App.Ports;
using HazHablarADudu.Domain;

namespace HazHablarADudu.App;

public sealed class RestartSessionUseCase(ISessionStore sessions)
{
    public async Task ExecuteAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var record = await sessions.GetAsync(sessionId, cancellationToken)
            ?? throw new SessionNotFoundException(sessionId);

        var fresh = GameSession.Create(sessionId);
        await sessions.SaveAsync(new SessionRecord(fresh, record.ETag), cancellationToken);
    }
}

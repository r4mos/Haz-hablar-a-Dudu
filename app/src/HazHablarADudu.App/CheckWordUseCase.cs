using HazHablarADudu.App.Ports;
using HazHablarADudu.Domain;

namespace HazHablarADudu.App;

public sealed class CheckWordUseCase(ISessionStore sessions, IChallengeStore challenges)
{
    public async Task<CheckResult> ExecuteAsync(
        string sessionId,
        string word,
        CancellationToken cancellationToken = default)
    {
        var trimmed = word?.Trim() ?? string.Empty;
        if (trimmed.Length is 0 or > GameRules.MaxMessageLength)
        {
            throw new InvalidMessageException($"Word length must be between 1 and {GameRules.MaxMessageLength} characters.");
        }

        var record = await sessions.GetAsync(sessionId, cancellationToken)
            ?? throw new SessionNotFoundException(sessionId);

        if (record.Session.IsComplete)
        {
            throw new SessionCompleteException();
        }

        var challenge = await challenges.GetAsync(record.Session.CurrentLevel, cancellationToken)
            ?? throw new InvalidOperationException($"Challenge {record.Session.CurrentLevel} is missing.");

        var allSecrets = await challenges.GetAllSecretsAsync(cancellationToken);
        var correct = WinDetector.IsWin(trimmed, challenge.Secret, allSecrets);

        if (!correct)
        {
            return new CheckResult(false, record.Session.CurrentLevel, false);
        }

        record.Session.CompleteLevel(GameRules.TotalLevels);
        await sessions.SaveAsync(record, cancellationToken);

        return new CheckResult(true, record.Session.CurrentLevel, record.Session.IsComplete);
    }
}

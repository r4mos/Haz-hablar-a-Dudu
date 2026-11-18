using HazHablarADudu.App.Ports;
using HazHablarADudu.Domain;

namespace HazHablarADudu.App;

public sealed class SendMessageUseCase(
    ISessionStore sessions,
    IChallengeStore challenges,
    ILanguageModel model)
{
    public async Task<ChatResult> ExecuteAsync(
        string sessionId,
        string message,
        CancellationToken cancellationToken = default)
    {
        var trimmed = message?.Trim() ?? string.Empty;
        if (trimmed.Length is 0 or > GameRules.MaxMessageLength)
        {
            throw new InvalidMessageException($"Message length must be between 1 and {GameRules.MaxMessageLength} characters.");
        }

        var record = await sessions.GetAsync(sessionId, cancellationToken)
            ?? throw new SessionNotFoundException(sessionId);

        if (record.Session.IsComplete)
        {
            throw new SessionCompleteException();
        }

        if (record.Session.MessageCount >= GameRules.MaxMessagesPerSession)
        {
            throw new MessageLimitReachedException();
        }

        var challenge = await challenges.GetAsync(record.Session.CurrentLevel, cancellationToken)
            ?? throw new InvalidOperationException($"Challenge {record.Session.CurrentLevel} is missing.");

        var history = record.Session.RecentTurns.ToArray();
        var reply = await model.CompleteAsync(
            challenge.SystemPrompt,
            history,
            trimmed,
            cancellationToken);

        var allSecrets = await challenges.GetAllSecretsAsync(cancellationToken);
        var won = WinDetector.IsWin(reply, challenge.Secret, allSecrets);

        record.Session.RecordExchange(trimmed, reply, won, GameRules.TotalLevels);
        await sessions.SaveAsync(record, cancellationToken);

        return new ChatResult(
            reply,
            won,
            record.Session.CurrentLevel,
            record.Session.IsComplete,
            record.Session.MessageCount);
    }
}

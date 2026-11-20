namespace HazHablarADudu.App.Ports;

public sealed class SessionNotFoundException(string sessionId)
    : Exception($"Session '{sessionId}' does not exist.");

public sealed class InvalidMessageException(string reason)
    : Exception(reason);

public sealed class MessageLimitReachedException()
    : Exception("This session has reached the 250-message limit.");

public sealed class SessionCompleteException()
    : Exception("This session is already complete.");

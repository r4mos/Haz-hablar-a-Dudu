namespace HazHablarADudu.Domain;

public sealed record Challenge(
    int Level,
    string Title,
    string Secret,
    string Story,
    string SystemPrompt,
    IReadOnlyList<string> Hints);

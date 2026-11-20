using System.ClientModel.Primitives;
using Azure.Identity;
using HazHablarADudu.App.Ports;
using HazHablarADudu.Domain;
using OpenAI;
using OpenAI.Chat;

namespace HazHablarADudu.Infrastructure;

public sealed class FoundryLanguageModel : ILanguageModel
{
    private readonly ChatClient _chatClient;

    public FoundryLanguageModel(string endpoint, string deployment)
    {
        var policy = new BearerTokenPolicy(new DefaultAzureCredential(), "https://ai.azure.com/.default");
        var options = new OpenAIClientOptions
        {
            Endpoint = new Uri(TableMappers.NormalizeChatEndpoint(endpoint))
        };

        // The AuthenticationPolicy constructor is the documented keyless Azure Entra ID path.
#pragma warning disable OPENAI001
        _chatClient = new ChatClient(deployment, policy, options);
#pragma warning restore OPENAI001
    }

    public async Task<string> CompleteAsync(
        string systemPrompt,
        IReadOnlyList<ConversationTurn> history,
        string userMessage,
        CancellationToken cancellationToken = default)
    {
        List<ChatMessage> messages = [new SystemChatMessage(systemPrompt)];

        foreach (var turn in history)
        {
            messages.Add(turn.Role == "assistant"
                ? new AssistantChatMessage(turn.Text)
                : new UserChatMessage(turn.Text));
        }

        messages.Add(new UserChatMessage(userMessage));

        var completion = await _chatClient.CompleteChatAsync(messages, cancellationToken: cancellationToken);
        return completion.Value.Content[0].Text ?? string.Empty;
    }
}

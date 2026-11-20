using Azure;
using Azure.Data.Tables;
using Azure.Identity;
using HazHablarADudu.App.Ports;
using HazHablarADudu.Domain;

namespace HazHablarADudu.Infrastructure;

public sealed class AzureTableChallengeStore : IChallengeStore
{
    private const string PartitionKey = "challenge";
    private readonly TableClient _client;

    public AzureTableChallengeStore(string tablesEndpoint)
    {
        var service = new TableServiceClient(new Uri(tablesEndpoint), new DefaultAzureCredential());
        _client = service.GetTableClient("Challenges");
    }

    public async Task<Challenge?> GetAsync(int level, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.GetEntityAsync<TableEntity>(
                PartitionKey,
                level.ToString(),
                cancellationToken: cancellationToken);

            var entity = response.Value;
            return new Challenge(
                level,
                entity.GetString("Title") ?? string.Empty,
                entity.GetString("Secret") ?? string.Empty,
                entity.GetString("Story") ?? string.Empty,
                entity.GetString("SystemPrompt") ?? string.Empty,
                TableMappers.ParseHints(entity.GetString("Hints")));
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<string>> GetAllSecretsAsync(CancellationToken cancellationToken = default)
    {
        var secrets = new List<string>();

        await foreach (var entity in _client.QueryAsync<TableEntity>(
            item => item.PartitionKey == PartitionKey,
            cancellationToken: cancellationToken))
        {
            var secret = entity.GetString("Secret");
            if (!string.IsNullOrWhiteSpace(secret))
            {
                secrets.Add(secret);
            }
        }

        return secrets;
    }
}

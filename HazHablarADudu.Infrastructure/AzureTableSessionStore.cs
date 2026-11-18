using Azure;
using Azure.Data.Tables;
using Azure.Identity;
using HazHablarADudu.App.Ports;
using HazHablarADudu.Domain;

namespace HazHablarADudu.Infrastructure;

public sealed class AzureTableSessionStore : ISessionStore
{
    private const string PartitionKey = "session";
    private readonly TableClient _client;

    public AzureTableSessionStore(string tablesEndpoint)
    {
        var service = new TableServiceClient(new Uri(tablesEndpoint), new DefaultAzureCredential());
        _client = service.GetTableClient("Sessions");
    }

    public async Task<SessionRecord?> GetAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.GetEntityAsync<TableEntity>(
                PartitionKey,
                sessionId,
                cancellationToken: cancellationToken);

            var entity = response.Value;
            var session = GameSession.Restore(
                sessionId,
                entity.GetInt32("CurrentLevel") ?? 1,
                entity.GetInt32("MessageCount") ?? 0,
                entity.GetBoolean("IsComplete") ?? false,
                TableMappers.ParseRecentTurns(entity.GetString("RecentTurns")));

            return new SessionRecord(session, entity.ETag.ToString());
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public async Task SaveAsync(SessionRecord record, CancellationToken cancellationToken = default)
    {
        var entity = new TableEntity(PartitionKey, record.Session.Id)
        {
            ["CurrentLevel"] = record.Session.CurrentLevel,
            ["MessageCount"] = record.Session.MessageCount,
            ["IsComplete"] = record.Session.IsComplete,
            ["RecentTurns"] = TableMappers.SerializeRecentTurns(record.Session.RecentTurns)
        };

        await _client.UpdateEntityAsync(
            entity,
            new ETag(record.ETag),
            TableUpdateMode.Replace,
            cancellationToken);
    }
}

using HazHablarADudu.App;
using HazHablarADudu.App.Ports;
using HazHablarADudu.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var tablesEndpoint = Required(builder.Configuration, "TABLES_ENDPOINT");
var aiEndpoint = Required(builder.Configuration, "AI_ENDPOINT");
var aiDeployment = Required(builder.Configuration, "AI_DEPLOYMENT");

builder.Services.AddSingleton<ISessionStore>(_ => new AzureTableSessionStore(tablesEndpoint));
builder.Services.AddSingleton<IChallengeStore>(_ => new AzureTableChallengeStore(tablesEndpoint));
builder.Services.AddSingleton<ILanguageModel>(_ => new FoundryLanguageModel(aiEndpoint, aiDeployment));
builder.Services.AddScoped<GetSessionUseCase>();
builder.Services.AddScoped<SendMessageUseCase>();
builder.Services.AddScoped<CheckWordUseCase>();
builder.Services.AddScoped<RestartSessionUseCase>();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", async (IChallengeStore challenges, ILogger<Program> logger) =>
{
    try
    {
        var probe = await challenges.GetAsync(1);
        return probe is null
            ? Results.Json(new { status = "degraded", tables = "missing-challenge" }, statusCode: 503)
            : Results.Ok(new { status = "ok", tables = "ok" });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Health check could not read the Challenges table.");
        return Results.Json(new { status = "degraded", tables = "unavailable" }, statusCode: 503);
    }
});

app.MapGet("/api/sessions/{id}", async (
    string id,
    GetSessionUseCase useCase,
    ILogger<Program> logger) =>
{
    if (!Guid.TryParse(id, out _))
    {
        return Results.NotFound();
    }

    try
    {
        return Results.Ok(await useCase.ExecuteAsync(id));
    }
    catch (SessionNotFoundException)
    {
        return Results.NotFound();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Could not load session {SessionId}.", id);
        return Results.StatusCode(500);
    }
});

app.MapPost("/api/sessions/{id}/messages", async (
    string id,
    SendMessageRequest request,
    SendMessageUseCase useCase,
    ILogger<Program> logger) =>
{
    if (!Guid.TryParse(id, out _))
    {
        return Results.NotFound();
    }

    try
    {
        return Results.Ok(await useCase.ExecuteAsync(id, request.Message));
    }
    catch (SessionNotFoundException)
    {
        return Results.NotFound();
    }
    catch (InvalidMessageException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (MessageLimitReachedException ex)
    {
        return Results.Json(new { error = ex.Message }, statusCode: 429);
    }
    catch (SessionCompleteException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Could not send a message in session {SessionId}.", id);
        return Results.StatusCode(500);
    }
});

app.MapPost("/api/sessions/{id}/check", async (
    string id,
    CheckWordRequest request,
    CheckWordUseCase useCase,
    ILogger<Program> logger) =>
{
    if (!Guid.TryParse(id, out _))
    {
        return Results.NotFound();
    }

    try
    {
        return Results.Ok(await useCase.ExecuteAsync(id, request.Word));
    }
    catch (SessionNotFoundException)
    {
        return Results.NotFound();
    }
    catch (InvalidMessageException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (SessionCompleteException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Could not check a word in session {SessionId}.", id);
        return Results.StatusCode(500);
    }
});

app.MapPost("/api/sessions/{id}/restart", async (
    string id,
    RestartSessionUseCase useCase,
    ILogger<Program> logger) =>
{
    if (!Guid.TryParse(id, out _))
    {
        return Results.NotFound();
    }

    try
    {
        await useCase.ExecuteAsync(id);
        return Results.Ok();
    }
    catch (SessionNotFoundException)
    {
        return Results.NotFound();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Could not restart session {SessionId}.", id);
        return Results.StatusCode(500);
    }
});

app.MapFallbackToFile("index.html");

app.Run();

static string Required(IConfiguration configuration, string name)
    => configuration[name] ?? throw new InvalidOperationException($"Missing required configuration: {name}");

public record SendMessageRequest(string Message);

public record CheckWordRequest(string Word);

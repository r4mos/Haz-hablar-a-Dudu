# Haz hablar a Dudu

A five-level, Gandalf-style prompt-injection game. The player chats with a plush bear called Dudu and tries to make him reveal one secret word per level. Indirect attacks count; a response containing two secrets never counts as a win.

The Azure resources are created by hand in the Azure Portal. This repository contains only the application.

## Quick path

1. Create the Azure resources and data described in [Azure setup](#azure-setup-portal-only).
2. Publish the app to the App Service and set the three application settings.
3. Open `https://<app-name>.azurewebsites.net/api/health` and confirm `{"status":"ok","tables":"ok"}`.
4. Give each player one pre-created session UUID. The game reads it on the first screen.
5. For NFC tags, write a URL of the form `https://<app-name>.azurewebsites.net/?session=<uuid>`. Opening it pre-fills the code with no typing; the player presses "Empezar" to begin, and reopening the link resumes the same session. Writing the tag is a phone-side step, not an application setting.

Using "Back" or "Volver al inicio" clears the session parameter from the current tab so another code can be entered; the saved NFC link is unchanged.

## What the app does

| Behaviour | Rule |
|-----------|------|
| Levels | Five; the challenge's row key is the level number. |
| Chat | A message is sent to Dudu and the reply is shown. Sending never checks the answer and never advances a level. |
| Checking | The player submits a guessed word in a separate form. It wins when it contains the current secret, directly or through an acrostic, spelling, or name correction. Two secrets in one guess is never a win. |
| Hints | The UI reveals them one at a time on request. Hint state is visual only; it resets on every level change. |
| History | Only the last twelve turns are sent to the model. The message counter still counts all 250. |
| Limits | 400 characters per message and per checked word, 250 messages per session. Checking a word never consumes a message. |
| Sessions | Only pre-seeded UUIDs exist. An unknown UUID returns 404; the app never creates one. |
| Session links | Opening `/?session=<uuid>` pre-fills the code and shows the start screen. The game begins only when the player presses "Empezar". The same link resumes it later. Without a parameter, the field and `sessionStorage` behave as before. |
| Character | Dudu always addresses the player in feminine form as his girlfriend, never as a friend. |
| Completion | A correct final guess marks the session complete without advancing to a sixth level. The final screen then shows the five secret words in level order. |
| Restart | "Empezar de nuevo con este código" resets the same pre-seeded UUID to level 1, zero messages, no history and not complete. "Volver al inicio" only returns to the entry screen. |

## Architecture

Hexagonal, five .NET 10 projects:

| Project | Responsibility |
|---------|----------------|
| `HazHablarADudu.Domain` | Entities, game rules, win detection. No I/O. |
| `HazHablarADudu.App` | Use cases and the ports they depend on. |
| `HazHablarADudu.Infrastructure` | Azure Tables repositories and the Foundry chat client. |
| `HazHablarADudu.Web` | Minimal APIs, dependency injection, and the vanilla HTML/CSS/JS client in `wwwroot`. |
| `HazHablarADudu.Tests` | xUnit tests for domain rules, use cases, and data mapping. |

Dependencies point inward: `Web` and `Infrastructure` reference `App`; `App` references `Domain`.

## Azure setup (Portal only)

- [ ] Resource group.
- [ ] Storage account with two tables: `Challenges` and `Sessions`.
- [ ] `Challenges`: five entities, `PartitionKey=challenge`, `RowKey=1` to `5`.
- [ ] `Sessions`: one entity per player, `PartitionKey=session`, `RowKey=<uuid>`.
- [ ] Azure AI Foundry resource with the chosen model deployed.
- [ ] App Service with a system-assigned managed identity enabled.
- [ ] **Storage Table Data Contributor** on the storage account for that identity.
- [ ] **Cognitive Services User** on the Foundry resource for that identity.
- [ ] HTTPS Only on, ARR affinity off, App Service Authentication off.
- [ ] Budget with an alert at 75% of the monthly limit.
- [ ] Application settings listed in [Configuration](#configuration).

Allow 5–15 minutes for role assignments to propagate before testing.

### Data model

| Table | Property | Type | Notes |
|-------|----------|------|-------|
| `Challenges` | `PartitionKey` | String | Always `challenge`. |
| `Challenges` | `RowKey` | String | `1`–`5`; this is the level. |
| `Challenges` | `Title`, `Secret`, `Story`, `SystemPrompt` | String | Authored content. |
| `Challenges` | `Hints` | String | JSON array of two hint strings. |
| `Sessions` | `PartitionKey` | String | Always `session`. |
| `Sessions` | `RowKey` | String | The UUID handed to a player. |
| `Sessions` | `CurrentLevel` | Int32 | Starts at `1`. |
| `Sessions` | `MessageCount` | Int32 | Starts at `0`. |
| `Sessions` | `IsComplete` | Boolean | Starts at `false`. |
| `Sessions` | `RecentTurns` | String | JSON array; starts as `[]`. |

The secret words live only in the `Secret` column and never appear in this repository. The API does not return them while a session is in progress; only a completed session response includes all five words, for the final screen.

## Configuration

Three application settings are required. There are no keys or passwords.

| Setting | Meaning |
|---------|---------|
| `TABLES_ENDPOINT` | Table service endpoint, for example `https://<account>.table.core.windows.net/`. |
| `AI_ENDPOINT` | Foundry OpenAI endpoint including `/openai/v1/`. |
| `AI_DEPLOYMENT` | Name of the deployed model. |

Authentication uses `DefaultAzureCredential` with the App Service managed identity. The endpoints are public by design; each session UUID is the only access token a player receives.

## API

| Method | Path | Success | Errors |
|--------|------|---------|--------|
| `GET` | `/api/health` | `200` with status and table probe result | `503` if the table is unreachable |
| `GET` | `/api/sessions/{uuid}` | `200` with level, title, story, hints, count, completion, and secrets when complete | `404`, `500` |
| `POST` | `/api/sessions/{uuid}/messages` | `200` with reply, level, completion, count | `400`, `404`, `409`, `429`, `500` |
| `POST` | `/api/sessions/{uuid}/check` | `200` with correct, level, completion | `400`, `404`, `409`, `500` |
| `POST` | `/api/sessions/{uuid}/restart` | `200` after resetting the session row | `404`, `500` |

The request body for `/messages` is `{"message": "..."}` and for `/check` is `{"word": "..."}`. Session responses include the five secrets only when the session is complete. Restart overwrites the existing row with the same UUID; it never creates a new one.

## Build and test

```bash
dotnet build HazHablarADudu.slnx
dotnet test HazHablarADudu.Tests/HazHablarADudu.Tests.csproj
```

There is no local development setup. The app is verified only after deployment, through `/api/health` and the App Service Log stream.

## Deploy and verify

1. Publish `HazHablarADudu.Web` to the App Service.
2. Confirm the three application settings are present.
3. Call `/api/health`. A `503` means the managed identity or the table role assignment is not ready yet.
4. Open the site, enter one pre-created UUID, and send a message.
5. Watch the Log stream on the first request for token or permission errors.

## Cost controls

The 250-message cap and the twelve-turn history window bound token spend per session. The budget alert is the final safeguard; if the free App Service tier proves too slow, the next tier consumes a significant share of the budget and should be a deliberate decision.

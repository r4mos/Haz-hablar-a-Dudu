# Haz hablar a Dudu

Five-level, Gandalf-style prompt-injection game. The player chats with Dudu, a plush bear, and tries to make him reveal one secret word per level. Indirect attacks count; a guess containing two secrets never wins. Azure resources are created manually in the Portal; this repository holds only the application.

Generated with AI using OpenCode, the Big Pickle model, and gentle-ai.

## Quick path

1. Create the Azure resources and seed the tables ([infrastructure guide](docs/02-infraestructura.md)).
2. Publish `HazHablarADudu.Web` and set the three application settings below.
3. Open `/api/health` and expect `{"status":"ok","tables":"ok"}`.
4. Give each player one pre-created session UUID. For NFC, write `https://<app-name>.azurewebsites.net/?session=<uuid>`: the field is pre-filled and play starts only when the player presses "Empezar". Reopening the link resumes the session.

## Rules

| Rule | Behaviour |
|------|-----------|
| Win | Manual check in a separate form. Sending a message never wins or advances. |
| Accepted | Direct match (accents and case ignored), acrostic, word initials, or spelling out the word. Two secrets in one guess never wins. |
| Levels | Five; the challenge row key is the level. |
| Hints | Revealed one at a time on request; visual only, reset on level change. |
| Limits | 400 characters per message or guess, 250 messages per session. Checks do not consume messages. |
| Sessions | Only pre-seeded UUIDs exist; unknown ones return 404. |
| Character | Dudu always addresses the player in feminine form as his girlfriend. |
| Finish | The final screen shows the five words in level order and allows restarting with the same UUID. |

## Architecture

| Project | Responsibility |
|---------|----------------|
| `Domain` | Entities, rules, win detection. No I/O. |
| `App` | Use cases and ports. |
| `Infrastructure` | Azure Tables and the Foundry chat client. |
| `Web` | Minimal APIs, DI, and the vanilla HTML/CSS/JS client in `wwwroot`. |
| `Tests` | xUnit tests. |

Dependencies point inward. Target: .NET 10.

## Configuration

Three settings, no keys or passwords (`DefaultAzureCredential` plus managed identity):

| Setting | Meaning |
|---------|---------|
| `TABLES_ENDPOINT` | `https://<account>.table.core.windows.net/` |
| `AI_ENDPOINT` | Foundry endpoint including `/openai/v1/` |
| `AI_DEPLOYMENT` | Deployed model name |

## API

| Method | Path | Body | Notes |
|--------|------|------|-------|
| GET | `/api/health` | — | 503 if the table is unreachable |
| GET | `/api/sessions/{uuid}` | — | Secrets only when complete |
| POST | `/api/sessions/{uuid}/messages` | `{"message":"..."}` | 400/404/409/429 |
| POST | `/api/sessions/{uuid}/check` | `{"word":"..."}` | 400/404/409 |
| POST | `/api/sessions/{uuid}/restart` | — | Resets the same row |

## Build, deploy, verify

```bash
dotnet build HazHablarADudu.slnx
dotnet test HazHablarADudu.Tests/HazHablarADudu.Tests.csproj
dotnet publish HazHablarADudu.Web/HazHablarADudu.Web.csproj -c Release -o HazHablarADudu.Web/bin/Release/net10.0/publish
```

There is no local development setup: verify after deployment with `/api/health` and the App Service Log stream. The 250-message cap, the twelve-turn history window and the budget alert bound the cost.

## Documentation

Spanish guides: [index](docs/README.md), [Docker Sandbox](docs/01-docker-sandbox.md), [infrastructure](docs/02-infraestructura.md), [data model](docs/03-modelo-de-datos.md), [the game](docs/04-el-juego.md).

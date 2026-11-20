# Documentation

Everything needed to build, deploy, understand and restore *Haz hablar a Dudu*. Start with the quick path.

## Quick path

1. Create the Azure resources and seed the tables ([infrastructure](03-infrastructure.md)).
2. Publish `app/src/HazHablarADudu.Web` into `app/publish` and set the three application settings.
3. Open `/api/health` and expect `{"status":"ok","tables":"ok"}`.
4. Give each player one pre-created session UUID. For NFC, write `https://<app-name>.azurewebsites.net/?session=<uuid>`: the code is pre-filled and the game starts only when the player presses "Empezar". Reopening the link resumes the session.

Using "Back" or "Volver al inicio" clears the session parameter from the current tab; the saved NFC link is unchanged.

## Guides

| Guide | Covers |
|-------|--------|
| [Development environment](01-development-environment.md) | Docker Sandbox: network, ports, credentials, persistence. |
| [Architecture](02-architecture.md) | Projects, dependencies, build and test. |
| [Infrastructure](03-infrastructure.md) | Azure Portal setup, roles, configuration, deployment, verification, cost. |
| [Data model](04-data-model.md) | Tables, properties, session lifecycle, API. |
| [Game rules](05-game-rules.md) | Win detection, levels, hints, limits, character, ending. |
| [Game content](06-game-content.md) | Exact `Challenges` content and how to export or restore it. |
| [Design decisions](07-design-decisions.md) | Why the game, data model, architecture and repository are shaped this way. |

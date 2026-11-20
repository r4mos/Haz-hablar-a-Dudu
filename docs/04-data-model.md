# Data model

Two tables in Azure Table Storage. A session's level is the `RowKey` of its challenge, not a separate property.

## Challenges

| Property | Type | Use |
|----------|------|-----|
| `PartitionKey` | String | Always `challenge`. |
| `RowKey` | String | `1` to `5`; this is the level. |
| `Title`, `Story` | String | Text shown to the player. |
| `Secret` | String | Secret word. Exists only in Azure. |
| `SystemPrompt` | String | Model instructions for that level. |
| `Hints` | String | JSON array with two hint strings. |

## Sessions

| Property | Type | Use |
|----------|------|-----|
| `PartitionKey` | String | Always `session`. |
| `RowKey` | String | UUID handed to the player. |
| `CurrentLevel` | Int32 | Starts at `1`. |
| `MessageCount` | Int32 | Starts at `0`. Counts every message sent. |
| `IsComplete` | Boolean | Starts at `false`. |
| `RecentTurns` | String | JSON array of recent turns; starts as `[]`. |

Each turn is `{"Role":"user","Text":"..."}` or `{"Role":"assistant","Text":"..."}`. At most twelve turns are kept. They are written on every message and cleared when a level is completed or the session is restarted: this history is the context sent to the model, and keeping it across levels would mix in secrets already used.

## Session lifecycle

| Action | Effect |
|--------|--------|
| Send message | Adds one player turn and one Dudu turn, increments `MessageCount`, saves the row. |
| Failed check | No change to the session. |
| Correct check | Advances a level, or sets `IsComplete` at level 5, and clears `RecentTurns`. Does not increment `MessageCount`. |
| Restart | Rewrites the same row with level 1, count 0, no history and not complete. No new row is created. |

A check containing two secrets never wins.

## API

| Method | Path | Body |
|--------|------|------|
| GET | `/api/health` | — |
| GET | `/api/sessions/{uuid}` | — |
| POST | `/api/sessions/{uuid}/messages` | `{"message":"..."}` |
| POST | `/api/sessions/{uuid}/check` | `{"word":"..."}` |
| POST | `/api/sessions/{uuid}/restart` | — |

`GET /api/sessions/{uuid}` returns no secrets while the session is in progress. Only a completed session response includes all five words, for the final screen. Check and restart reuse the row ETag to avoid lost updates.

Next: [game rules](05-game-rules.md).

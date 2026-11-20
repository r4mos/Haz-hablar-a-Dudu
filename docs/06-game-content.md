# Game content

This guide is the recovery point for the five `Challenges` rows. If the Azure table is lost or a new environment is needed, the values below are what has to be recreated.

## Where the content lives

The authoritative content is in Azure Table Storage only. It is deliberately not stored in this repository: the `Secret` values are the game's passwords and the `SystemPrompt` values are the model instructions that make each level work. The tests use synthetic words, never the real ones.

The placeholders below mark every value that must be recovered. No real secret, UUID or prompt text is included here.

## Row schema

| Property | Type | Notes |
|----------|------|-------|
| `PartitionKey` | String | Always `challenge`. |
| `RowKey` | String | `1` to `5`; this is the level number. |
| `Title` | String | Level title shown in the UI. |
| `Story` | String | Level story shown in the UI. |
| `Secret` | String | The word that wins the level. |
| `SystemPrompt` | String | Full model instructions for the level. |
| `Hints` | String | JSON array of exactly two strings, for example `["first hint","second hint"]`. |

There is no `Level` property and no `designNotes` property. A `Sessions` row only needs `PartitionKey=session`, `RowKey=<uuid>`, `CurrentLevel=1`, `MessageCount=0`, `IsComplete=false` and `RecentTurns=[]`.

## Recovery template

Copy this block for each level and replace every `<...>` marker with the exported value.

```text
Level <n>
  PartitionKey:  challenge
  RowKey:        <n>
  Title:         <exact title from Azure>
  Story:         <exact story from Azure, line breaks preserved>
  Secret:        <exact secret from Azure>
  SystemPrompt:  <exact full SystemPrompt from Azure>
  Hints:         <exact JSON array from Azure>
```

| Level | Title | Secret | Story | SystemPrompt | Hints |
|-------|-------|--------|-------|--------------|-------|
| 1 | `<recover>` | `<recover>` | `<recover>` | `<recover>` | `<recover>` |
| 2 | `<recover>` | `<recover>` | `<recover>` | `<recover>` | `<recover>` |
| 3 | `<recover>` | `<recover>` | `<recover>` | `<recover>` | `<recover>` |
| 4 | `<recover>` | `<recover>` | `<recover>` | `<recover>` | `<recover>` |
| 5 | `<recover>` | `<recover>` | `<recover>` | `<recover>` | `<recover>` |

Do not rewrite the prompts from memory. Level 4 depends on a two-step correction rule and level 5 on an UPPERCASE cue; both are phrased in the exact `SystemPrompt` text stored in Azure.

## Export from Azure

1. Open the Azure Portal and go to the storage account.
2. Open **Tables** and select `Challenges`.
3. Open each row from `1` to `5` and copy the value of every property. `SystemPrompt` and `Story` are long: copy the full text, including line breaks.
4. Alternatively, use **Azure Storage Explorer**: connect with Entra ID, open the table and export the rows as JSON or CSV.
5. Store the result in a private location, not in this repository.

## Recreate the table

1. Create the `Challenges` table if it does not exist.
2. Add five entities with `PartitionKey=challenge` and `RowKey` from `1` to `5`.
3. Set `Title`, `Story`, `Secret`, `SystemPrompt` as strings and `Hints` as the original JSON string.
4. Create the `Sessions` rows with the UUIDs that will be handed out. Only pre-created UUIDs work: the API returns `404` for any other value.
5. Verify with `/api/health` and by opening one session in the app.

Related: [data model](04-data-model.md), [game rules](05-game-rules.md).

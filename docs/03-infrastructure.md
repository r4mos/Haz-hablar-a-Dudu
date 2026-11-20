# Infrastructure

All Azure resources are created manually in the Portal. The repository contains only the application; there are no infrastructure-as-code templates.

## Creation order

1. Resource group.
2. Storage account with two tables: `Challenges` and `Sessions`.
3. Azure AI Foundry resource with the chosen model deployed.
4. App Service with a system-assigned managed identity.
5. Role assignments, application settings and budget.

## Portal checklist

| Resource | Setting |
|----------|---------|
| App Service | HTTPS Only on, ARR affinity off, Authentication off. |
| Managed identity | On. |
| Storage account | **Storage Table Data Contributor** for the App Service identity. |
| Foundry | **Cognitive Services User** for the same identity. |
| Budget | Monthly limit with an alert at 75%. |

Allow 5–15 minutes after assigning roles: propagation is not immediate.

## Application settings

Three settings are required. There are no keys or passwords.

| Setting | Value |
|---------|-------|
| `TABLES_ENDPOINT` | `https://<account>.table.core.windows.net/` |
| `AI_ENDPOINT` | Foundry endpoint including `/openai/v1/`. |
| `AI_DEPLOYMENT` | `grok-4-1-fast-non-reasoning` (Foundry deployment name). |

Authentication uses `DefaultAzureCredential` with the App Service managed identity.

## Deploy and verify

1. Publish `app/src/HazHablarADudu.Web` in Release with `dotnet publish ... -o app/publish -p:DebugType=none -p:DebugSymbols=false`. The flags keep local build paths out of the committed binaries, which are recorded in `app/publish`.
2. Upload `app/publish` as a ZIP from VS Code with the Azure App Service extension. No build is needed in the Portal.
3. Open `/api/health`. `{"status":"ok","tables":"ok"}` confirms the table is reachable; a `503` points to the identity or its role assignment.
4. Open the site, enter one pre-created UUID and send a message. The Portal Log stream shows token or permission errors on the first request.

## Cost controls

The 250-message cap per session, the twelve-turn history window sent to the model and the budget alert bound the spend. Moving to a higher plan has a significant impact and should be an explicit decision.

Next: [data model](04-data-model.md).

# Architecture

Hexagonal design with five .NET 10 projects. Dependencies point inward; the domain has no I/O.

| Project | Responsibility |
|---------|----------------|
| `HazHablarADudu.Domain` | Entities, game rules, win detection. No I/O. |
| `HazHablarADudu.App` | Use cases and the ports they depend on. |
| `HazHablarADudu.Infrastructure` | Azure Tables repositories and the Foundry chat client. |
| `HazHablarADudu.Web` | Minimal APIs, dependency injection and the vanilla HTML/CSS/JS client in `wwwroot`. |
| `HazHablarADudu.Tests` | xUnit tests for domain rules, use cases and data mapping. |

`Web` and `Infrastructure` reference `App`; `App` references `Domain`.

Infrastructure packages: `Azure.Data.Tables` 12.13.0, `Azure.Identity` 1.21.0 and `OpenAI` 2.15.0.

## Build and test

```bash
dotnet build HazHablarADudu.slnx
dotnet test HazHablarADudu.Tests/HazHablarADudu.Tests.csproj
dotnet publish HazHablarADudu.Web/HazHablarADudu.Web.csproj -c Release -o HazHablarADudu.Web/bin/Release/net10.0/publish
```

There is no local development setup and no CI pipeline. The app is verified only after deployment, through `/api/health` and the App Service Log stream; locally, run the tests and build.

Next: [infrastructure](03-infrastructure.md).

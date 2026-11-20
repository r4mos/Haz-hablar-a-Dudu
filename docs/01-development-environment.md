# Development environment

An isolated Linux container is used to build and verify the project without installing the .NET SDK on the host. The workspace is mounted from the host; in direct mode file changes appear immediately.

## Getting started

1. Create the sandbox from the host with the `sbx` CLI. The exact syntax depends on the installed version: `sbx --help` on the host shows it.
2. Identify the sandbox with the name returned by `sbx` or the `SANDBOX_NAME` variable from inside the container.
3. Build and test with `dotnet build HazHablarADudu.slnx` and `dotnet test HazHablarADudu.Tests/HazHablarADudu.Tests.csproj`.
4. Collect the ZIP from `HazHablarADudu.Web/bin/Release/net10.0/publish` for deployment.

## Details

| Topic | Behaviour |
|-------|-----------|
| Network | Outbound traffic goes through a policy proxy. A `403` response indicates whether approval is needed, a local rule must be removed, or an organization policy applies. |
| Ports | A sandbox service is not visible from the host until published: `sbx ports <sandbox> --publish [HOST_IP:]HOST_PORT:SANDBOX_PORT/tcp`. The service must listen on `0.0.0.0`. |
| Host access | `host.docker.internal` reaches services on the host's `localhost`. Inside the sandbox, `localhost` is the container itself. |
| Credentials | The proxy injects GitHub credentials for HTTPS operations. No `gh` login is needed inside the sandbox. |
| Persistence | `/etc/sandbox-persistent.sh` is sourced by every shell. Do not add shell completion scripts there: they break the shell tool. |
| Modes | In direct mode the host workspace is mounted. In clone mode it is an isolated copy and commits do not sync to the host automatically. |

## Checklist

- [ ] `dotnet --version` responds inside the sandbox.
- [ ] The `publish` folder contains `wwwroot` with the five GIF files.
- [ ] No temporary directories or tool caches remain inside the repository.

Next: [architecture](02-architecture.md).

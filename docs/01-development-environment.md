# Development environment

An isolated Linux container is used to build and verify the project without installing the .NET SDK on the host. The workspace is mounted from the host; in direct mode file changes appear immediately.

## Quick start

Run these commands on the host. `sbx` is a host CLI and is not available inside the sandbox.

```bash
# Move to the project folder
cd <project-folder>

# Create the sandbox
sbx create opencode . --name Haz-hablar-a-Dudu

# Start the sandbox
sbx run --name Haz-hablar-a-Dudu

# Or open a shell in the running sandbox and start OpenCode manually
sbx exec -it Haz-hablar-a-Dudu bash
opencode
```

The `sbx` version installed on the host is authoritative. If a flag differs, `sbx --help` on the host shows the supported syntax.

## Build and verify

1. Identify the sandbox with the name returned by `sbx` or the `SANDBOX_NAME` variable from inside the container.
2. Build and test with `dotnet build app/src/HazHablarADudu.slnx` and `dotnet test app/src/HazHablarADudu.Tests/HazHablarADudu.Tests.csproj`.
3. Publish with `dotnet publish app/src/HazHablarADudu.Web/HazHablarADudu.Web.csproj -c Release -o app/publish -p:DebugType=none -p:DebugSymbols=false`. The flags keep local build paths out of the binaries; the output is versioned in `app/publish`. Upload that folder as the deployment ZIP.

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
- [ ] `app/publish` contains `wwwroot` with the five GIF files.
- [ ] No temporary directories or tool caches remain inside the repository.

Next: [architecture](02-architecture.md).

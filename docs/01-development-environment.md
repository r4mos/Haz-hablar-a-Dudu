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

### Tooling inside the sandbox

Neither the .NET SDK nor gentle-ai is installed during Quick start. Both are already present in the `opencode` sandbox image and are available as soon as the container starts, so there is nothing to install on the host:

| Tool | Location | Notes |
|------|----------|-------|
| .NET SDK 10.0 | `$HOME/.dotnet` | `DOTNET_ROOT` and `PATH` are set in `/etc/sandbox-persistent.sh`, which every shell sources. |
| gentle-ai | `$HOME/.local/bin` | Already on `PATH`. |

Confirm both inside the sandbox:

```bash
dotnet --version
gentle-ai --version
```

If a custom image is missing them, install them **inside the sandbox** from the official sources:

```bash
# .NET SDK (https://learn.microsoft.com/dotnet/core/tools/dotnet-install-script)
curl -L https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
chmod +x dotnet-install.sh
./dotnet-install.sh --channel 10.0 --install-dir "$HOME/.dotnet"
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$DOTNET_ROOT:$PATH"

# gentle-ai (https://github.com/Gentleman-Programming/gentle-ai)
curl -fsSL https://raw.githubusercontent.com/Gentleman-Programming/gentle-ai/main/scripts/install.sh | bash
```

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

- [ ] `dotnet --version` and `gentle-ai --version` respond inside the sandbox.
- [ ] `app/publish` contains `wwwroot` with the five GIF files.
- [ ] No temporary directories or tool caches remain inside the repository.

Next: [architecture](02-architecture.md).

# Running WS_Schatbot Locally (Mac)

## Prerequisites

- .NET 8 SDK
- Docker Desktop
- `dotnet-ef` on PATH: `export PATH="$PATH:/Users/carlosid/.dotnet/tools"`
- An OpenAI API key

## One-time setup

**1. Set the OpenAI API key.** Never put it in `appsettings*.json`. Either:

```bash
dotnet user-secrets set "OpenAI:ApiKey" "<your-key>" --project src/WS.Schatbot.Service.Web
```

or create a `.env` file at the repo root:

```
OpenAI__ApiKey=<your-key>
```

**2. Start the Docker services** (SQL Server + Mailpit + Qdrant + Minio):

```bash
docker compose up -d
```

First run pulls the SQL Server image (~600MB) — can take a few minutes. Wait until SQL Server accepts connections before continuing:

```bash
until docker exec schatbot-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P SchatbotDev1 -C -Q "SELECT 1" >/dev/null 2>&1; do sleep 2; done
echo "SQL Server ready"
```

**3. Apply database migrations** (creates `dev_WS_Schatbot` and all tables):

```bash
cd src/WS.Schatbot.Service.Web
dotnet ef database update
```

You'll see a `FATAL ... HostAbortedException` line in the output — that's normal noise from the EF CLI's design-time host, not a failure. Look for `Applying migration '...'` lines ending in `Done.`

## Every-time startup

**1. Make sure Docker Desktop is running and its daemon is responsive** (see Troubleshooting below if `docker ps` hangs), then bring the containers up if they aren't already:

```bash
docker compose up -d
```

**2. Start the backend** (from repo root, in its own terminal):

```bash
cd src/WS.Schatbot.Service.Web
ASPNETCORE_ENVIRONMENT=Development dotnet run --no-launch-profile --urls "http://localhost:5188"
```

Wait for `Now listening on: http://localhost:5188`. Verify with:

```bash
curl http://localhost:5188/health   # should print "Healthy"
```

**3. Start the frontend** (in another terminal):

```bash
cd src/WS.Schatbot.Client.Web
ASPNETCORE_ENVIRONMENT=Development dotnet run --no-launch-profile --urls "http://localhost:5221"
```

Wait for `Now listening on: http://localhost:5221`.

> The `--no-launch-profile --urls` flags avoid `launchSettings.json`'s HTTPS profile picking a port other than the one the other project's `appsettings.Development.json` expects. `ASPNETCORE_ENVIRONMENT=Development` is required — without it, the backend falls back to `appsettings.json`'s Windows-auth-style connection string and a placeholder OpenAI key, and will fail.

## Using the app

- App: **http://localhost:5221**
- Backend Swagger: **http://localhost:5188/swagger**
- Mailpit (dev email inbox — OTP codes land here): **http://localhost:8025**
- Minio console (uploaded RAG source files): **http://localhost:9001** (`minioadmin` / `minioadmin`)

### Logging in for the first time

There is **no pre-created account**. On startup, the backend only seeds an **admin role grant** for `admin@example.com` (from `App:InitialAdmins` in `appsettings.Development.json`) — it does not create a login account.

To get in:
1. Go to http://localhost:5221/register and register a new account.
2. Register with the email **`admin@example.com`** if you want admin rights immediately (it already has the admin role grant waiting for it).
3. Check **http://localhost:8025** (Mailpit) for the verification email/OTP — real SMTP isn't configured in dev, so emails never leave the machine.
4. Verify the code, then log in normally.

## Using the chat assistant

The chat is plain natural language — no slash commands or special syntax. It replies in whichever language your account is set to (German by default, English if you switch it in your profile). Behind the scenes it can call nine tools depending on what you ask for; here's what each does and an example message that triggers it.

### Create a support ticket
Say what's wrong, in your own words. The bot will draft a title/category/priority/department and **ask you to confirm before it actually creates anything**.
> "My laptop won't turn on, can you open a ticket for me?"
> "I can't connect to the VPN from home, please log a ticket — it's pretty urgent."

### List your tickets
> "Show me my open tickets."
> "What tickets do I have right now?"

### Get details on a specific ticket
Refer to it by title/topic or by ID — the bot resolves either.
> "What's the status of my VPN ticket?"
> "Show me the full description of ticket #banana-123." *(use whatever ID/title you actually have)*

### Update a ticket
Status/priority/department changes are applied **without a confirmation step** (unlike creating a ticket) — say clearly what you want changed.
> "Mark my printer ticket as resolved."
> "Change the priority on my VPN ticket to high."
> "Reassign my software issue ticket to the Networking department."

### Search the knowledge base
Ask a how-to or troubleshooting question directly; it searches both the keyword KB and the RAG document store together.
> "How do I reset my email password?"
> "Is there a guide for setting up the VPN client?"

### Search the product catalog
Ask about Wallstabe & Schneider's sealing products (O-Ringe, R-Ringe, Rahmendichtungen, Profildichtungen, Präzisionsformteile, Verbundteile, Membranen, Beschichtungen).
> "Do we have any O-rings rated for high temperatures?"
> "What Profildichtungen products do we offer?"

### Find a colleague
Search by department or free text. Departments are: IT Helpdesk, Hardware, Software, Networking, Security, Account Management, Other.
> "Who's in the Networking department?"
> "Find someone I can ask about account access."

### Ask the date/time
> "What's today's date?"

### Ask for the weather
Powered by Open-Meteo, no API key needed.
> "What's the weather like in Berlin today?"

### In German (works identically)
> "Mein Laptop startet nicht mehr, kannst du bitte ein Ticket erstellen?"
> "Zeig mir meine offenen Tickets."
> "Wie ist das Wetter heute in München?"

## Known limitations in this local setup

- RAG document upload/search requires `OpenAI__ApiKey`, because embeddings are generated through OpenAI before vectors are stored in Qdrant.
- Tickets are local-DB only; no external OCQ integration is wired up.

## Troubleshooting: Docker Desktop daemon hangs

On this machine, Docker Desktop's process can stay running while its daemon socket stops responding (`docker ps` / `docker info` hang forever) — observed after the Mac sleeps. Symptom check:

```bash
curl --max-time 5 -s --unix-socket /Users/carlosid/.docker/run/docker.sock http://localhost/_ping
# exit code 28 (timeout) = daemon is hung
```

Fix — fully kill and relaunch Docker Desktop, then wait for the daemon:

```bash
pkill -9 -f "Docker.app"
pkill -9 -f "Docker Desktop"
sleep 2
rm -f /Users/carlosid/.docker/run/docker.sock
open -a Docker

# wait for it to come back
for i in $(seq 1 40); do
  curl --max-time 2 -s --unix-socket /Users/carlosid/.docker/run/docker.sock http://localhost/_ping | grep -q OK && { echo ready; break; }
  sleep 3
done
```

**Note:** restarting Docker Desktop this way stops *all* running containers on the machine, not just this project's — check `docker ps -a` for anything else you had running before doing this.

After the daemon is back up, redo `docker compose up -d` for this project (the containers stop when the daemon restarts) and re-check SQL Server readiness before starting the backend, since a dropped connection mid-session will 500 any DB-backed request (e.g. login) until the app reconnects or is restarted.

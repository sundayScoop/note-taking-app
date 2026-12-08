# Tide Notes


## TODO - FIX UP NOTE TOOLS

A notes app with an AI assistant. Note bodies are encrypted and decrypted by a .NET backend through
Tide's Asgard SDK: the Tide network does the cryptography, so the backend never holds a key, and who
may decrypt is set by the user's TideCloak roles. Note titles are not encrypted: they are stored in
plain text. The assistant runs on Microsoft Agent Framework and can search, read and create the
signed-in user's notes. It works with any OpenAI-compatible LLM, local
(Ollama) or hosted (Groq, OpenAI, ...).

The server sees note text while it serves a request, and the LLM receives the text of every note the
assistant reads.

- `server/` ASP.NET Core API, Tide encryption and the agent
- `client/` React UI. It builds into the server, which serves it at http://localhost:3000

## Prerequisites

- .NET 10 SDK and Node.js 18+
- A licensed TideCloak realm containing:
  - the two clients in `tidecloak/`: import `tidenotes-backend.json` first, then `browser-login-page.json`
    (Clients -> Import client)
  - realm roles `_tide_note.encrypt` and `_tide_note.decrypt`, assigned to your users
- `127.0.0.1 <realm>.client.localhost` in `/etc/hosts`
- An LLM endpoint with tool calling, e.g. a free [Groq](https://console.groq.com) key or local Ollama

## Configure

```bash
cp .env.example .env                                     # LLM endpoint, model and API key
cp client/tidecloak.example.json client/tidecloak.json   # paste the public client's adapter config
cp server/TideNotes.Server/appsettings.example.json \
   server/TideNotes.Server/appsettings.json              # paste the backend client's adapter config, set vendorId
```

`.env`, `tidecloak.json` and `appsettings.json` are gitignored.

## Build and run

```bash
cd client && npm install && npm run build && cd ..
dotnet run --project server/TideNotes.Server
```

Open http://localhost:3000 and log in. On first use, approve the backend's certificate and the notes
policy change request in TideCloak.

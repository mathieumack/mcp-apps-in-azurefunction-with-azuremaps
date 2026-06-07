# mcp-apps-with-azuremaps

[![.NET CI](https://github.com/mmack-org/mcp-apps-with-azuremaps/actions/workflows/dotnet-ci.yml/badge.svg)](https://github.com/mmack-org/mcp-apps-with-azuremaps/actions/workflows/dotnet-ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Azure Functions v4](https://img.shields.io/badge/Azure%20Functions-v4-0062AD)](https://learn.microsoft.com/azure/azure-functions/)

> **An MCP server + CopilotKit frontend that renders interactive Azure Maps directly inside AI chat.**

A sample [Model Context Protocol (MCP)](https://modelcontextprotocol.io/) server built with **.NET 10 Azure Functions** that exposes Azure Maps tools so AI agents can display interactive maps with points of interest **inline in the conversation** — as a sandboxed iFrame — via the [MCP Apps](https://github.com/modelcontextprotocol/ext-apps) extension.

A companion **Next.js 16 + CopilotKit** frontend (`src/frontend/`) demonstrates end-to-end usage with a local debug experience.

> **References:**
> - [MCP Apps now available in Copilot Chat](https://devblogs.microsoft.com/microsoft365dev/mcp-apps-now-available-in-copilot-chat/)
> - [MCP Apps extension specification](https://github.com/modelcontextprotocol/ext-apps/blob/main/specification/2026-01-26/apps.mdx)

---

## What are MCP Apps?

MCP Apps extend the Model Context Protocol so servers can deliver **interactive HTML-based UIs** that render inline in the conversation — as a sandboxed iFrame — in Copilot Chat, VS Code, and other compliant hosts.

How it works:

1. The MCP server declares a **`ui://` resource** containing its HTML interface.
2. When the LLM calls the associated tool, the host fetches the resource via `resources/read` and renders the HTML in a sandboxed iFrame inside the chat window.
3. The UI communicates with the host via the MCP JSON-RPC `postMessage` protocol.

This server exposes the Azure Maps UI at `ui://azure-maps/index.html` with MIME type `text/html;profile=mcp-app`.

---

## Architecture

```
Browser (http://localhost:3000)
        │  AG-UI / CopilotKit
        ▼
Next.js frontend  ──▶  AzureMapsMcpFunction  ──▶  Azure Maps REST & Tile APIs
(src/frontend)         (src/AzureMapsMcpFunction)
                       http://localhost:7071/runtime/webhooks/mcp
```

### MCP Tools

| Tool | Description |
|------|-------------|
| `get_map_points` | Returns a list of mock geographic points of interest around Paris (JSON) |
| `get_azure_map_url` | Returns an Azure Maps **static image URL** with pushpins |
| `get_azure_map_html` | Returns the map data payload for the MCP App iframe view |

### MCP Apps UI Resource

| URI | MIME type | Description |
|-----|-----------|-------------|
| `ui://azure-maps/index.html` | `text/html;profile=mcp-app` | Self-contained interactive tile map with Paris POI pushpins, rendered inline by MCP Apps-compatible hosts |

> **Backwards compatibility:** Non-MCP-Apps hosts receive the JSON payload directly from `get_azure_map_html` and can display it as plain text.

---

## Prerequisites

| Requirement | Version / Notes |
|---|---|
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | Azure Functions backend |
| [Azure Functions Core Tools](https://learn.microsoft.com/azure/azure-functions/functions-run-local) | v4.x |
| [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) | Local Azure Storage emulator |
| [Node.js](https://nodejs.org/) | 20 LTS or later — Next.js frontend |
| **Azure Maps account** | Free tier (Gen 2 / `G2`) is sufficient |
| **Azure OpenAI resource** | Required by the CopilotKit frontend (any GPT-4o deployment) |

---

## Local debug — step by step

### 1. Clone the repository

```bash
git clone https://github.com/mmack-org/mcp-apps-with-azuremaps.git
cd mcp-apps-with-azuremaps
```

---

### 2. Create an Azure Maps resource

**Azure CLI**

```bash
az login

az group create --name rg-azuremaps-demo --location westeurope

az maps account create \
  --name azuremaps-demo \
  --resource-group rg-azuremaps-demo \
  --sku G2 \
  --kind Gen2
```

**Azure portal** — Open [Create Azure Maps Account](https://portal.azure.com/#create/Microsoft.Maps), pricing tier: **Gen 2**.

---

### 3. Get your Azure Maps API key

```bash
az maps account keys list \
  --name azuremaps-demo \
  --resource-group rg-azuremaps-demo \
  --query primaryKey \
  --output tsv
```

Or from the portal: **Azure Maps account → Settings → Authentication → Primary Key**.

---

### 4. Configure the Azure Functions backend

Edit `src/AzureMapsMcpFunction/local.settings.json` and set your key:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "AzureMaps__ApiKey": "<your-azure-maps-key>"
  }
}
```

> You can also copy `local.settings.json.example` as a starting point.

---

### 5. Start Azurite (local storage emulator)

Open a **first terminal** and run:

```bash
azurite --silent --location /tmp/azurite --debug /tmp/azurite/debug.log
```

> On Windows you can also launch Azurite from the VS Code extension or as a background service.

---

### 6. Start the Azure Functions backend

Open a **second terminal**:

```bash
cd src/AzureMapsMcpFunction
func start
```

The MCP server starts at **`http://localhost:7071`**.

| Endpoint | Description |
|---|---|
| `POST /runtime/webhooks/mcp` | MCP Streamable HTTP transport |
| `GET  /runtime/webhooks/mcp` | MCP discovery / SSE |

> You can also open `AzureMapsMcp.slnx` in Visual Studio and press **F5** to start the Function App with the debugger attached.

---

### 7. Configure the frontend

```bash
cd src/frontend
cp .env.local.example .env.local
```

Edit `.env.local` and fill in your Azure OpenAI credentials:

```env
# Required — Azure OpenAI resource for the CopilotKit LLM runtime
AZURE_OPENAI_RESOURCE_NAME=<your-resource-name>   # e.g. my-openai
AZURE_OPENAI_API_KEY=<your-azure-openai-api-key>
AZURE_OPENAI_DEPLOYMENT=<your-deployment-name>     # e.g. gpt-4o

# Optional — defaults to http://127.0.0.1:7071/runtime/webhooks/mcp
# MCP_SERVER_URL=http://127.0.0.1:7071/runtime/webhooks/mcp
```

---

### 8. Start the frontend

Open a **third terminal**:

```bash
cd src/frontend
npm install
npm run dev
```

The Next.js app starts at **http://localhost:3000**.

---

### 9. Test end to end

Open **http://localhost:3000** in your browser. The CopilotKit sidebar opens automatically. Try these prompts:

- *"What points of interest are available?"*
- *"Show me a map of Paris landmarks"*
- *"Give me an interactive map with all the POIs"*

MCP Apps-compatible hosts (VS Code, Copilot Chat) render the interactive tile map inline in the chat. The CopilotKit demo uses `@ag-ui/mcp-apps-middleware` to render it in the sidebar.

---

## Project structure

```
mcp-apps-with-azuremaps/
├── AzureMapsMcp.slnx                     ← VS Code / Visual Studio solution
├── azure.yaml                            ← azd project manifest
├── infra/                                ← Bicep IaC (azd)
│   ├── main.bicep                        ← Subscription-scoped entry point
│   ├── main.parameters.json              ← azd parameter mappings
│   └── app/
│       ├── api.bicep                     ← Function App (Flex Consumption)
│       ├── maps.bicep                    ← Azure Maps account
│       └── rbac.bicep                    ← RBAC role assignments
└── src/
    ├── AzureMapsMcpFunction/             ← Azure Functions MCP server (.NET 10)
    │   ├── AzureMapsMcpFunction.csproj
    │   ├── Program.cs                    ← Host setup + OpenTelemetry
    │   ├── host.json                     ← Functions config (MCP extension)
    │   ├── local.settings.json           ← Local dev config (not committed)
    │   ├── local.settings.json.example   ← Config template
    │   ├── assets/
    │   │   └── azure-maps-view.html      ← MCP App iframe (interactive tile map)
    │   ├── Models/
    │   │   └── MapPoint.cs               ← POI record
    │   ├── Resources/
    │   │   └── AzureMapsHtmlResource.cs  ← ui:// resource HTML generator
    │   └── Tools/
    │       └── AzureMapsTools.cs         ← MCP tool functions
    └── frontend/                         ← Next.js 16 + CopilotKit demo
        ├── .env.local.example            ← Environment variables template
        ├── package.json
        └── app/
            ├── page.tsx                  ← CopilotKit sidebar UI
            ├── layout.tsx
            └── api/copilotkit/           ← CopilotKit runtime + MCPAppsMiddleware
```

---

## Deploying to Azure with `azd`

The repository includes Bicep infrastructure (`infra/`) so the MCP server can be deployed with a single command.

### Azure architecture

```
MCP Client (Copilot Chat / VS Code / …)
        │  MCP Streamable HTTP (HTTPS)
        ▼
Azure Function App  ──▶  Azure Maps REST & Tile APIs
(Flex Consumption, .NET 10 isolated worker)
      │
      ├── get_map_points        (McpToolTrigger)
      ├── get_azure_map_url     (McpToolTrigger)
      └── get_azure_map_html    (McpToolTrigger + MCP App view)
```

### Prerequisites (Azure deployment)

| Requirement | Notes |
|---|---|
| [Azure Developer CLI (`azd`)](https://aka.ms/azd-install) | v1.10 or later |
| [Azure Functions Core Tools](https://learn.microsoft.com/azure/azure-functions/functions-run-local) | v4.x |
| An **Azure subscription** | |
| An **Azure Maps API key** | See [step 3](#3-get-your-azure-maps-api-key) above |

### Deploy in three commands

```bash
# 1. Authenticate with Azure
azd auth login

# 2. Provision Azure infrastructure
#    You will be prompted for: environment name, location, Azure Maps API key.
azd provision

# 3. Build and deploy the Azure Functions code
azd deploy
```

`azd` provisions the following resources (all in a single resource group):

| Resource | Purpose |
|---|---|
| Azure Function App (Flex Consumption, .NET 10) | Hosts the MCP server |
| Azure Storage Account | `AzureWebJobsStorage` for the Function runtime |
| Application Insights + Log Analytics Workspace | Monitoring and telemetry |
| User-Assigned Managed Identity | Passwordless auth for storage and monitoring |
| Azure Maps account (Gen 2) | Tile + REST APIs |

### Provide the Azure Maps API key

During `azd provision` you will be prompted for the `azureMapsApiKey` parameter. You can also pre-set it:

```bash
azd env set AZURE_MAPS_API_KEY <your-azure-maps-key>
azd provision
```

### Get the deployed MCP endpoint

After `azd deploy`:

```bash
azd env get-values | grep SERVICE_MCP_ENDPOINT_URL
# SERVICE_MCP_ENDPOINT_URL=https://func-<token>.azurewebsites.net/runtime/webhooks/mcp
```

Point any MCP-compatible client at that URL (Streamable HTTP transport). All tools are discovered automatically.

---

## Connecting to other MCP clients

Once running (locally or on Azure), point any MCP-compatible client at the MCP endpoint:

| Environment | Endpoint |
|---|---|
| Local | `http://localhost:7071/runtime/webhooks/mcp` |
| Azure | `https://func-<token>.azurewebsites.net/runtime/webhooks/mcp` |

### VS Code (MCP extension)

Add to `.vscode/mcp.json`:

```json
{
  "servers": {
    "azure-maps": {
      "type": "http",
      "url": "http://localhost:7071/runtime/webhooks/mcp"
    }
  }
}
```

### Microsoft 365 Agents Toolkit

1. Install the [M365 Agents Toolkit](https://github.com/OfficeDev/microsoft-365-agents-toolkit) extension in VS Code.
2. Select **"Add an Action" → "Start with an MCP Server"** and provide your server URL.
3. The toolkit discovers all tools and the `ui://` resource automatically.

---

## Next steps

- Replace mock Paris POIs with real data (live API, database, etc.)
- Build agents in **Copilot Studio**, **Azure AI Foundry**, or **Agent365** that call these MCP tools
- Add authentication to the MCP endpoint (see [`infra/app/entra.bicep`](https://github.com/Azure-Samples/remote-mcp-functions-dotnet/blob/main/infra/app/entra.bicep))
- Enable VNet integration for private deployments

---

## Syncing to a public repository

A manually-triggered GitHub Actions workflow (`.github/workflows/sync-to-public.yml`) can publish a sanitized snapshot of this repository to a separate public showcase repo.

> **Target public repository:** [`https://github.com/mathieumack/mcp-apps-in-azurefunction-with-azuremaps`](https://github.com/mathieumack/mcp-apps-in-azurefunction-with-azuremaps)  
> The `PUBLIC_REPO_URL` secret in this private repository must be set to that URL.

### How it works

1. The workflow is started manually from the **Actions** tab → **Sync to Public Repository** → **Run workflow**.
2. It checks out the full source, removes internal/sensitive files (Copilot instructions, prompts, local secrets, and the sync workflow itself), then builds a single squash commit.
3. A descriptive commit message is assembled automatically (see [Commit message](#commit-message) below) and used for the squash commit.
4. That commit is force-pushed to the target branch (default: `main`) of [`mathieumack/mcp-apps-in-azurefunction-with-azuremaps`](https://github.com/mathieumack/mcp-apps-in-azurefunction-with-azuremaps).

Sync is strictly **one-way**: private → public. The public repo is never merged back.

### Commit message

Every sync commit written to the public repository follows this format:

```
chore: sync from private repository

Synced on:     <UTC timestamp>
Source commit: <SHA of the triggering commit in the private repo>

Recent changes:
- <subject of commit N>
- <subject of commit N-1>
- ...
```

**How the "Recent changes" section is populated — priority order:**

| Priority | Scenario | Behaviour |
|----------|----------|-----------|
| 1 | `commit_message` input is filled in | The supplied text is used verbatim under the `Recent changes:` heading. |
| 2 | `use_llm_summary` is set to `true` | The workflow calls the **GitHub Models API** (`gpt-4o-mini`) with the raw commit list and asks for a concise 2–4 sentence natural-language paragraph. No extra secrets are needed — the built-in `GITHUB_TOKEN` is used. If the API call fails the workflow falls back to the bullet list. |
| 3 | Default (no inputs set) | The last N commit subjects (default: 20, configurable via `recent_commits_count`) are listed as a bullet list. |

This ensures that each snapshot in the public repository carries a meaningful, human-readable summary of what changed since the previous sync.

#### Generating a summary locally with `gh models`

You can also draft a commit message on your machine before triggering the workflow:

```bash
# Install the GitHub Models CLI extension (one-time setup)
gh extension install github/gh-models

# Generate a natural-language summary from the last 20 commits
git log --pretty=format:'%s' -20 HEAD \
  | gh models run gpt-4o-mini \
      --system-prompt "You are a technical writer. Summarize the following git commit messages into a concise 2–4 sentence paragraph. Write in present tense, no bullet points."
```

Copy the output into the `commit_message` input when you trigger the workflow manually.

### Setup (one-time)

1. **The public repository** is [`mathieumack/mcp-apps-in-azurefunction-with-azuremaps`](https://github.com/mathieumack/mcp-apps-in-azurefunction-with-azuremaps) on GitHub.

2. **Generate a Personal Access Token (PAT)** with the scope required to push to the public repository:

   | Token type | Required scope / permission |
   |------------|-----------------------------|
   | **Classic PAT** | `public_repo` — *Access public repositories* |
   | **Fine-grained PAT** | Repository permission **Contents: Write** scoped to `mathieumack/mcp-apps-in-azurefunction-with-azuremaps` |

   > Use a fine-grained token when possible — it limits the blast radius to a single repository.

3. **Add two repository secrets** to this private repository  
   (*Settings → Secrets and variables → Actions → New repository secret*):

   | Secret name | Value |
   |-------------|-------|
   | `PUBLIC_REPO_TOKEN` | The PAT created in step 2 |
   | `PUBLIC_REPO_URL` | `https://github.com/mathieumack/mcp-apps-in-azurefunction-with-azuremaps` |

4. **Run the workflow** manually whenever you want to publish:  
   *Actions → Sync to Public Repository → Run workflow*

### What is sanitized

The following files / directories are stripped before publishing:

| Removed | Reason |
|---------|--------|
| `.github/copilot-instructions.md` | Internal Copilot customization |
| `.github/prompts/` | Internal agent prompts |
| `.github/agents/` | Internal agent configuration |
| `.github/workflows/sync-to-public.yml` | Sync internals — not needed publicly |
| `local.settings.json` | May contain connection strings / API keys |
| `.env`, `.env.local`, `.env.production` | Environment secrets |
| `appsettings.Development.json` | Developer-only configuration |

All other files (source code, `infra/`, `azure.yaml`, docs, CI workflow) are published as-is.

---

## License

[MIT](LICENSE)

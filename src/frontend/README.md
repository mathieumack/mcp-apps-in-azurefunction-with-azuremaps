# Azure Maps MCP – CopilotKit Frontend

A sample [Next.js](https://nextjs.org) 16 frontend that uses [CopilotKit](https://github.com/CopilotKit/CopilotKit) to test the **Azure Maps MCP server** and its **MCP Apps** interactive UI resource.

The chat sidebar connects to the Azure Functions MCP server via the CopilotKit runtime and `@ag-ui/mcp-apps-middleware`, making all three Azure Maps tools (`get_map_points`, `get_azure_map_url`, `get_azure_map_html`) and the `ui://azure-maps/index.html` resource available to the AI assistant.

## Prerequisites

- [Node.js](https://nodejs.org/) 20 LTS or later
- An **Azure OpenAI** resource and deployment (e.g. `gpt-4o`)
- The **Azure Maps MCP Function** running at `http://localhost:7071` (see [parent README](../../README.md))

## Getting started

```bash
# 1. Install dependencies
cd src/frontend
npm install

# 2. Copy the example env file and add your Azure OpenAI credentials
cp .env.local.example .env.local
# Edit .env.local and fill in AZURE_OPENAI_RESOURCE_NAME, AZURE_OPENAI_API_KEY, AZURE_OPENAI_DEPLOYMENT

# 3. Start the MCP Function App (in another terminal, from src/AzureMapsMcpFunction/)
func start

# 4. Start the frontend dev server
npm run dev
```

Open [http://localhost:3000](http://localhost:3000) — the CopilotKit sidebar will open on the right. Try prompts like:

- *"What points of interest are available?"*
- *"Show me a map of Paris landmarks"*
- *"Give me an interactive map with all the POIs"*

## Environment variables

| Variable | Required | Default | Description |
|----------|----------|---------|-------------|
| `AZURE_OPENAI_RESOURCE_NAME` | Yes | — | Azure OpenAI resource name |
| `AZURE_OPENAI_API_KEY` | Yes | — | Azure OpenAI API key |
| `AZURE_OPENAI_DEPLOYMENT` | Yes | `gpt-4o` | Model deployment name |
| `MCP_SERVER_URL` | No | `http://127.0.0.1:7071/runtime/webhooks/mcp` | URL of the Azure Functions MCP endpoint |
| `MCP_FUNCTION_KEY` | No | — | Azure Functions host key (for deployed environments) |

## Architecture

```
Browser
  └── Next.js App (port 3000)
        ├── page.tsx ──── CopilotKitProvider + CopilotSidebar
        └── /api/copilotkit/route.ts
              └── CopilotRuntime + MCPAppsMiddleware (AG-UI)
                    └── HTTP ──▶ Azure Functions MCP Server (port 7071)
```


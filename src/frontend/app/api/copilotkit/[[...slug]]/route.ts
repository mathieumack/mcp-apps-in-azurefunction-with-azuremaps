import {
  CopilotRuntime,
  createCopilotEndpoint,
  InMemoryAgentRunner,
  BuiltInAgent,
  type MCPClientProvider,
} from "@copilotkit/runtime/v2";
import { handle } from "hono/vercel";
import { createAzure } from "@ai-sdk/azure";
import { createMCPClient } from "@ai-sdk/mcp";

const mcpServerUrl =
  process.env.MCP_SERVER_URL || "http://127.0.0.1:7071/runtime/webhooks/mcp";
const mcpFunctionKey = process.env.MCP_FUNCTION_KEY || "";
const mcpHeaders: Record<string, string> = mcpFunctionKey
  ? { "x-functions-key": mcpFunctionKey }
  : {};

// Persistent MCP client – reused across requests (non-UI tools only).
// get_azure_map_html is excluded here so MCPAppsMiddleware can intercept
// it as a pending tool call and emit the ACTIVITY_SNAPSHOT with the iframe.
let _mcpClient: Awaited<ReturnType<typeof createMCPClient>> | null = null;
async function getMcpClient() {
  if (!_mcpClient) {
    _mcpClient = await createMCPClient({
      transport: { type: "http", url: mcpServerUrl, headers: mcpHeaders },
    });
  }
  return _mcpClient;
}

const nonUiMcpProvider: MCPClientProvider = {
  tools: async () => {
    const client = await getMcpClient();
    const allTools = await client.tools();
    // Strip the UI tool – MCPAppsMiddleware (via CopilotRuntime.mcpApps) owns it.
    return Object.fromEntries(
      Object.entries(allTools).filter(([name]) => name !== "get_azure_map_html"),
    ) as Awaited<ReturnType<typeof client.tools>>;
  },
};

const azure = createAzure({
  resourceName: process.env.AZURE_OPENAI_RESOURCE_NAME!,
  apiKey: process.env.AZURE_OPENAI_API_KEY,
});

const agent = new BuiltInAgent({
  model: azure.chat(process.env.AZURE_OPENAI_DEPLOYMENT || "gpt-4o"),
  maxSteps: 8,
  toolChoice: "auto",
  mcpClients: [nonUiMcpProvider],
  prompt:
    "You are a helpful AI assistant with access to Azure Maps MCP tools for Paris points of interest. " +
    "You MUST call the available MCP tools to answer any question about places, points of interest, or maps. " +
    "Tool selection rules: " +
    "- For ANY request involving an interactive map, a live map, a map of Paris, landmarks, or 'show me a map' => ALWAYS call `get_azure_map_html` (the host renders the inline UI automatically). " +
    "- For a static image URL of the map => call `get_azure_map_url`. " +
    "- For the raw list of points of interest as JSON => call `get_map_points`. " +
    "Never describe the map in plain text without first calling a tool. " +
    "After the tool returns, write a brief 1-2 sentence summary. " +
    "Do NOT include `ui://` URIs, the words 'UI Resource', or any embedded HTML in your reply – the host renders the interactive UI separately.",
});

const runtime = new CopilotRuntime({
  agents: { default: agent },
  runner: new InMemoryAgentRunner(),
  mcpApps: {
    servers: [{ type: "http", url: mcpServerUrl, headers: mcpHeaders }],
  },
});

const app = createCopilotEndpoint({
  runtime,
  basePath: "/api/copilotkit",
});

export const GET = handle(app);
export const POST = handle(app);
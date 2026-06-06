// Integration test that mimics @ag-ui/mcp-apps-middleware:
// 1. Connect to MCP server via Streamable HTTP
// 2. List tools, find ones with _meta["ui/resourceUri"] (flat key)
// 3. Read the UI resource and check the MIME type the middleware expects.
import { Client } from "@modelcontextprotocol/sdk/client/index.js";
import { StreamableHTTPClientTransport } from "@modelcontextprotocol/sdk/client/streamableHttp.js";

const url = process.env.MCP_SERVER_URL || "http://localhost:7071/runtime/webhooks/mcp";
const transport = new StreamableHTTPClientTransport(new URL(url));
const client = new Client(
  { name: "mcp-apps-test", version: "1.0.0" },
  {
    capabilities: {
      extensions: {
        "io.modelcontextprotocol/ui": { mimeTypes: ["text/html+mcp"] },
      },
    },
  },
);

await client.connect(transport);
console.log("Connected.");

const tools = (await client.listTools()).tools;
console.log(`Total tools: ${tools.length}`);

const uiTools = tools.filter(
  (t) => typeof t._meta?.["ui/resourceUri"] === "string",
);
console.log(`UI tools (flat _meta["ui/resourceUri"]): ${uiTools.length}`);
for (const t of uiTools) {
  console.log(`  - ${t.name} -> ${t._meta["ui/resourceUri"]}`);
}

if (uiTools.length === 0) {
  console.error("FAIL: middleware would not detect any UI tool.");
  process.exit(1);
}

const uri = uiTools[0]._meta["ui/resourceUri"];
const res = await client.readResource({ uri });
const c = res.contents[0];
console.log(`Read ${uri}: mime=${c.mimeType}, size=${(c.text || "").length}`);

if (c.mimeType !== "text/html+mcp") {
  console.error(`FAIL: expected mime text/html+mcp, got ${c.mimeType}`);
  process.exit(1);
}

console.log("OK – middleware will recognise this MCP App.");
await client.close();

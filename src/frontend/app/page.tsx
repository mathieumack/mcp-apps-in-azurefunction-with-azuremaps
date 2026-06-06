"use client";

import {
  CopilotKitProvider,
  CopilotSidebar,
} from "@copilotkit/react-core/v2";

export default function Home() {
  return (
    <CopilotKitProvider runtimeUrl="/api/copilotkit" showDevConsole="auto">
      <AppLayout />
    </CopilotKitProvider>
  );
}

function AppLayout() {
  return (
    <div className="relative min-h-screen bg-gradient-to-br from-slate-100 via-white to-slate-200">
      <main className="mx-auto flex w-full max-w-4xl flex-col gap-8 px-6 py-12">
        <section className="space-y-4">
          <h1 className="text-3xl font-semibold tracking-tight text-slate-900">
            🗺️ Azure Maps MCP – CopilotKit Demo
          </h1>
          <p className="max-w-2xl text-slate-600">
            This sample frontend uses{" "}
            <a
              href="https://github.com/CopilotKit/CopilotKit"
              className="font-medium text-blue-600 hover:underline"
              target="_blank"
              rel="noopener noreferrer"
            >
              CopilotKit
            </a>{" "}
            to connect to the <strong>Azure Maps MCP server</strong> via the
            Model Context Protocol. Ask the assistant about Paris points of
            interest, request a map, or try the interactive Azure Maps view.
          </p>
        </section>

        <section className="rounded-lg border border-slate-200 bg-white p-5 text-sm text-slate-600 shadow-sm">
          <p className="font-medium text-slate-900">
            Available MCP Tools:
          </p>
          <ul className="mt-2 list-inside list-disc space-y-1">
            <li>
              <code className="rounded bg-slate-100 px-1.5 py-0.5 text-xs">
                get_map_points
              </code>{" "}
              – Returns mock Paris points of interest as JSON
            </li>
            <li>
              <code className="rounded bg-slate-100 px-1.5 py-0.5 text-xs">
                get_azure_map_url
              </code>{" "}
              – Returns a Azure Maps static image URL with pushpins
            </li>
            <li>
              <code className="rounded bg-slate-100 px-1.5 py-0.5 text-xs">
                get_azure_map_html
              </code>{" "}
              – Returns interactive Azure Maps HTML (MCP Apps UI resource)
            </li>
          </ul>

          <p className="mt-4 font-medium text-slate-900">
            MCP Apps UI Resource:
          </p>
          <ul className="mt-2 list-inside list-disc space-y-1">
            <li>
              <code className="rounded bg-slate-100 px-1.5 py-0.5 text-xs">
                ui://azure-maps-server/map-view
              </code>{" "}
              – Interactive Azure Maps JS API v8 control rendered inline
            </li>
          </ul>
        </section>

        <section className="rounded-lg border border-slate-200 bg-white p-5 text-sm text-slate-600 shadow-sm">
          <p className="font-medium text-slate-900">
            Try these prompts:
          </p>
          <ul className="mt-2 space-y-2">
            {[
              "What points of interest are available?",
              "Show me a map of Paris landmarks",
              "Give me an interactive map with all the POIs",
            ].map((prompt) => (
              <li key={prompt}>
                <span className="inline-block rounded-full border border-slate-200 bg-slate-50 px-3 py-1 text-xs text-slate-700">
                  💬 &quot;{prompt}&quot;
                </span>
              </li>
            ))}
          </ul>
        </section>

        <section className="space-y-2">
          <h2 className="text-lg font-medium text-slate-900">
            How it works
          </h2>
          <div className="grid gap-4 sm:grid-cols-3">
            {[
              {
                title: "1. CopilotKit Frontend",
                description:
                  "This Next.js app wraps the page in CopilotKitProvider and renders a CopilotSidebar for the chat UI.",
              },
              {
                title: "2. CopilotKit Runtime",
                description:
                  "The /api/copilotkit route uses @copilotkit/runtime with MCPAppsMiddleware to proxy tool calls to the MCP server.",
              },
              {
                title: "3. MCP Server",
                description:
                  "The .NET MCP server exposes Azure Maps tools and a ui:// resource for inline interactive maps.",
              },
            ].map((card) => (
              <article
                key={card.title}
                className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm"
              >
                <h3 className="text-sm font-semibold text-slate-900">
                  {card.title}
                </h3>
                <p className="mt-1 text-xs text-slate-500">
                  {card.description}
                </p>
              </article>
            ))}
          </div>
        </section>
      </main>

      <CopilotSidebar
        defaultOpen={true}
        width="45%"
        threadId="azure-maps-demo"
      />
    </div>
  );
}

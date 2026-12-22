import { fileURLToPath } from "node:url";

import { defineSukuConfig } from "@code4mk-dev/mcp-suku-vite";
import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";

export default defineSukuConfig({
  // Resource URIs are ui://<name>/<entry>; the C# tools name the same strings in [McpAppUi].
  // Fixed, not a scaffold placeholder: `dotnet new` leaves it alone. It is baked into the built
  // bundles under src/DotnetMcpTemplate/ui, whose filenames carry a hash of that content, so
  // renaming it here means rebuilding with `pnpm build` and committing the result.
  name: "dotnetmcptemplate-slug",

  // The server serves the build from src/DotnetMcpTemplate/ui, manifest and all. Commit what it writes.
  build: { outDir: "../src/DotnetMcpTemplate/ui" },

  // Entries are discovered from src/tools/*/index.tsx: one per tool that opens a UI.
  mock: {
    enabled: "dev",
    // `fixtures` is left unset so discovery runs: src/mocks/index.ts is
    // shared, and src/tools/<entry>/mocks.ts overrides it per entry.
    // Setting it here would pin one module for every entry.
    latency: [120, 400],
  },

  vite: {
    plugins: [react(), tailwindcss()],
    /*
     * `@` means this project's `src`, so a tool three directories deep
     * imports `@/shared/ui.jsx` rather than counting dots.
     *
     * The path is absolute, resolved from this file. It has to be: Suku
     * builds each entry with Vite's root set to a staging directory under
     * `node_modules/.suku`, so a relative alias would be resolved against
     * that directory and point at nothing.
     */
    resolve: { alias: { "@": fileURLToPath(new URL("./src", import.meta.url)) } },
  },
});

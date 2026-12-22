import { fileURLToPath } from "node:url";

import { defineSukuConfig } from "@code4mk-dev/mcp-suku-vite";
import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";

export default defineSukuConfig({
  // Resource URIs are ui://<name>/<entry>; the C# tools name the same strings in [McpAppUi].
  // Fixed and deliberately generic: every scaffolded project serves ui://mcp-app/<entry>. The name
  // must stay clear of `dotnet new`, which rewrites the source name in any casing, so a name built
  // from the template name would be rewritten in the bundle text while the filenames kept their old
  // content hashes. It is baked into the build under src/DotnetMcpTemplate/ui, so renaming it here
  // means running `pnpm build` and committing the result.
  name: "mcp-app",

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

    /*
     * Vite's own build options, not suku's `build` above (that one only takes outDir).
     *
     * zod ships `/*#__PURE__*\/` comments in positions Rollup will not read, and says so once per
     * module per entry. Nothing here can fix a dependency's comments, so the warning is noise that
     * buries real ones. Both halves of the condition matter: the code alone would also silence the
     * same mistake in our own src/, and the path alone would silence real dependency problems.
     */
    build: {
      rollupOptions: {
        onwarn(warning, warn) {
          if (warning.code === "INVALID_ANNOTATION" && warning.id?.includes("/node_modules/")) return;
          warn(warning);
        },
      },
    },
  },
});

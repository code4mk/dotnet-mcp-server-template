# Build from the repository root:
#   docker build -f docker/Dockerfile -t dotnetmcptemplate-image .

# ---------- ui (optional): builds the MCP Apps when mcp-app/package.json exists ----------
FROM node:22-alpine AS ui
WORKDIR /repo
COPY mcp-app/ mcp-app/
COPY src/DotnetMcpTemplate/ui/ src/DotnetMcpTemplate/ui/
RUN if [ -f mcp-app/package.json ] && [ -f mcp-app/pnpm-lock.yaml ]; then \
      corepack enable && cd mcp-app && pnpm install --frozen-lockfile && pnpm run build; \
    else echo "No UI lockfile: using the committed MCP Apps build"; fi

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/DotnetMcpTemplate/DotnetMcpTemplate.csproj src/DotnetMcpTemplate/
RUN dotnet restore src/DotnetMcpTemplate/DotnetMcpTemplate.csproj
COPY src/ src/
COPY --from=ui /repo/src/DotnetMcpTemplate/ui/ src/DotnetMcpTemplate/ui/
RUN dotnet publish src/DotnetMcpTemplate/DotnetMcpTemplate.csproj -c Release --no-restore -o /app /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV APP_PORT=8080 DOTNET_RUNNING_IN_CONTAINER=true
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "DotnetMcpTemplate.dll"]

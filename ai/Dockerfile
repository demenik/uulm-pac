# Build context is the monorepo root (see docker-compose.yml), since the AI client
# now references the shared library as a local project instead of a NuGet package.
# === Stage 1: Build ===
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["ai/PomomonAI/PomomonAI.csproj", "ai/PomomonAI/"]
COPY ["shared/PomomonShared/PomomonShared.csproj", "shared/PomomonShared/"]

RUN dotnet restore "ai/PomomonAI/PomomonAI.csproj"

COPY ai/ ai/
COPY shared/ shared/
RUN dotnet publish "ai/PomomonAI/PomomonAI.csproj" -c Release -o /app/publish /p:UseAppHost=false

# === Stage 2: Runtime ====
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .
COPY ai/weights /weights

ENTRYPOINT [ "dotnet", "PomomonAI.dll" ]

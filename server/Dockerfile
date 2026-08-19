# Build context is the monorepo root (see docker-compose.yml), since the server
# now references the shared library as a local project instead of a NuGet package.
# === Stage 1: Build ===
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["server/PomomonServer/PomomonServer.csproj", "server/PomomonServer/"]
COPY ["shared/PomomonShared/PomomonShared.csproj", "shared/PomomonShared/"]

RUN dotnet restore "server/PomomonServer/PomomonServer.csproj"

COPY server/ server/
COPY shared/ shared/
RUN dotnet publish "server/PomomonServer/PomomonServer.csproj" -c Release -o /app/publish /p:UseAppHost=false

# === Stage 2: Runtime ====
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

EXPOSE 1992
RUN mkdir /config
COPY --from=build /app/publish .

ENTRYPOINT [ "dotnet", "PomomonServer.dll" ]

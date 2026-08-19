# === Stage 1: Build ===
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["PomomonAI/PomomonAI.csproj", "PomomonAI/"]
COPY ["nuget.config", "./"]

RUN dotnet restore "PomomonAI/PomomonAI.csproj"

COPY . .
RUN dotnet publish "PomomonAI/PomomonAI.csproj" -c Release -o /app/publish /p:UseAppHost=false

# === Stage 2: Runtime ====
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .
COPY weights /weights

ENTRYPOINT [ "dotnet", "PomomonAI.dll" ]

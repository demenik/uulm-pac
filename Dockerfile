# === Stage 1: Build ===
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["PomomonServer/PomomonServer.csproj", "PomomonServer/"]
COPY ["nuget.config", "./"]

RUN dotnet restore "PomomonServer/PomomonServer.csproj"

COPY . .
RUN dotnet publish "PomomonServer/PomomonServer.csproj" -c Release -o /app/publish /p:UseAppHost=false

# === Stage 2: Runtime ====
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

EXPOSE 1992
RUN mkdir /config
COPY --from=build /app/publish .

ENTRYPOINT [ "dotnet", "PomomonServer.dll" ]

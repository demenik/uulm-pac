# === Stage 1: Build ===
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["PomomonServer.slnx", "./"]
COPY ["PomomonServer/PomomonServer.csproj", "PomomonServer/"]

RUN dotnet restore "PomomonServer.slnx"

COPY . .
RUN dotnet publish "PomomonServer/PomomonServer.csproj" -c Release -o /app/publish /p:UseAppHost=false

# === Stage 2: Runtime ====
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

EXPOSE 3000
RUN mkdir /config
COPY --from=build /app/publish .

ENTRYPOINT [ "dotnet", "PomomonServer.dll" ]

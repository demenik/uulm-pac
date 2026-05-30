# === Stage 1: Build ===
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["PomomonServer/PomomonServer.csproj", "PomomonServer/"]

ARG GITLAB_USER=gitlab-ci-token
ARG GITLAB_TOKEN=""

# Local Development
COPY ["nuget.confi[g]", "./"]

# CI/CD
RUN if [ -n "$GITLAB_TOKEN" ]; then \
    dotnet nuget add source "https://gitlab.uni-ulm.de/api/v4/projects/14133/packages/nuget/index.json" --name "GitLab" --username "$GITLAB_USER" --password "$GITLAB_TOKEN" --store-password-in-clear-text; \
    fi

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

# Pomomon Arena Champions Server

![coverage report](https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/server/badges/dev/coverage.svg)

Dies ist die Server-Komponente für **Pomomon Arena Champions** von Team 04.

## Repository klonen

Diese Repository nutzt ein **Git Submodule**, um die JSON-Schemata vom Standard-Repo zu nutzen.
Daher **muss** die Repo rekursiv geklont werden:

```bash
git clone --recursive https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/server
```

Falls bereits normal geklont wurde, ist es möglich das Submodule nachträglich zu initialisieren:

```bash
git submodule update --init --recursive
```

> **Hinweis**: Wenn sich die Schemata im Standard-Repo ändern, aktualisiere mit `git submodule update --remote`

## Docker Deployment

Der Server läuft headless und wird als Docker-Image bereitgestellt.

### Konfigurationsdateien

Der Server benötigt eine Board- und eine Partie-Konfiguration. Die JSON-Dateien müssen
über ein Docker-Volume in `/config` gemountet werden:

- `/config/board.json` ([Beispiel](standard-repo/configurations/board-example.json))
- `/config/match.json` ([Beispiel](standard-repo/configurations/match-example.json))

### Starten mit Docker Compose (Empfohlen)

Diese `docker-compose.yml` nutzt das Docker-Image aus der GitLab Registry.
Der `config` Ordner muss im gleichem Verzeichnis existieren.

```yml
services:
  pomomon-server:
    image: gitlab.uni-ulm.de:5050/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/server:latest
    container_name: pomomon-server
    ports:
      - "3000:3000"
    volumes:
      - ./config:/config:ro
    restart: unless-stopped
```

Danach kann man ihn mit `docker compose up` starten.

> **Tipp**: Nutze `docker compose up -d` um den Server im Hintergrund auszuführen.

### Starten mit `docker run`

Diese Befehle nutzen die von der Gitlab CI/CD gebauten Images.

```bash
# Production Image (Main-Branch)
docker run -d \
  -p 3000:3000 \
  -v ./config:/config \
  gitlab.uni-ulm.de:5050/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/server:latest

# Development Image (Dev-Branch)
docker run -d \
  -p 3000:3000
  -v ./config:/config \
  gitlab.uni-ulm.de:5050/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/server:dev
```

## Entwicklung

##### Server starten

```bash
dotnet run --project PomomonServer/PomomonServer.csproj
```

Oder man nutzt die `docker-compose.yml`:

```bash
docker compose up
```

##### Linting & Code Formatting

```bash
dotnet format
```

##### Tests ausführen

```bash
dotnet test
```

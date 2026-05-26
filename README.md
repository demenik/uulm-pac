# Pomomon Arena Champions Server

![coverage report](https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/server/badges/dev/coverage.svg)

Dies ist die Server-Komponente für **Pomomon Arena Champions** von Team 04.

## Repository klonen

```bash
git clone https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/server
```

oder von der Messe-Repo:

```bash
git clone https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/messe/server/team04-server
```

## Docker Deployment

Der Server läuft headless und wird als Docker-Image bereitgestellt.

### Konfigurationsdateien

Der Server benötigt Board- und eine Partie-Konfiguration. Die JSON-Dateien müssen
über ein Docker-Volume in `/config` gemountet werden:

- `/config/lobby1/board.json` ([JSON-Schema](config/board.schema.json))
- `/config/lobby1/match.json` ([JSON-Schema](config/match.schema.json))

Weitere Konfigpaare können in `/config/lobby2`, `/config/lobby3` usw. erstellt werden.

### Starten mit Docker Compose (Empfohlen)

Diese `docker-compose.yml` nutzt das Docker-Image aus der GitLab Registry.
Der `config` Ordner muss im gleichem Verzeichnis existieren.

```yml
services:
  pomomon-server:
    image: gitlab.uni-ulm.de:5050/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/server:latest
    container_name: pomomon-server
    ports:
      - "1992:1992"
    volumes:
      - ./config:/config:ro
    restart: unless-stopped
```

Danach kann man ihn mit `docker compose up` starten.

> **Tipp**: Nutze `docker compose up -d` um den Server im Hintergrund auszuführen.

Siehe die [Development Compose Datei](docker-compose.yml) für eine Konfigurtion mit einem Chat-Server.

### Starten mit `docker run`

Diese Befehle nutzen die von der Gitlab CI/CD gebauten Images.

```bash
# Production Image (Main-Branch)
docker run -d \
  -p 1992:1992 \
  -v ./config:/config \
  gitlab.uni-ulm.de:5050/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/server:latest

# Development Image (Dev-Branch)
docker run -d \
  -p 1992:1992 \
  -v ./config:/config \
  gitlab.uni-ulm.de:5050/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/server:dev
```

## Entwicklung

##### Geteilte Bibliothek (PomomonShared)

Der Server verwendet die geteilte Bibliothek `PomomonShared`. Um diese herunterladen zu können, musst du dich an der GitLab Package Registry authentifizieren.

Kopiere dazu die `nuget.example.config` in eine `nuget.config` Datei im Root-Verzeichnis des Projekts und ersetze die Platzhalter mit deinem GitLab-Nutzernamen und einem [Personal Access Token](https://gitlab.uni-ulm.de/-/user_settings/personal_access_tokens) mit `read_api` Berechtigung:

```bash
cp nuget.example.config nuget.config
```

Die `nuget.config` wird von Git ignoriert und sollte niemals committed werden.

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

## Lizenz

Dieses Projekt fällt unter die [MIT Lizenz](/LICENSE).

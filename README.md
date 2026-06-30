# Pomomon Arena Champions AI

![coverage report](https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/ki/badges/dev/coverage.svg)

Dies ist die KI-Client-Komponente für **Pomomon Arena Champions** von Team 04.

## Repository klonen

```bash
git clone https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/ki
```

## Docker Deployment

Die KI läuft headless und wird als Docker-Image bereitgestellt.

### CLI Argumente & Umgebungsvariablen

Die KI kann sowohl über Kommandozeilenargumente (CLI) als auch über Umgebungsvariablen konfiguriert werden. Wird beides angegeben, haben Kommandozeilenargumente Vorrang.

| CLI Flag | Environment Variable | Datentyp | Beschreibung | Standardwert |
| :--- | :--- | :---: | :--- | :--- |
| `-u`, `--url` | `SERVER_URL` | `String` | Die WebSocket-URL des Spielservers. | `ws://localhost:1992` |
| `-n`, `--name` | `NAME` | `String` | Der Name der KI im Spiel. | `KI-Team-04` |
| `-c`, `--complexity` | `COMPLEXITY_FACTOR` | `Integer` | Schwierigkeit der KI (Bereich 1 bis 10. `1` = 95ms Berechnzeit, `10` = volle 950ms). | `10` |
| `-r`, `--random` | `RANDOM_MODE` | `Boolean` | Wenn gesetzt, nutzt die KI zufällige legale Züge (ignoriert Complexity). | `false` |
| `-s`, `--session` | `SESSION_ID` | `Guid` | Spezifische Session-ID, der direkt beigetreten werden soll. Falls angegeben, wird die KI nach Ende der Runde terminieren. | *Automatische Auswahl* |
| `--weights-folder` | `WEIGHTS_FOLDER` | `String` | Pfad zum Ordner mit Heuristik-Profilen (`balanced.json`, `advantage.json`, `comeback.json`). | `-` (Default Werte aus `weights` aus der Repo als Fallback) |
| `-b`, `--benchmark` | - | `String` | Führt lokale Benchmarks aus (`placement`, `movement`, `fighting`, `all`). | - |
| `-a`, `--arena` | - | `String` | Startet lokale Arena-Kämpfe (`baseline` oder `weights`). | - |
| `--arena-board` | - | `String` | Dateipfad zur Board-Konfiguration im Arena-Modus. | `board_3_teams.json` |
| `--arena-ruleset`| - | `String` | Dateipfad zur Match-Konfiguration im Arena-Modus. | `partie_short_duration.json` |

### Starten mit Docker Compose (Empfohlen)

Diese `docker-compose.yml` nutzt das Docker-Image aus der GitLab Registry.

```yml
services:
  pomomon-ai:
    image: gitlab.uni-ulm.de:5050/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/ki:latest
    container_name: pomomon-ai
    environment:
      SERVER_URL: "ws://host.docker.internal:1992"
      NAME: "KI-Team-04"
      COMPLEXITY_FACTOR: 10
    extra_hosts:
      - "host.docker.internal:host-gateway"
    restart: unless-stopped
```

Danach kann man sie mit `docker compose up` starten.

> **Tipp**: Nutze `docker compose up -d` um die KI im Hintergrund auszuführen.

Siehe die [Development Compose Datei](docker-compose.yml) für eine lokale Konfiguration.

### Starten mit `docker run`

Diese Befehle nutzen die von der GitLab CI/CD gebauten Images.

```bash
# Production Image (Main-Branch)
docker run -d \
  -e SERVER_URL="ws://host.docker.internal:1992" \
  -e NAME="KI-Team-04" \
  -e COMPLEXITY_FACTOR=10 \
  --add-host=host.docker.internal:host-gateway \
  gitlab.uni-ulm.de:5050/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/ki:latest

# Development Image (Dev-Branch)
docker run -d \
  -e SERVER_URL="ws://host.docker.internal:1992" \
  -e NAME="KI-Team-04" \
  -e COMPLEXITY_FACTOR=10 \
  --add-host=host.docker.internal:host-gateway \
  gitlab.uni-ulm.de:5050/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/ki:dev
```

## Entwicklung

##### Geteilte Bibliothek (PomomonShared)

Die KI verwendet die geteilte Bibliothek [PomomonShared](https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/shared). Die Paketquelle (GitLab Package Registry) ist in der [`nuget.config`](/nuget.config) konfiguriert. Das NuGet Paket wird beim Ausführen von `dotnet restore` oder `dotnet build` automatisch heruntergeladen.

##### KI starten

```bash
dotnet run --project PomomonAI/PomomonAI.csproj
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

Siehe auch [Lizenzen Dritter](/THIRD-PARTY-NOTICES.md).

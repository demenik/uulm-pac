# Pomomon Arena Champions AI

![coverage report](https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/ki/badges/dev/coverage.svg)

Dies ist die KI-Client-Komponente für **Pomomon Arena Champions** von Team 04.

## Repository klonen

```bash
git clone https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/ki
```

## Docker Deployment

Die KI läuft headless und wird als Docker-Image bereitgestellt.

### Konfiguration (Umgebungsvariablen)

Die KI hält sich exakt an die Vorgaben des Standardkomitees für Umgebungsvariablen:

| Environment Variable | Datentyp | Beschreibung | Standardwert |
| :--- | :---: | :--- | :--- |
| `SERVER_URL` | String | Die WebSocket-URL des Spielservers. | `ws://localhost:1992` |
| `NAME` | String | Der Name der KI im Spiel. | `KI-Team-04` |
| `COMPLEXITY_FACTOR` | Integer | Schwierigkeit der KI (Bereich 1 bis 10. `1` = zufällig, `10` = stärkster Algorithmus). | `10` |
| `WEIGHTS_FOLDER` | String | Pfad zum Ordner mit Heuristik-Profilen (`balanced.json`, `advantage.json`, `comeback.json`). Über CLI auch als `--weights-folder` nutzbar. | `leer` |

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

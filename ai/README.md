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
| `-u`, `--url` | `SERVER_URL` | `String` | Die WebSocket-URL des Spielservers. | `wss://pac-server.de:443` |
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

## Heuristik & Gewichte (Weights)

Die KI nutzt den Monte-Carlo-Tree-Search (MCTS) Algorithmus und bewertet Spielzustände anhand einer Heuristik. Diese Heuristik wird durch Gewichte gesteuert.

Es gibt drei Profile (`balanced.json`, `advantage.json`, `comeback.json`), zwischen denen die KI im Spiel dynamisch wechselt, je nachdem, ob sie gerade gewinnt oder verliert.

### Dynamische Skalierung
Einige Gewichte sind nicht starr, sondern skalieren dynamisch anhand der Werte aus der aktuellen Match-Config des Servers (die Basis für das Tuning ist ein Income von 10).
- **Tiles & Farms:** Die Gewichtungen für Felder (`Tiles`) und Farmen (`Farms`) werden proportional zum konfigurierten `incomeTile` bzw. `incomeFarm` skaliert. Wenn z.B. das `incomeTile` in der Config auf 20 gesetzt wird, rechnet die KI den `Tiles`-Wert doppelt so stark.
- **Starvation (Verhungern):** Die Strafe für fehlende Beeren wird pro **fehlender Beere** berechnet. Wenn die Config den Hunger eines Poms von 2 auf 4 anhebt, verdoppelt sich automatisch der Penalty pro Pom, da 4 Beeren fehlen statt 2.
- **Arenen (Lategame-Dominanz):** Der Wert von Arenen skaliert quadratisch mit dem Anteil der gehaltenen Arenen (`1.0 + (eigene_Arenen / Gesamt_Arenen) * baseMultiplier`). Da der Bonus mit dem `baseMultiplier` (Rundenfortschritt) multipliziert wird, ist er in den ersten Runden fast null (um suizidale Arena-Rushes in Runde 1 zu verhindern) und wächst zum Late-Game hin (Runde 15+) auf das volle Ausmaß heran.

### Die Gewichte
- **`Arenas`**: Grundwert für jede kontrollierte Arena. Skaliert dynamisch nach oben, je mehr Anteile aller Arenen auf dem Feld der Spieler hält, und gewinnt zum Late-Game hin an Bedeutung. Forciert die Win-Condition ("Most Arenas Controlled") sanft, ohne harte Sprünge ("Horizon-Effekt") zu verursachen.
- **`Tiles`**: Wert für jedes normale Feld (skaliert dynamisch mit Income).
- **`Farms`**: Wert für jede Farm (skaliert dynamisch mit FarmBonus-Income).
- **`Poms`**: Belohnung für den prozentualen Anteil an Poms auf dem Feld.
- **`Starvation`**: Strafe **pro fehlender Beere**. Sollte so gebalanced sein, dass der Score-Verlust für verhungernde Poms auf normalen Feldern den Gewinn übersteigt, die KI aber Poms opfern darf, um eine wichtige Arena einzunehmen (da diese mehr Score gibt).
- **`Dist`**: Belohnung, wenn Poms nah an (ungesicherten) Arenen oder feindlichen Poms stehen. Zieht die Poms zur Action.
- **`Terrain`**: Belohnung, wenn Poms auf für sie vorteilhaftem Terrain stehen.
- **`TypeAdv`**: Belohnung für Typen-Vorteile (Wasser > Feuer, etc.) gegenüber nahen Feinden.
- **`K`**: Normalisierungs-Konstante (meist `1000.0`). Dämpft die Differenz zwischen dem eigenen Score und dem besten Feind, um extreme Ausschläge abzufedern.
- **`SecuredArena`**: Extremer Bonus für gesicherte Arenen (ohne Feinde im `SecuredArenaRadius`). Wächst quadratisch mit dem Fortschritt (Sweep-Progress), d.h. die letzte fehlende Arena für den Sieg gibt exponentiell mehr Punkte als die erste.
- **`SecuredArenaRadius`**: Wie viele Tiles Abstand ein Feind haben muss, damit eine Arena als "gesichert" gilt.
- **`KillBonus`**: Extra-Punkte, wenn Gegner kurz vor der Eliminierung stehen. Zieht die KI an geschwächte Spieler.
- **`MaxRelevantPoms`**: Schwellenwert (Anzahl Poms), ab dem ein Gegner als "fast eliminiert" gilt und den `KillBonus` auslöst.

### Tuning-Tipps
- Wenn die KI zu viele Poms kauft, die am Ende der Runde verhungern: `Starvation`-Wert leicht erhöhen.
- Wenn die KI zu passiv ist und schwache Gegner nicht ausschaltet: `KillBonus` erhöhen oder `MaxRelevantPoms` anpassen.
- Wenn die KI ihre Arenen nicht konsequent besetzt/verteidigt: `SecuredArena` erhöhen.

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

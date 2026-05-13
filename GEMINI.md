# Pomomon Arena Champions Server - Project Context

## Overview
This is the backend server for **Pomomon Arena Champions**, a turn-based multiplayer game developed by Team 04. It is built using **ASP.NET Core (NET 10.0)** and utilizes **WebSockets** for real-time game communication.

The server handles lobby management, game logic, and session persistence (including reconnection support via tokens). It follows a modular architecture with a clear separation between networking, game models, and services.

### Key Technologies
- **Language:** C#
- **Framework:** ASP.NET Core (WebSockets)
- **Runtime:** .NET 10.0
- **Testing:** xUnit, Moq, Microsoft.AspNetCore.Mvc.Testing
- **Infrastructure:** Docker, Docker Compose, Nix (for development environment)
- **Serialization:** System.Text.Json

## Directory Structure
- `PomomonServer/`: Main application source code.
    - `Network/`: WebSocket handling, session management, and handshake logic.
    - `Lobby/`: Logic for the pre-game lobby phase.
    - `Ingame/`: Core game logic during the match.
        - `Phases/`: Implementation of round phases (Supply, Placement, Movement, Fighting).
        - `States/`: State management for the board, territories, and player teams.
    - `Models/`: Data contracts, DTOs, and message parsing logic.
    - `Services/`: Configuration management and validation.
    - `Tools/`: Utilities like logging and schema generation.
- `PomomonServer.Tests/`: Unit and integration tests.
- `config/`: Configuration files for board layouts and match rules.
- `lastenheft.md`: The official requirement specification (Software Requirements Specification).

## Core Mandate: Requirements
Always refer to **`lastenheft.md`** for detailed game rules, requirements, and architectural constraints. It is the primary source of truth for the project's functional and non-functional specifications.

### Lastenheft - Table of Contents (Inhaltsverzeichnis)
Use this TOC to find the relevant sections in `lastenheft.md`:

- 1 Produkt und Einsatzszenarien
   - 1.1 Komponenten und Architektur
   - 1.2 Anwendungssprache, Implementierungssprache und Dokumentationssprache
   - 1.3 Programmiersprachen und Technologien
   - 1.4 Plattformen
   - 1.5 Netzwerkkommunikation
   - 1.6 Format für Board- und Partie-Konfigurationsdateien
- 2 Spielregeln von Pomomon Arena Champions
   - 2.1 Spielende und Spielziel
   - 2.2 Siegesbedingungen
   - 2.3 Trainer*innen
   - 2.4 Poms
   - 2.5 Landkarte und Gebiete
   - 2.6 Runden und Spielphasen
      - 2.6.1 Versorgungsphase
      - 2.6.2 Aufstellungsphase
      - 2.6.3 Bewegungsphase
      - 2.6.4 Kampfphase
      - 2.6.5 Berechnung eines Kampfes zwischen zwei Teams
      - 2.6.6 Abschlussphase
- 3 Zusätzliche Inhalte von Pomomon Arena Champions
   - 3.1 Lobby & Ablauf
   - 3.2 Chat
- 4 Funktionalität von Komponenten
   - 4.1 Server
   - 4.2 User-Client
   - 4.3 KI-Client
   - 4.4 Editor
      - 4.4.1 Partie-Konfiguration
      - 4.4.2 Board-Konfiguration
- 5 Vorgaben zum Entwicklungsprozess
   - 5.1 Begleitveranstaltung
   - 5.2 Moodle
   - 5.3 Git und Gitlab
   - 5.4 Qualitätssicherung und Code-Analyse
   - 5.5 Docker
   - 5.6 Tutorien und die Rolle der Tutorierenden
   - 5.7 Agiler Entwicklungsprozess
   - 5.8 Dokumentation
   - 5.9 Standardkomitee
   - 5.10 Messe
   - 5.11 Turnier
   - 5.12 Highscore und Preise
   - 5.13 Kriterien für die Abnahme

## Building and Running

### Development Environment
Ensure .NET 10.0 SDK is installed.

### Key Commands
- **Run Server:** `dotnet run --project PomomonServer/PomomonServer.csproj`
- **Run Tests:** `dotnet test`
- **Format Code:** `dotnet format`
- **Generate JSON Schemas:** `dotnet run --project PomomonServer/PomomonServer.csproj -- --generate-schemas` (This also runs automatically after Debug builds).
- **Docker Compose:** `docker compose up` (Builds and starts the server with local configuration).

## Development Conventions

### Coding Style & Standards
- **Implicit Usings & Nullable:** Enabled globally. Always handle potential nulls explicitly.
- **Documentation:** Use XML documentation comments (`///`) for all public classes and methods.
- **Logging:** Use the custom `Log` tool (Serilog wrapper) for consistent logging across the application.
- **JSON Schemas:** The server is the source of truth for communication schemas. Any change to message models should be reflected in the generated schemas.

### Networking Protocol
- **Strong Typing:** All messages must be wrapped in `BaseMessage<T>`.
- **Directional Safety:** `MessageExtensions` enforces which messages the server is allowed to send and which it expects to receive. Do not bypass these checks unless for unit testing.
- **Reconnection:** Use the provided `ReconnectToken` and `PlayerId` to handle client disconnections gracefully.

### Testing Practices
- **Isolation:** Use `Moq` for service dependencies.
- **Integration:** Use `Microsoft.AspNetCore.Mvc.Testing` to test the full WebSocket handshake and session lifecycle.
- **Coverage:** Aim for high coverage of the networking and game logic layers.

## Configuration
The server requires `board` and `match` configurations to be present in the `/config` directory (or `./config` relative to the project root in Development).
- **Board Config:** Defines the map, tile types, and player slots.
- **Match Config:** Defines game rules (e.g., turn times, supply limits).

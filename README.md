# Pomomon Arena Champions Shared Library

![coverage report](https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/shared/badges/dev/coverage.svg)

Dies ist die geteilte C#-Bibliothek (**Shared Library**) für **Pomomon Arena Champions** von Team 04.
Sie enthält alle geteilten Datenmodelle (DTOs), Konfigurationen, Spiel-Primitive und Hilfswerkzeuge, die sowohl vom Server als auch von den C#-Clients (User-Client, KI-Client) verwendet werden.

## Repository klonen

Da dieses Repository das Standard-Wiki als Git-Submodule (unter `standard-wiki/`) einbindet, sollte es mit dem `--recurse-submodules` Flag geklont werden:

```bash
git clone --recurse-submodules https://gitlab.uni-ulm.de/softwaregrundprojekt/2025-2026/gruppenprojekt/group-04/shared
```

### Submodule nachträglich laden oder updaten

Falls du das Repository bereits ohne Submodules geklont hast oder das Wiki auf den neuesten Stand bringen möchtest, führe im Root-Verzeichnis diesen Befehl aus:

```bash
git submodule update --init --remote
```

## Integration in andere Projekte

Die Library wird als NuGet-Paket über die GitLab Package Registry bereitgestellt.

Aus Sicherheitsgründen sollte der Authentifizierungs-Token **niemals** im Klartext über die CLI registriert oder in Git comitted werden. Empfohlen wird die Verwendung einer lokalen, git-ignorierten `nuget.config` im konsumierenden Projekt.

### 1. Lokale `nuget.config` erstellen

Erstelle im Root-Verzeichnis deines konsumierenden Projekts (z. B. Server oder Client) eine Datei namens `nuget.config` mit folgendem Inhalt:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="PomomonSharedRegistry" value="https://gitlab.uni-ulm.de/api/v4/projects/14133/packages/nuget/index.json" />
  </packageSources>
  <packageSourceCredentials>
    <PomomonSharedRegistry>
      <add key="Username" value="GITLAB_BENUTZERNAME" />
      <add key="ClearTextPassword" value="PERSONAL_ACCESS_TOKEN" />
    </PomomonSharedRegistry>
  </packageSourceCredentials>
</configuration>
```

**Ersetze die Platzhalter:**
- `Username`: Dein GitLab-Benutzername.
- `ClearTextPassword`: Ein [GitLab Personal Access Token](https://gitlab.uni-ulm.de/-/user_settings/personal_access_tokens) mit dem Scope `read_api`.

> **Sicherheitshinweis**: Füge `nuget.config` in der `.gitignore`-Datei des Projekts hinzu, um zu verhindern, dass Tokens aus Versehen comitted werden!

> **Tipp**: Für automatisierte Builds in der CI/CD-Pipeline kann als `Username` der Wert `"gitlab-ci-token"` und als `ClearTextPassword` die Variable `${CI_JOB_TOKEN}` verwendet werden.

### 2. Paket referenzieren

Füge die Paket-Referenz in der `.csproj` der konsumierenden Anwendung hinzu:

```xml
<ItemGroup>
  <PackageReference Include="PomomonShared" Version="1.0.0" />
</ItemGroup>
```

Oder installiere das Paket über die CLI:

```bash
dotnet add package PomomonShared --version 1.0.0
```

## Feature-Übersicht

### 1. DTOs und Netzwerk-Nachrichten (`PomomonShared.Models`)
Enthält alle Klassen zur Definition des Netzwerkprotokolls über WebSockets:
* **Core-Strukturen:** `BaseMessage<T>` und `MessageType` Enums.
* **Payloads:** Alle Nachrichten-Inhalte für Verbindungen, Lobby, Pause-Phasen und die Ingame-Phasen (Supply, Placement, Movement, Fighting, End).

### 2. Spiel-Primitive und Enums
Die Repräsentationen des Spielfelds und der Spielzustände:
* **Klassen:** `Pom`, `Tile`, `Coordinate`.
* **Enums:** `CharacterType`, `PhaseType`, `PlayerRole`.

### 3. Konfigurations-Modelle
Modelle zum Laden und Speichern von Konfigurationsdaten:
* `BoardConfig`: Konfiguration des Spielfelds (Größe, Start-Berries, etc.).
* `MatchConfig`: Einstellungen für Spielregeln (Phasen-Dauer, Rundenzahl, etc.).

### 4. Validierung & Richtungssicherheit (`NetworkRole`)
Die `MessageExtensions` bieten eine globale Validierung auf Basis der aktuellen Rolle:
* **NetworkRole**: Bestimmt, ob die ausführende Komponente ein `Server` oder ein `Client` ist.
* **Konfiguration**:
  ```csharp
  // Beim Start des Servers:
  MessageExtensions.Role = NetworkRole.Server;

  // Beim Start des Clients:
  MessageExtensions.Role = NetworkRole.Client;
  ```
* **Methoden**:
  - `ToMessage<T>()`: Kapselt Nutzdaten in eine `BaseMessage<T>` und prüft, ob die Nachricht in Senderichtung erlaubt ist.
  - `ParseMessage()`: Deserialisiert JSON und stellt sicher, dass die Nachricht in Empfangsrichtung erlaubt ist.
  - `UncheckedToMessage<T>()` / `UncheckedParseMessage()`: Für Tests oder interne Umgehungen ohne Richtungskontrolle.

### 5. JSON-Schema-Generator (`PomomonShared.Tools`)
Die Shared Library enthält das Tool `SchemaGenerator` zur automatischen Generierung der JSON-Schemas für Konfigurationsdateien und das Netzwerkprotokoll.
* **Aufruf**:
  ```csharp
  // Generiert alle Schemas im Standardpfad (../config)
  SchemaGenerator.GenerateAll();

  // Generiert alle Schemas an einem benutzerdefinierten Pfad
  SchemaGenerator.GenerateAll("/pfad/zu/den/schemas");
  ```
* **Generierte Schemas**:
  - `board.schema.json`: Schema für Spielfeld-Konfigurationen.
  - `game.schema.json`: Schema für Spielregeln.
  - `message.schema.json`: Schema für das WebSocket-Nachrichtenprotokoll.

## Entwicklung

##### Library & Tests bauen

```bash
dotnet build
```

##### Tests ausführen

```bash
dotnet test
```

##### Code formatieren und prüfen

```bash
dotnet format
```

## Lizenz

Dieses Projekt fällt unter die [MIT Lizenz](LICENSE).

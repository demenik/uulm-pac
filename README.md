# Pomomon Arena Champions - Team 04

This repository archives the **Server**, **AI Client**, and **Shared Library** built by Team 04
for **Pomomon Arena Champions**, a turn-based multiplayer strategy game developed during the
*Softwaregrundprojekt* ("SoPra", software engineering basics project) at Ulm University,
2025/2026.

It combines three previously separate repositories into one. All three components were
originally hosted on the university's internal GitLab instance; this repo is a snapshot of the
`dev` branch of each, published here to showcase the work outside of that private instance.

## The Game

Pomomon Arena Champions is a distributed, round-based strategy game for 2-6 players (plus any
number of spectators), loosely inspired by the "collect and battle creatures" genre without
reusing any of its names or artwork. Components communicate exclusively with a central server
over **WebSocket**, exchanging **JSON** messages according to a protocol shared across all
teams' implementations.

Players place and move creatures ("Poms") across a tile-based board, feed them berries so they
don't starve, exploit type advantages in fights, and compete to control the most **Arenas** on
the board before the round limit runs out.

The full course specification defined four components per team: a **Server**, a **User Client**
(GUI), an **AI Client**, and an **Editor** for board/match configs, built so that any team's
component could be combined with any other team's. Team 04 chose to build the **Server**; the
**Editor** was provided by another team at the course's "Messe" (fair). This archive contains
the Server, the headless AI Client, and the C# library shared between them.

## Repository Structure

| Path | Component | Description |
| :--- | :--- | :--- |
| [`server/`](server/README.md) | Game Server | Manages lobbies and match state, and implements the game rules. |
| [`ai/`](ai/README.md) | AI Client | Headless client that plays autonomously via Monte-Carlo Tree Search (MCTS) and a tunable heuristic. |
| [`shared/`](shared/README.md) | Shared Library | DTOs, network protocol messages, config models, and game primitives used by both the server and the C# clients. |

Each component keeps its own original README, license, Dockerfile, CI config, and (German)
documentation exactly as submitted for the course, see the links above for component-specific
setup and usage instructions.

## Tech Stack

- **C# / .NET 10**, tested with xUnit, formatted with `dotnet format`
- **WebSocket + JSON** for client-server communication
- **Docker** images for the server and AI client, built and pushed via GitLab CI/CD
- **Doxygen** for generated API documentation (checked into each component's `docs/`)
- **Nix flakes** for reproducible dev shells
- Shared game/protocol models via **PomomonShared**, distributed as a private NuGet package
  through the university's GitLab package registry

## Building From This Archive

The server and AI client depend on the `PomomonShared` NuGet package from the university's
private GitLab package registry (configured in each component's `nuget.config`), rather than on
a local project reference to `shared/`. That registry is not publicly reachable, so
`dotnet restore` / `dotnet build` will fail outside the university network unless you have
access to it, republish the package yourself, or rewire the project references to build against
`shared/` directly. The `shared/` component also references a course-wide protocol wiki as a
git submodule (`standard-wiki/`) hosted on the same private GitLab instance, which likewise
won't resolve for external clones. This repo is primarily intended as a showcase of the code and
its history rather than a ready-to-build public project.

## Team

- Dominik Bernroider
- Agapi Saridou
- Baran Sönmez
- Helena Schüssler
- Jana Koerdt

## License

MIT, see [LICENSE](LICENSE). Third-party licenses used by each component are listed in their
respective `THIRD-PARTY-NOTICES.md`.

using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Handles the movement phase logic, specifically validating that Poms only move between adjacent tiles.
/// </summary>
public class MovementPhase : IngamePhase
{
    private readonly HashSet<((int x, int y) from, (int x, int y) to)> _waterRouteLookup;

    /// <summary>
    /// Initializes a new instance of the <see cref="MovementPhase"/> class.
    /// </summary>
    /// <param name="ingame">The ingame orchestrator.</param>
    /// <param name="session">The current session.</param>
    public MovementPhase(IngameClass ingame, Session session)
        : base(ingame, session)
    {
        _waterRouteLookup = new HashSet<((int, int), (int, int))>();
        foreach (var route in session.BoardConfig.WaterRoutes)
        {
            var start = (route[0].X, route[0].Y);
            var end = (route[^1].X, route[^1].Y);

            // Water routes are bi-directional
            _waterRouteLookup.Add((start, end));
            _waterRouteLookup.Add((end, start));
        }
    }

    /// <summary>
    /// Gets the type of this phase
    /// </summary>
    public override PhaseType Type => PhaseType.MOVEMENT_PHASE;

    /// <summary>
    /// Handles incoming messages during the movement phase.
    /// Validates that each requested move is topologically valid.
    /// </summary>
    /// <param name="player"></param>
    /// <param name="payload"></param>
    /// <returns>
    /// True if the message was handled (even if invalid), otherwise false.
    /// </returns>
    public override async Task<bool> HandleMessageAsync(IngamePlayer player, object payload)
    {
        // ignore messages that are not movement-related
        if (payload is not PomMovementData movementData)
            return false;

        Dictionary<(int x, int y), int> netChanges = new();
        List<Pom> pomsToMove = new();

        // In the movement phase, a new message from a player replaces their previous move requests.
        ClearDeferredActions(player);

        // Validate each move sent by the client
        foreach (var move in movementData.Moves)
        {
            var from = (move.From.X, move.From.Y);
            var to = (move.To.X, move.To.Y);

            // Check if 'from' exists and if 'to' is a neighbor (direct or water route)
            if (
                !Session.BoardConfig.GraphEdges.TryGetValue(from, out var neighbors)
                || !neighbors.Contains(to)
            )
            {
                // If any move is invalid, we clear all movements for this player for safety.
                ClearDeferredActions(player);
                throw new ProtocolViolationException(ErrorCode.INVALID_MOVE_NON_ADJACENT);
            }

            // 2. Water route toll check
            if (_waterRouteLookup.Contains((from, to)))
            {
                if (!player.PaidWaterRoutes.Contains((from, to)))
                {
                    int toll = Session.MatchConfig.Economy.Cost.WaterRoutes;
                    if (player.Berries < toll)
                    {
                        ClearDeferredActions(player);
                        throw new ProtocolViolationException(ErrorCode.INSUFFICIENT_RESOURCES_MOVEMENT);
                    }

                    player.Berries -= toll;
                    player.PaidWaterRoutes.Add((from, to));
                }
            }

            // Pom Existence & Ownership & Location Check
            var pom = Ingame.Board.AllPoms.FirstOrDefault(p => p.PomId == move.PomId);
            if (pom == null)
            {
                throw new ProtocolViolationException(ErrorCode.MOVED_POM_DOESNT_EXIST);
            }

            if (pom.OwnerId != player.Client.PlayerId)
            {
                throw new ProtocolViolationException(ErrorCode.MOVED_POM_DOESNT_EXIST);
            }

            if (pom.X != move.From.X || pom.Y != move.From.Y)
            {
                throw new ProtocolViolationException(ErrorCode.POM_NOT_ON_TERRITORY_MOVE);
            }

            netChanges[from] = netChanges.GetValueOrDefault(from) - 1;
            netChanges[to] = netChanges.GetValueOrDefault(to) + 1;
            pomsToMove.Add(pom);
            // Store the action to be executed later
            AddDeferredAction(
                player,
                async () =>
                {
                    // TODO: Actual game state update for moving a Pom
                    await Task.CompletedTask;
                }
            );
        }

        // Capacity Check
        foreach (var (coords, change) in netChanges)
        {
            if (change <= 0)
                continue;

            if (!Session.BoardConfig.TileMap.TryGetValue(coords, out var tile))
            {
                throw new ProtocolViolationException(ErrorCode.POM_MOVE_INVALID_TILE);
            }

            var currentCount = Ingame.Board.GetTeamSize(coords.x, coords.y, player.Client.PlayerId);

            // Get capacity for the tile type
            if (!Session.MatchConfig.Match.MaxPoms.TryGetValue(tile.Type, out int capacity))
            {
                capacity = Session.MatchConfig.Match.MaxPoms.GetValueOrDefault(TileType.NORMAL, 0);
            }

            if (currentCount + change > capacity)
            {
                throw new ProtocolViolationException(ErrorCode.TERRITORY_POM_CAP_EXCEEDED_MOVEMENT);
            }
        }

        // TODO: Update game state (Move Poms in BoardState and broadcast MOVE_UPDATE)

        return true;
    }
}

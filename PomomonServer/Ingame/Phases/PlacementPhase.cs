using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Handles the placement phase logic, validating budget and territory capacity before queuing actions.
/// </summary>
public class PlacementPhase : IngamePhase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PlacementPhase"/> class.
    /// </summary>
    /// <param name="ingame">The ingame orchestrator.</param>
    /// <param name="session">The current session.</param>
    public PlacementPhase(IngameClass ingame, Session session) : base(ingame, session)
    {
    }

    /// <summary>
    /// Gets the type of this phase
    /// </summary>
    public override PhaseType Type => PhaseType.PLACEMENT_PHASE;

    /// <summary>
    /// Handles incoming placement messages. Validates cost against berry count and capacity per tile.
    /// </summary>
    /// <param name="player"></param>
    /// <param name="payload"></param>
    /// <returns>True if the message was handled, otherwise false.</returns>
    public override async Task<bool> HandleMessageAsync(IngamePlayer player, object payload)
    {
        if (payload is not PomPlacementData placementData)
            return false;

        // 1. Calculate total cost and check budget
        int totalCost = 0;
        foreach (var entry in placementData.Placements)
        {
            totalCost += entry.Amount.Fire * Session.MatchConfig.Poms[PomType.FIRE].Cost;
            totalCost += entry.Amount.Water * Session.MatchConfig.Poms[PomType.WATER].Cost;
            totalCost += entry.Amount.Plant * Session.MatchConfig.Poms[PomType.PLANT].Cost;
        }

        if (player.Berries < totalCost)
        {
            throw new ProtocolViolationException(ErrorCode.INSUFFICIENT_RESOURCES_PLACEMENT);
        }

        // 2. Validate Territory Capacity and Ownership
        foreach (var entry in placementData.Placements)
        {
            var coords = (entry.X, entry.Y);

            // Check if tile exists
            if (!Session.BoardConfig.TileMap.TryGetValue(coords, out var tile))
            {
                throw new ProtocolViolationException(ErrorCode.POM_PLACEMENT_INVALID_TILE);
            }

            // Check Ownership (Only allowed to place on owned territories)
            if (!Ingame.Board.Territories.TryGetValue(coords, out var territoryState) ||
                territoryState.OwnerPlayerId != player.Client.PlayerId)
            {
                if (territoryState.OwnerPlayerId != player.Client.PlayerId)
                {
                    throw new ProtocolViolationException(ErrorCode.PLACEMENT_NOT_ALLOWED_TERRITORY);
                }
            }
            else
            {
                // Territory has no owner yet (and not in BoardState), but should have been assigned during game start
                throw new ProtocolViolationException(ErrorCode.PLACEMENT_NOT_ALLOWED_TERRITORY);
            }

            // Determine the current number of Poms in the target territory.
            // Based on ErrorCode and existing logic, this is a per-player (team) limit.
            int existingPoms = Ingame.Board.GetTeamSize(coords.X, coords.Y, player.Client.PlayerId);
            int requestedPoms = group.Sum(entry => entry.Amount.Fire + entry.Amount.Water + entry.Amount.Plant);

            // Determine the maximum allowed capacity for that territory, including bonuses.
            int maxPoms = GetMaxCapacity(tile);

            int maxPoms = Session.MatchConfig.Match.MaxPoms.GetValueOrDefault(lookupType);

            if (existingPoms + newPoms > maxPoms)
            {
                throw new ProtocolViolationException(ErrorCode.TERRITORY_POM_CAP_EXCEEDED_PLACEMENT);
            }
        }

        // 3. Validation passed -> replace previous placement requests (Atomicity)
        // Since messages are handled one by one per player in IngameClass (due to await),
        // and we clear previous actions, this ensures that only the latest valid request is queued.
        ClearDeferredActions(player);

        // Deduct berries and place poms only at the end of the phase
        AddDeferredAction(player, async () =>
        {
            if (player.Berries >= totalCost)
            {
                player.Berries -= totalCost;

                // TODO: Implement actual Pom placement on the board state
                // This should iterate through placementData.Placements and add the Poms to Ingame.Board
            }
            await Task.CompletedTask;
        });

        return true;
    }

    /// <summary>
    /// Calculates the maximum Pom capacity for a given tile, incorporating bonuses from TileType.
    /// </summary>
    private int GetMaxCapacity(Tile tile)
    {
        // Treat STARTFIELD as NORMAL if not explicitly defined
        var lookupType = tile.Type == TileType.STARTFIELD && !Session.MatchConfig.Match.MaxPoms.ContainsKey(TileType.STARTFIELD)
            ? TileType.NORMAL
            : tile.Type;

        // The MatchConfig contains limits per TileType, which include bonuses for ARENA and BERRYFARM.
        return Session.MatchConfig.Match.MaxPoms.TryGetValue(lookupType, out var limit) ? limit : 0;
    }
}

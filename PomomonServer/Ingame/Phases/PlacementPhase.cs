using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame.Phases;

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
            if (Ingame.Board.Territories.TryGetValue(coords, out var territoryState))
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

            // Check Capacity
            int existingPoms = Ingame.Board.GetTeamSize(entry.X, entry.Y, player.Client.PlayerId);
            int newPoms = entry.Amount.Fire + entry.Amount.Water + entry.Amount.Plant;

            // Treat STARTFIELD as NORMAL if not explicitly defined
            var lookupType = tile.Type == TileType.STARTFIELD && !Session.MatchConfig.Match.MaxPoms.ContainsKey(TileType.STARTFIELD)
                ? TileType.NORMAL
                : tile.Type;

            int maxPoms = Session.MatchConfig.Match.MaxPoms.TryGetValue(lookupType, out var limit) ? limit : 0;

            if (existingPoms + newPoms > maxPoms)
            {
                throw new ProtocolViolationException(ErrorCode.TERRITORY_POM_CAP_EXCEEDED_PLACEMENT);
            }
        }

        // 3. Validation passed -> replace previous placement requests (Atomicity)
        ClearDeferredActions(player);

        // Deduct berries and place poms only at the end of the phase
        AddDeferredAction(player, async () =>
        {
            // Re-check budget just in case of multiple phases/actions (though here it's simple)
            if (player.Berries >= totalCost)
            {
                player.Berries -= totalCost;

                foreach (var entry in placementData.Placements)
                {
                    PlacePoms(player.Client.PlayerId, entry.X, entry.Y, PomType.FIRE, entry.Amount.Fire);
                    PlacePoms(player.Client.PlayerId, entry.X, entry.Y, PomType.WATER, entry.Amount.Water);
                    PlacePoms(player.Client.PlayerId, entry.X, entry.Y, PomType.PLANT, entry.Amount.Plant);
                }
            }
            await Task.CompletedTask;
        });

        return true;
    }

    private void PlacePoms(Guid playerId, int x, int y, PomType type, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Ingame.Board.AddPom(new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = playerId,
                Type = type,
                X = x,
                Y = y
            });
        }
    }
}

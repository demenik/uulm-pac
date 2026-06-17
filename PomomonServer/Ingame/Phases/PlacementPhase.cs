using System.Collections.Concurrent;
using PomomonShared.Models;
using PomomonServer.Network;
using PomomonServer.Ingame.States;

namespace PomomonServer.Ingame;

/// <summary>
/// Handles the placement phase logic, validating budget and territory capacity before queuing actions.
/// </summary>
public class PlacementPhase : IngamePhase
{
    private readonly ConcurrentDictionary<Guid, (PomPlacementData Data, int Cost)> _pendingPlacements = new();
    private readonly List<Pom> _placeUpdatePoms = [];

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
    /// Checks if a specific player has submitted a placement.
    /// </summary>
    public override bool HasSubmittedAction(Guid playerId) => _pendingPlacements.ContainsKey(playerId);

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

        // 2. Aggregate requests by coordinate to validate capacity correctly
        var aggregatedPlacements = placementData.Placements
            .GroupBy(p => (p.X, p.Y))
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount.Fire + p.Amount.Water + p.Amount.Plant));

        // 3. Validate Territory Capacity and Ownership
        foreach (var kvp in aggregatedPlacements)
        {
            var coords = kvp.Key;
            var requestedTotal = kvp.Value;

            // Check if tile exists
            if (!Session.BoardConfig.TileMap.TryGetValue(coords, out var tile))
            {
                throw new ProtocolViolationException(ErrorCode.POM_PLACEMENT_INVALID_TILE);
            }

            // Check Ownership (Only allowed to place on owned territories)
            if (!Ingame.Board.Territories.TryGetValue(coords, out var territoryState) ||
                territoryState.OwnerPlayerId != player.Client.PlayerId)
            {
                throw new ProtocolViolationException(ErrorCode.PLACEMENT_NOT_ALLOWED_TERRITORY);
            }

            // Determine the current number of Poms in the target territory.
            // Based on ErrorCode and existing logic, this is a per-player (team) limit.
            int existingPoms = Ingame.Board.GetTeamSize(coords.X, coords.Y, player.Client.PlayerId);

            // Determine the maximum allowed capacity for that territory, including bonuses.
            int maxPoms = GetMaxCapacity(tile);

            if (existingPoms + requestedTotal > maxPoms)
            {
                throw new ProtocolViolationException(ErrorCode.TERRITORY_POM_CAP_EXCEEDED_PLACEMENT);
            }
        }

        // 4. Validation passed -> replace previous placement requests (Atomicity)
        // Since messages are handled one by one per player in IngameClass (due to await),
        // and we clear previous actions, this ensures that only the latest valid request is queued.
        _pendingPlacements[player.Client.PlayerId] = (placementData, totalCost);

        return true;
    }

    /// <summary>
    /// Executed at the end of the phase duration. Processes all pending placements.
    /// </summary>
    public override async Task OnTimerExpiredAsync()
    {
        await base.OnTimerExpiredAsync();

        foreach (var kvp in _pendingPlacements)
        {
            var playerId = kvp.Key;
            var (placementData, totalCost) = kvp.Value;

            var player = Ingame.GetPlayer(playerId);
            if (player != null && player.SpendBerries(totalCost))
            {
                foreach (var entry in placementData.Placements)
                {
                    var territory = Ingame.Board.GetOrCreateTerritory(entry.X, entry.Y);
                    var team = territory.GetOrCreateTeam(player.Client.PlayerId);

                    AddPomsOfType(team, player.Client.PlayerId, entry.X, entry.Y, PomType.FIRE, entry.Amount.Fire);
                    player.TrackBoughtPoms(PomType.FIRE, entry.Amount.Fire);

                    AddPomsOfType(team, player.Client.PlayerId, entry.X, entry.Y, PomType.WATER, entry.Amount.Water);
                    player.TrackBoughtPoms(PomType.WATER, entry.Amount.Water);

                    AddPomsOfType(team, player.Client.PlayerId, entry.X, entry.Y, PomType.PLANT, entry.Amount.Plant);
                    player.TrackBoughtPoms(PomType.PLANT, entry.Amount.Plant);
                }
            }
        }


        List<BerryInfo> berriesAmountForPlaceUpdate = [];

        foreach (var player in Ingame.Participants)
        {
            int spentInThisPhase = _pendingPlacements.TryGetValue(player.Client.PlayerId, out var placement) 
                ? placement.Cost 
                : 0;

            berriesAmountForPlaceUpdate.Add(new BerryInfo
            {
                PlayerId = player.Client.PlayerId,
                Gained = 0,
                Spent = spentInThisPhase,
                Total = player.Berries
            });
        }

        await Session.BroadcastMessage(new PlaceUpdateData
        {
            Poms = _placeUpdatePoms,
            BerriesAmount = berriesAmountForPlaceUpdate
        });

    }

    private void AddPomsOfType(PlayerTeamState team, Guid ownerId, int x, int y, PomType type, int count)
    {
        for (int i = 0; i < count; i++)
        {
            var addedPom = new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = ownerId,
                Type = type,
                X = x,
                Y = y,
                IsNewThisRound = true
            };
            team.AddPom(addedPom);
            _placeUpdatePoms.Add(addedPom);
        }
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
        return Session.MatchConfig.Match.MaxPoms.GetValueOrDefault(lookupType);
    }
}

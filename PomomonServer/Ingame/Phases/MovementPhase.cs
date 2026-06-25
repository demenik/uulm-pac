using System.Collections.Concurrent;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Handles the movement phase logic. Validates moves during the action period
/// and executes them collectively at the end of the phase.
/// </summary>
public class MovementPhase : IngamePhase
{
    private readonly HashSet<((int x, int y) from, (int x, int y) to)> _waterRouteLookup;

    // Phase-specific storage for intended actions
    private readonly ConcurrentDictionary<Guid, List<(Pom Pom, Coordinate From, Coordinate To)>> _pendingMovements = new();
    private readonly ConcurrentDictionary<Guid, int> _pendingTolls = new();
    private readonly ConcurrentDictionary<Guid, HashSet<((int, int), (int, int))>> _pendingPaidRoutes = new();
    private readonly Random _random = new();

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
    /// Checks if a specific player has submitted movements.
    /// </summary>
    public override bool HasSubmittedAction(Guid playerId) => _pendingMovements.ContainsKey(playerId);

    /// <summary>
    /// Handles incoming movement messages. Validates the entire message before storing intended moves.
    /// A new message from a player replaces their previous move requests.
    /// </summary>
    public override async Task<bool> HandleMessageAsync(IngamePlayer player, object payload)
    {
        if (payload is not PomMovementData movementData)
            return false;

        Guid playerId = player.Client.PlayerId;

        var playerPomsLookup = Ingame.Board.Territories.Values
            .SelectMany(t => t.Teams.TryGetValue(playerId, out var team) ? team.Poms.Values : Enumerable.Empty<Pom>())
            .ToDictionary(p => p.PomId);

        Dictionary<(int x, int y), int> netChanges = new();
        List<(Pom Pom, Coordinate From, Coordinate To)> validatedMoves = new();
        HashSet<Guid> seenPomIds = new();
        int totalToll = 0;
        HashSet<((int, int), (int, int))> newlyPaidRoutes = new();

        // 1. Structural and Ownership Validation
        foreach (var move in movementData.Moves)
        {
            // Ensure each Pom is only moved once per message
            if (!seenPomIds.Add(move.PomId))
            {
                throw new ProtocolViolationException(ErrorCode.REPEAT_ORDERS_FOR_SAME_POM, "You can move a Pom only once per Movement phase.");
            }

            var from = (move.From.X, move.From.Y);
            var to = (move.To.X, move.To.Y);

            if (!Session.BoardConfig.TileMap.ContainsKey(from) || !Session.BoardConfig.TileMap.ContainsKey(to))
            {
                throw new ProtocolViolationException(ErrorCode.POM_MOVE_INVALID_TILE);
            }

            // Adjacency check
            if (!Session.BoardConfig.GraphEdges.TryGetValue(from, out var neighbors) || !neighbors.Contains(to))
            {
                throw new ProtocolViolationException(ErrorCode.INVALID_MOVE_NON_ADJACENT);
            }

            bool isWaterRoute = _waterRouteLookup.Contains((from, to));
            if (move.WaterRoute && !isWaterRoute)
            {
                throw new ProtocolViolationException(ErrorCode.MOVE_NOT_A_WATERROUTE);
            }
            if (!move.WaterRoute && isWaterRoute)
            {
                throw new ProtocolViolationException(ErrorCode.MOVE_REQUIRE_WATERROUTE);
            }

            // Calculate Toll
            if (isWaterRoute)
            {
                if (!player.PaidWaterRoutes.Contains((from, to)) && !newlyPaidRoutes.Contains((from, to)))
                {
                    totalToll += Session.MatchConfig.Economy.Cost.WaterRoutes;
                    newlyPaidRoutes.Add((from, to));
                }
            }

            if (!playerPomsLookup.TryGetValue(move.PomId, out var pom))
            {
                if (Ingame.Board.AllPoms.Any(p => p.PomId == move.PomId))
                {
                    throw new ProtocolViolationException(ErrorCode.POM_NOT_OWNED_BY_PLAYER);
                }
                throw new ProtocolViolationException(ErrorCode.MOVED_POM_DOESNT_EXIST);
            }

            if (pom.X != move.From.X || pom.Y != move.From.Y)
            {
                throw new ProtocolViolationException(ErrorCode.POM_NOT_ON_TERRITORY_MOVE);
            }

            netChanges[from] = netChanges.GetValueOrDefault(from) - 1;
            netChanges[to] = netChanges.GetValueOrDefault(to) + 1;
            validatedMoves.Add((pom, move.From, move.To));
        }

        // 2. Resource Validation (Berries)
        if (player.Berries < totalToll)
        {
            throw new ProtocolViolationException(ErrorCode.INSUFFICIENT_RESOURCES_MOVEMENT);
        }

        // 3. Capacity Validation
        foreach (var (coords, change) in netChanges)
        {
            if (change <= 0) continue;

            if (!Session.BoardConfig.TileMap.TryGetValue(coords, out var tile))
            {
                throw new ProtocolViolationException(ErrorCode.POM_MOVE_INVALID_TILE);
            }

            var currentCount = Ingame.Board.GetTeamSize(coords.x, coords.y, playerId);
            if (!Session.MatchConfig.Match.MaxPoms.TryGetValue(tile.Type, out int capacity))
            {
                capacity = Session.MatchConfig.Match.MaxPoms.GetValueOrDefault(TileType.NORMAL, 0);
            }

            if (currentCount + change > capacity)
            {
                throw new ProtocolViolationException(ErrorCode.TERRITORY_POM_CAP_EXCEEDED_MOVEMENT);
            }
        }

        // 4. Store intended actions (overwrites previous requests from this player)
        _pendingMovements[playerId] = validatedMoves;
        _pendingTolls[playerId] = totalToll;
        _pendingPaidRoutes[playerId] = newlyPaidRoutes;

        return true;
    }

    /// <summary>
    /// Executed at the end of the phase duration. Finalizes all validated movements,
    /// deducts berries, and broadcasts the result.
    /// </summary>
    public override async Task OnTimerExpiredAsync()
    {
        foreach (var playerId in _pendingMovements.Keys)
        {
            var player = Ingame.GetPlayer(playerId);
            if (player == null) continue;

            // Apply Tolls
            player.SpendBerries(_pendingTolls[playerId]); // Should always succeed due to prior validation
            foreach (var route in _pendingPaidRoutes[playerId])
            {
                player.PaidWaterRoutes.Add(route);
            }

            // Execute Movements
            foreach (var (pom, from, to) in _pendingMovements[playerId])
            {
                if (_waterRouteLookup.Contains(((from.X, from.Y), (to.X, to.Y)))) player.TrackSwim();

                Ingame.Board.MovePom(pom, from.X, from.Y, to.X, to.Y);
            }
        }

        var lostPoms = ExecuteTeamZMovement();

        await Session.BroadcastMessage(new MoveUpdateData
        {
            Poms = Ingame.Poms,
            BerriesAmount = Ingame.Participants.Select(p => new BerryInfo
            {
                PlayerId = p.Client.PlayerId,
                Spent = _pendingTolls.GetValueOrDefault(p.Client.PlayerId, 0),
                Gained = 0,
                Total = p.Berries
            }).ToList(),
            LostPoms = lostPoms
        });
    }

    /// <summary>
    /// Gets a random water coordinate from the session's board configuration.
    /// If no water routes are configured, falls back to a random land tile.
    /// </summary>
    /// <param name="session">The game session.</param>
    /// <param name="random">The random number generator.</param>
    /// <returns>A random water coordinate, or a random land coordinate if no water routes exist.</returns>
    public static Coordinate GetRandomWaterPosition(Session session, Random random)
    {
        var waterCoords = session.BoardConfig.WaterRoutes.SelectMany(route => route).ToList();
        if (waterCoords.Count > 0)
        {
            var randomWater = waterCoords[random.Next(waterCoords.Count)];
            return new Coordinate { X = randomWater.X, Y = randomWater.Y };
        }

        // Fallback: Pick a random land coordinate from the board tiles to avoid invalid out-of-bounds (0,0)
        if (session.BoardConfig.Tiles != null && session.BoardConfig.Tiles.Count > 0)
        {
            var randomTile = session.BoardConfig.Tiles[random.Next(session.BoardConfig.Tiles.Count)];
            return new Coordinate { X = randomTile.X, Y = randomTile.Y };
        }

        return new Coordinate { X = 0, Y = 0 };
    }

    /// <summary>
    /// Checks and updates the Team-Z activation status based on the current round.
    /// </summary>
    /// <param name="ingame">The ingame orchestrator.</param>
    /// <param name="session">The game session.</param>
    /// <param name="random">The random number generator.</param>
    public static void CheckTeamZActivation(IngameClass ingame, Session session, Random random)
    {
        int startRound = session.MatchConfig.BlastOffRound;
        if (startRound > 0 && ingame.CurrentRound >= startRound)
        {
            if (!ingame.Board.IsTeamZActive)
            {
                ingame.Board.IsTeamZActive = true;
                ingame.Board.TeamZPosition = GetRandomWaterPosition(session, random);
            }
        }
        else
        {
            ingame.Board.IsTeamZActive = false;
        }
    }

    /// <summary>
    /// Executes the Team-Z movement logic at the end of the movement phase.
    /// Identifies territories with the most Poms, shuffles them if tied,
    /// sequentially "visits" them, and then escapes to a random water field.
    /// </summary>
    private List<Pom> ExecuteTeamZMovement()
    {
        var stolenPoms = new List<Pom>();
        Ingame.Board.LastTeamZRoute = new List<Coordinate>();

        if (!Ingame.Board.IsTeamZActive)
            return stolenPoms;

        int maxPoms = 0;
        var targetTiles = new List<Tile>();

        foreach (var tile in Session.BoardConfig.Tiles)
        {
            int count = Ingame.Board.GetTotalPomsAt(tile.X, tile.Y);

            if (count > maxPoms)
            {
                maxPoms = count;
                targetTiles.Clear();
                targetTiles.Add(tile);
            }
            else if (count == maxPoms && count > 0)
            {
                targetTiles.Add(tile);
            }
        }

        if (maxPoms <= 0)
            return stolenPoms;

        // Shuffle tied territories for a random visiting order
        var visitedTiles = targetTiles.OrderBy(_ => _random.Next()).ToList();

        foreach (var tile in visitedTiles)
        {
            var coord = new Coordinate { X = tile.X, Y = tile.Y };
            Ingame.Board.TeamZPosition = coord;
            Ingame.Board.LastTeamZRoute.Add(coord);

            // Execute theft for this territory
            if (Ingame.Board.Territories.TryGetValue((tile.X, tile.Y), out var territoryState))
            {
                if (territoryState.OwnerPlayerId != null)
                {
                    // Controlled territory: only the owner player loses poms
                    stolenPoms.AddRange(ExecuteTheft(territoryState, territoryState.OwnerPlayerId.Value));
                }
                else
                {
                    // Neutral territory: all trainers present in this territory lose poms
                    var playerIds = territoryState.Teams.Keys.ToList();
                    foreach (var playerId in playerIds)
                    {
                        stolenPoms.AddRange(ExecuteTheft(territoryState, playerId));
                    }
                }
            }
        }

        // Escape back to a random water field after the visits
        Ingame.Board.TeamZPosition = GetRandomWaterPosition(Session, _random);
        return stolenPoms;
    }

    /// <summary>
    /// Executes the Pom theft for a single player's team in the specified territory.
    /// Deducts a percentage of Poms from each PomType (FIRE, WATER, PLANT) and rounds down.
    /// </summary>
    private List<Pom> ExecuteTheft(States.TerritoryState territory, Guid playerId)
    {
        var stolenPoms = new List<Pom>();
        if (territory.Teams.TryGetValue(playerId, out var team))
        {
            float stealPercentage = Session.MatchConfig.KidnappingFactor;

            var pomsByType = new Dictionary<PomType, List<Pom>>();
            foreach (PomType type in Enum.GetValues<PomType>())
            {
                pomsByType[type] = team.Poms.Values.Where(p => p.Type == type).ToList();
            }

            foreach (var kvp in pomsByType)
            {
                PomType type = kvp.Key;
                List<Pom> pomsOfThisType = kvp.Value;
                int count = pomsOfThisType.Count;

                int stealCount = (int)Math.Floor((decimal)count * (decimal)stealPercentage);

                for (int i = 0; i < stealCount && i < pomsOfThisType.Count; i++)
                {
                    stolenPoms.Add(pomsOfThisType[i]);
                    Ingame.Board.RemovePom(pomsOfThisType[i]);
                }
            }
        }
        return stolenPoms;
    }
}

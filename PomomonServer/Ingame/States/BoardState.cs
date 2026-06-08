using System.Collections.Concurrent;
using PomomonShared.Models;

namespace PomomonServer.Ingame.States;

/// <summary>
/// Provides highly efficient, incremental access to the current state of the game board.
/// Manages poms per territory using TerritoryState and PlayerTeamState.
/// This is the single source of truth for Poms in a session.
/// </summary>
public class BoardState
{
    /// <summary>
    /// Maps board coordinates (X, Y) to the state of that territory, which includes all player teams and their Poms.
    /// </summary>
    public readonly ConcurrentDictionary<(int X, int Y), TerritoryState> Territories = new();

    /// <summary>
    /// Gets or sets whether Team-Z is currently active in the match.
    /// </summary>
    public bool IsTeamZActive { get; set; } = false;

    /// <summary>
    /// Gets or sets the current coordinate of Team-Z on the board.
    /// </summary>
    public Coordinate? TeamZPosition { get; set; } = null;

    /// <summary>
    /// Gets or sets the coordinates of the territories visited by Team-Z during the last movement phase.
    /// </summary>
    public List<Coordinate> LastTeamZRoute { get; set; } = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="BoardState"/> class.
    /// Optionally populates the board with an initial list of Poms.
    /// </summary>
    /// <param name="initialPoms">Optional list of Poms to add to the board.</param>
    public BoardState(IEnumerable<Pom>? initialPoms = null)
    {
        if (initialPoms != null)
        {
            AddPoms(initialPoms);
        }
    }

    /// <summary>
    /// Gets all Poms currently present on the board.
    /// </summary>
    public IEnumerable<Pom> AllPoms =>
        Territories.Values.SelectMany(t => t.Teams.Values).SelectMany(team => team.Poms.Values);

    /// <summary>
    /// Adds multiple Poms to the board state.
    /// </summary>
    /// <param name="poms">The Poms to add.</param>
    public void AddPoms(IEnumerable<Pom> poms)
    {
        foreach (var pom in poms)
        {
            AddPom(pom);
        }
    }

    /// <summary>
    /// Returns the total number of Poms from all players at the specified coordinates.
    /// </summary>
    public int GetTotalPomsAt(int x, int y)
    {
        if (Territories.TryGetValue((x, y), out var territory))
        {
            return territory.Teams.Values.Sum(team => team.TotalCount);
        }
        return 0;
    }

    /// <summary>
    /// Returns the total number of Poms owned by a player at the specified coordinates.
    /// </summary>
    public int GetTeamSize(int x, int y, Guid playerId)
    {
        if (Territories.TryGetValue((x, y), out var territory))
        {
            if (territory.Teams.TryGetValue(playerId, out var team))
            {
                return team.TotalCount;
            }
        }
        return 0;
    }

    /// <summary>
    /// Returns the number of Poms of a specific type owned by a player at the specified coordinates.
    /// </summary>
    public int GetTeamByType(int x, int y, Guid playerId, PomType type)
    {
        if (Territories.TryGetValue((x, y), out var territory))
        {
            if (territory.Teams.TryGetValue(playerId, out var team))
            {
                return team.GetCountByType(type);
            }
        }
        return 0;
    }

    /// <summary>
    /// Adds a Pom to the board state.
    /// </summary>
    public void AddPom(Pom pom)
    {
        var territory = GetOrCreateTerritory(pom.X, pom.Y);
        var team = territory.GetOrCreateTeam(pom.OwnerId);
        team.AddPom(pom);
    }

    /// <summary>
    /// Removes a Pom from the board state and cleans up empty structures.
    /// </summary>
    public void RemovePom(Pom pom) => InternalRemove(pom.X, pom.Y, pom.OwnerId, pom.PomId);

    /// <summary>
    /// Moves a Pom from one territory to another, updating both locations.
    /// </summary>
    public void MovePom(Pom pom, int oldX, int oldY, int newX, int newY)
    {
        InternalRemove(oldX, oldY, pom.OwnerId, pom.PomId);

        pom.X = newX;
        pom.Y = newY;

        var targetTerritory = GetOrCreateTerritory(newX, newY);
        var targetTeam = targetTerritory.GetOrCreateTeam(pom.OwnerId);
        targetTeam.AddPom(pom);
    }

    /// <summary>
    /// Retrieves the territory state for the given coordinates, creating it if it doesn't exist.
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <returns></returns>
    public TerritoryState GetOrCreateTerritory(int x, int y)
    {
        return Territories.GetOrAdd((x, y), _ => new TerritoryState());
    }

    /// <summary>
    /// Returns the total number of territories currently owned by the specified player.
    /// </summary>
    /// <param name="playerId">The ID of the player.</param>
    /// <returns>The number of territories owned by the player.</returns>
    public int GetTerritoryCount(Guid playerId) =>
        Territories.Values.Count(t => t.OwnerPlayerId == playerId);

    /// <summary>
    /// Returns the total number of arenas currently owned by the specified player.
    /// </summary>
    /// <param name="playerId">The ID of the player.</param>
    /// <param name="boardConfig">The board configuration to identify arena tiles.</param>
    /// <returns>The number of arenas owned by the player.</returns>
    public int GetArenaCount(Guid playerId, BoardConfig boardConfig) =>
        Territories.Count(kvp =>
            kvp.Value.OwnerPlayerId == playerId
            && boardConfig.TileMap.TryGetValue(kvp.Key, out var tile)
            && tile.Type == TileType.ARENA
        );

    /// <summary>
    /// Returns the total number of berry farms currently owned by the specified player.
    /// </summary>
    /// <param name="playerId">The ID of the player.</param>
    /// <param name="boardConfig">The board configuration to identify arena tiles.</param>
    /// <returns>The number of berry farms owned by the player.</returns>
    public int GetFarmCount(Guid playerId, BoardConfig boardConfig) =>
        Territories.Count(kvp =>
            kvp.Value.OwnerPlayerId == playerId
            && boardConfig.TileMap.TryGetValue(kvp.Key, out var tile)
            && tile.Type == TileType.BERRYFARM
        );

    /// <summary>
    /// Returns the total number of Poms currently owned by the specified player.
    /// </summary>
    /// <param name="playerId">The ID of the player.</param>
    /// <returns>The number of Poms owned by the player.</returns>
    public int GetPomCount(Guid playerId) => AllPoms.Count(p => p.OwnerId == playerId);

    private void InternalRemove(int x, int y, Guid ownerId, Guid pomId)
    {
        var coords = (x, y);
        if (!Territories.TryGetValue(coords, out var territory))
            return;

        if (territory.Teams.TryGetValue(ownerId, out var team))
        {
            team.RemovePom(pomId);


            // Pruning: Remove empty team
            if (team.TotalCount == 0)
            {
                territory.RemoveTeam(ownerId);
            }
        }

        // Pruning: Remove empty territory (must have no owner)
        if (territory.Teams.IsEmpty && territory.OwnerPlayerId == null)
        {
            Territories.TryRemove(coords, out _);
        }
    }
}

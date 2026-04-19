using PomomonServer.Models;

namespace PomomonServer.Ingame
{
    /// <summary>
    /// Provides highly efficient, incremental access to the current state of the game board.
    /// Manages poms per territory using TerritoryState and PlayerTeamState.
    /// </summary>
    public class BoardState
    {
        // Internal structure: (x, y) -> TerritoryState
        private readonly Dictionary<(int X, int Y), TerritoryState> _territories = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="BoardState"/> class and builds the initial state.
        /// </summary>
        /// <param name="ingame">The ingame orchestrator providing the initial Pom list.</param>
        public BoardState(IngameClass ingame)
        {
            Initialize(ingame);
        }

        /// <summary>
        /// Performs the initial setup of the board state from a flat list of Poms.
        /// Should only be called once during game start.
        /// </summary>
        public void Initialize(IngameClass ingame)
        {
            _territories.Clear();
            foreach (var pom in ingame.Poms)
            {
                AddPom(pom);
            }
        }

        /// <summary>
        /// Returns the total number of Poms owned by a player at the specified coordinates.
        /// </summary>
        public int GetTeamSize(int x, int y, Guid playerId)
        {
            if (_territories.TryGetValue((x, y), out var territory))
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
            if (_territories.TryGetValue((x, y), out var territory))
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
            team.AddPom(pom.Type);
        }

        /// <summary>
        /// Removes a Pom from the board state and cleans up empty structures.
        /// </summary>
        public void RemovePom(Pom pom)
        {
            InternalRemove(pom.X, pom.Y, pom.OwnerId, pom.Type);
        }

        /// <summary>
        /// Moves a Pom from one territory to another, updating both locations.
        /// </summary>
        public void MovePom(Pom pom, int oldX, int oldY, int newX, int newY)
        {
            InternalRemove(oldX, oldY, pom.OwnerId, pom.Type);

            var targetTerritory = GetOrCreateTerritory(newX, newY);
            var targetTeam = targetTerritory.GetOrCreateTeam(pom.OwnerId);
            targetTeam.AddPom(pom.Type);
        }

        private TerritoryState GetOrCreateTerritory(int x, int y)
        {
            var key = (x, y);
            if (!_territories.TryGetValue(key, out var territory))
            {
                territory = new TerritoryState();
                _territories[key] = territory;
            }
            return territory;
        }

        private void InternalRemove(int x, int y, Guid ownerId, PomType type)
        {
            var key = (x, y);
            if (!_territories.TryGetValue(key, out var territory))
                return;

            if (territory.Teams.TryGetValue(ownerId, out var team))
            {
                team.RemovePom(type);

                // Pruning: Remove empty team
                if (team.TotalCount == 0)
                {
                    territory.RemoveTeam(ownerId);
                }
            }

            // Pruning: Remove empty territory (e.g. no teams left and no future berries)
            // TODO: In the future, check if berries or other items exist before removing territory
            if (territory.Teams.Count == 0)
            {
                _territories.Remove(key);
            }
        }

        // TODO: Future: Add GetBerryCount(int x, int y)
    }
}

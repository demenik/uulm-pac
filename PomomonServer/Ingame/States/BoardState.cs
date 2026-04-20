using PomomonServer.Models;

namespace PomomonServer.Ingame
{
    /// <summary>
    /// Provides highly efficient, incremental access to the current state of the game board.
    /// Manages poms per territory using TerritoryState and PlayerTeamState.
    /// This is the single source of truth for Poms in a session.
    /// </summary>
    public class BoardState
    {
        // Internal structure: (x, y) -> TerritoryState
        private readonly Dictionary<(int X, int Y), TerritoryState> _territories = new();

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
            _territories
                .Values.SelectMany(t => t.Teams.Values)
                .SelectMany(team => team.Poms.Values);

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
            team.AddPom(pom);
        }

        /// <summary>
        /// Removes a Pom from the board state and cleans up empty structures.
        /// </summary>
        public void RemovePom(Pom pom)
        {
            InternalRemove(pom.X, pom.Y, pom.OwnerId, pom.PomId);
        }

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

        private void InternalRemove(int x, int y, Guid ownerId, Guid pomId)
        {
            var key = (x, y);
            if (!_territories.TryGetValue(key, out var territory))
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

            // Pruning: Remove empty territory (e.g. no teams left and no future berries)
            if (territory.Teams.Count == 0)
            {
                _territories.Remove(key);
            }
        }

        // TODO: Future: Add GetBerryCount(int x, int y)
    }
}

using PomomonServer.Models;

namespace PomomonServer.Ingame
{
    /// <summary>
    /// Provides highly efficient, incremental access to the current state of the game board.
    /// Manages team sizes per territory using a nested dictionary structure.
    /// </summary>
    public class BoardState
    {
        // Internal structure: (x, y) -> { playerId -> pomCount }
        private readonly Dictionary<(int X, int Y), Dictionary<Guid, int>> _teamSizes = new();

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
            _teamSizes.Clear();
            foreach (var pom in ingame.Poms)
            {
                AddPom(pom);
            }
        }

        /// <summary>
        /// Returns the number of Poms owned by a player at the specified coordinates.
        /// Operation is O(1).
        /// </summary>
        public int GetTeamSize(int x, int y, Guid playerId)
        {
            if (_teamSizes.TryGetValue((x, y), out var territoryTeams))
            {
                return territoryTeams.GetValueOrDefault(playerId, 0);
            }
            return 0;
        }

        /// <summary>
        /// Increments the team size for a specific Pom in the dictionary.
        /// </summary>
        public void AddPom(Pom pom)
        {
            InternalAdd(pom.X, pom.Y, pom.OwnerId);
        }

        /// <summary>
        /// Decrements the team size and cleans up empty entries to save memory.
        /// </summary>
        public void RemovePom(Pom pom)
        {
            InternalRemove(pom.X, pom.Y, pom.OwnerId);
        }

        /// <summary>
        /// Moves a Pom from one territory to another, updating both locations.
        /// </summary>
        public void MovePom(Pom pom, int oldX, int oldY, int newX, int newY)
        {
            InternalRemove(oldX, oldY, pom.OwnerId);
            InternalAdd(newX, newY, pom.OwnerId);
        }

        private void InternalAdd(int x, int y, Guid ownerId)
        {
            var key = (x, y);
            if (!_teamSizes.TryGetValue(key, out var territoryTeams))
            {
                territoryTeams = new Dictionary<Guid, int>();
                _teamSizes[key] = territoryTeams;
            }

            territoryTeams[ownerId] = territoryTeams.GetValueOrDefault(ownerId, 0) + 1;
        }

        private void InternalRemove(int x, int y, Guid ownerId)
        {
            var key = (x, y);
            if (!_teamSizes.TryGetValue(key, out var territoryTeams))
            {
                return;
            }

            if (territoryTeams.TryGetValue(ownerId, out int count))
            {
                if (count <= 1)
                {
                    territoryTeams.Remove(ownerId);
                }
                else
                {
                    territoryTeams[ownerId] = count - 1;
                }
            }

            // Memory Management: Remove empty dictionaries
            if (territoryTeams.Count == 0)
            {
                _teamSizes.Remove(key);
            }
        }

        // TODO: Future: Add GetBerryCount(int x, int y) (#42)
    }
}

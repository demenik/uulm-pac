using PomomonAI.MCTS;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary>
    /// Attempts to generate a single random valid fight action for the given player.
    /// Selects a random territory where the player has at least one Pom and an enemy has at least one Pom, and initiates a battle against a randomly chosen enemy.
    /// </summary>
    /// <param name="playerId">The unique identifier of the player taking the action.</param>
    /// <param name="random">The random number generator to use.</param>
    /// <param name="action">The generated fight action, if successful.</param>
    /// <returns>True if a valid fight action was generated, false otherwise.</returns>
    public readonly bool TryGetRandomFightAction(
        short playerId,
        Random random,
        out MCTS.Action action
    )
    {
        action = default;
        if (IsPlayerDisqualified(playerId))
            return false;

        random ??= Random.Shared;

        if (PomCount == 0)
            return false;

        var enemies = Enemies;
        int enemyCount = EnemyCount;
        int numPlayers = 1 + enemyCount;
        int matrixSize = TerritoryCount * numPlayers;

        Span<int> playerPomCounts =
            matrixSize <= 16384 ? stackalloc int[matrixSize] : new int[matrixSize];
        playerPomCounts.Clear();

        int GetPlayerIndex(short id)
        {
            if (id == playerId)
                return 0;
            for (int i = 0; i < enemyCount; i++)
            {
                if (enemies[i].PlayerId == id)
                    return i + 1;
            }
            return -1;
        }

        for (int i = 0; i < PomCount; i++)
        {
            var pom = Poms[i];
            if (pom.ActedThisPhase)
                continue;

            int pIdx = GetPlayerIndex(pom.OwnerId);
            if (pIdx == -1)
                continue;

            if (TerritoryIndexMap.TryGetValue((pom.X, pom.Y), out int t))
                playerPomCounts[t * numPlayers + pIdx]++;
        }

        Span<(int x, int y, short enemyId)> candidates =
            stackalloc (int, int, short)[TerritoryCount * enemyCount];
        int candidatesCount = 0;

        for (int t = 0; t < TerritoryCount; t++)
        {
            int baseIdx = t * numPlayers;
            if (playerPomCounts[baseIdx] == 0)
                continue;

            for (int e = 0; e < enemyCount; e++)
            {
                if (playerPomCounts[baseIdx + e + 1] > 0)
                {
                    candidates[candidatesCount++] = (Territories[t].X, Territories[t].Y, enemies[e].PlayerId);
                }
            }
        }

        if (candidatesCount == 0)
            return false;

        var chosen = candidates[random.Next(candidatesCount)];
        action = new MCTS.Action
        {
            Type = ActionType.Fighting,
            FightTargetId = chosen.enemyId,
            FightX = chosen.x,
            FightY = chosen.y,
        };
        return true;
    }
}

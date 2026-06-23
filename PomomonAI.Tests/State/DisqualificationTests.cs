using PomomonAI.Configuration;
using PomomonAI.State;
using PomomonShared.Models;
using Xunit;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class DisqualificationTests
{
    [Fact]
    public void ComputeValue_DisqualifiedEnemy_IsIgnored()
    {
        short aiId = 1;
        short activeEnemyId = 2;
        short disqualifiedEnemyId = 3;

        // Disqualified enemy is much stronger than the active one
        var state = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(activeEnemyId, 5, 1), (disqualifiedEnemyId, 100, 10)],
            pomsByOwner: [(aiId, 2), (activeEnemyId, 1), (disqualifiedEnemyId, 10)]
        );

        // Manually mark one as disqualified
        for (int i = 0; i < state.EnemyCount; i++)
        {
            if (state.Enemies[i].PlayerId == disqualifiedEnemyId)
            {
                state.Enemies[i].IsDisqualified = true;
                break;
            }
        }

        double value = state.ComputeValue(HeuristicWeights.Default);

        // AI is stronger than active enemy, so value should be positive,
        // even though disqualified enemy is much stronger.
        Assert.True(value > 0, "AI should ignore disqualified enemy and be positive compared to active enemy");
    }

    [Fact]
    public void ComputeValue_AiDisqualified_ReturnsMinusOne()
    {
        short aiId = 1;
        var state = Helpers.CreateState(
            aiId,
            aiBerries: 100,
            enemies: [],
            pomsByOwner: [(aiId, 10)]
        );

        state.Player.IsDisqualified = true;

        double value = state.ComputeValue(HeuristicWeights.Default);

        Assert.Equal(-1.0, value);
    }

    [Fact]
    public void TryGetRandomAction_DisqualifiedPlayer_ReturnsFalse()
    {
        short aiId = 1;
        var state = Helpers.CreateState(
            aiId,
            aiBerries: 100,
            enemies: [],
            pomsByOwner: [(aiId, 10)],
            territories: [(aiId, TileType.NORMAL)]
        );

        state.Player.IsDisqualified = true;

        var config = MatchConfig.Default;
        var board = BoardConfig.Default;
        var random = new Random();

        bool canPlace = state.TryGetRandomPlacementAction(aiId, config, random, out _);
        bool canMove = state.TryGetRandomMovementAction(aiId, config, board, random, out _);
        bool canFight = state.TryGetRandomFightAction(aiId, random, out _);

        Assert.False(canPlace, "Disqualified player should not be able to place");
        Assert.False(canMove, "Disqualified player should not be able to move");
        Assert.False(canFight, "Disqualified player should not be able to fight");
    }
}

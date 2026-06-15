using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class ComputeValueTests
{
    [Fact]
    public void ComputeValue_NoEnemies_ReturnsPositive()
    {
        var aiId = Guid.NewGuid();
        var state = Helpers.CreateState(aiId, aiBerries: 10, enemies: [], pomsByOwner: [(aiId, 2)]);

        double value = state.ComputeValue();

        Assert.True(value > 0);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 10)]
    public void ComputeValue_Eliminated_ReturnsMinValue(int pomCount, int berries)
    {
        var aiId = Guid.NewGuid();
        var state = Helpers.CreateState(aiId, berries, enemies: [], pomsByOwner: [(aiId, pomCount)]);

        double value = state.ComputeValue();

        Assert.Equal(-1.0, value);
    }

    [Fact]
    public void ComputeValue_AheadOfEnemy_ReturnsPositive()
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var state = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 5, 1)],
            pomsByOwner: [(aiId, 2), (enemyId, 1)]
        );

        double value = state.ComputeValue();

        Assert.True(value > 0, "AI is ahead, value should be positive");
    }

    [Fact]
    public void ComputeValue_BehindEnemy_ReturnsNegative()
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var state = Helpers.CreateState(
            aiId,
            aiBerries: 5,
            enemies: [(enemyId, 20, 3)],
            pomsByOwner: [(aiId, 1), (enemyId, 3)]
        );

        double value = state.ComputeValue();

        Assert.True(value < 0, "AI is behind, value should be negative");
    }

    [Fact]
    public void ComputeValue_MultipleEnemies_ComparesWithStrongestEnemy()
    {
        var aiId = Guid.NewGuid();
        var enemyWeak = Guid.NewGuid();
        var enemyStrong = Guid.NewGuid();
        var state = Helpers.CreateState(
            aiId,
            aiBerries: 5,
            enemies: [(enemyWeak, 2, 0), (enemyStrong, 10, 0)],
            pomsByOwner: [(aiId, 1), (enemyWeak, 0), (enemyStrong, 2)]
        );

        double value = state.ComputeValue();

        Assert.True(value < 0, "AI is worse than the strongest enemy, value should be negative");
    }

    [Theory]
    [InlineData(TileType.ARENA)]
    [InlineData(TileType.BERRYFARM)]
    [InlineData(TileType.NORMAL)]
    public void ComputeValue_WithTerritories_CorrectlyPrioritizes(TileType tileType)
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();

        SimGameState.TotalArenas = 5;

        // Base state with equal berries/poms, but AI has a specific territory, enemy has nothing
        var stateAiHasTerritory = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [(aiId, 1), (enemyId, 1)],
            territories: [(aiId, tileType)]
        );

        // Same base state, but Enemy has the territory, AI has nothing
        var stateEnemyHasTerritory = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [(aiId, 1), (enemyId, 1)],
            territories: [(enemyId, tileType)]
        );

        double valAi = stateAiHasTerritory.ComputeValue();
        double valEnemy = stateEnemyHasTerritory.ComputeValue();

        Assert.True(valAi > 0, $"AI should have positive score when owning a {tileType}");
        Assert.True(valEnemy < 0, $"AI should have negative score when enemy owns a {tileType}");
    }

    [Fact]
    public void ComputeValue_ControlsAllArenas_ReturnsOne()
    {
        var aiId = Guid.NewGuid();
        SimGameState.TotalArenas = 2;

        var state = Helpers.CreateState(
            aiId,
            aiBerries: 0,
            enemies: [],
            pomsByOwner: [(aiId, 1)], // AI is not eliminated
            territories: [(aiId, TileType.ARENA), (aiId, TileType.ARENA)] // AI owns all 2 arenas
        );

        double value = state.ComputeValue();

        Assert.Equal(1.0, value);
    }
}

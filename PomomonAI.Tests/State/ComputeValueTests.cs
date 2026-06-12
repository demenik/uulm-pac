namespace PomomonAI.Tests.State;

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
}

using PomomonAI.State;

namespace PomomonAI.Tests.State;

public class ComputeValueTests
{
    [Fact]
    public void ComputeValue_NoEnemies_ReturnsOwnScore()
    {
        var aiId = Guid.NewGuid();
        var state = Helpers.CreateState(aiId, aiBerries: 10, enemies: [], pomsByOwner: [(aiId, 2)]);

        double value = state.ComputeValue();

        // myScore = 30*2 + 1*10 = 70, bestEnemyScore = 0
        Assert.Equal(70, value);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 10)]
    public void ComputeValue_Eliminated_ReturnsMinValue(int pomCount, int berries)
    {
        var aiId = Guid.NewGuid();
        var state = Helpers.CreateState(aiId, berries, enemies: [], pomsByOwner: [(aiId, pomCount)]);

        double value = state.ComputeValue();

        Assert.Equal(double.MinValue, value);
    }

    [Theory]
    [InlineData(2, 10, 1, 5, 35)] // my=70, enemy=35  => 35
    [InlineData(1, 5, 3, 20, -75)] // my=35, enemy=110 => -75
    public void ComputeValue_OneEnemy_ReturnsDifference(
        int myPoms,
        int myBerries,
        int enemyPoms,
        int enemyBerries,
        double expected
    )
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var state = Helpers.CreateState(
            aiId,
            myBerries,
            enemies: [(enemyId, enemyBerries, enemyPoms)],
            pomsByOwner: [(aiId, myPoms), (enemyId, enemyPoms)]
        );

        double value = state.ComputeValue();

        Assert.Equal(expected, value);
    }

    [Fact]
    public void ComputeValue_MultipleEnemies_UsesBestEnemyScore()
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

        // myScore = 30*1 + 1*5 = 35
        // enemyWeak = 1*2 = 2
        // enemyStrong = 30*2 + 1*10 = 70
        // bestEnemyScore = 70
        // result = 35 - 70 = -35
        Assert.Equal(-35, value);
    }
}

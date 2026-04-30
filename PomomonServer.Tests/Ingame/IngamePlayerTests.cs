using PomomonServer.Ingame;
using PomomonServer.Network;

namespace PomomonServer.Tests.Ingame;

public class IngamePlayerTests
{
    private readonly ConnectedClient _testClient = Helpers.CreateTestConnectedClient();

    [Fact]
    public void Constructor_InitializesPropertiesCorrectly()
    {
        // Arrange & Act
        var player = new IngamePlayer(_testClient);

        // Assert
        Assert.Equal(_testClient, player.Client);
        Assert.Equal(0, player.Berries);
        Assert.False(player.IsEliminated);
        Assert.Equal(0, player.Stats.GainedBerries);
        Assert.Equal(0, player.Stats.SoldBerries);
    }

    [Fact]
    public void AddBerries_UpdatesBerriesAndIncome()
    {
        // Arrange
        var player = new IngamePlayer(_testClient);
        const int initialBerries = 50;
        player.Berries = initialBerries;
        const int amountToAdd = 30;

        // Act
        player.AddBerries(amountToAdd);

        // Assert
        Assert.Equal(initialBerries + amountToAdd, player.Berries);
        Assert.Equal(amountToAdd, player.Stats.GainedBerries);
    }

    [Fact]
    public void AddBerries_WithNegativeAmount_DoesNothing()
    {
        // Arrange
        var player = new IngamePlayer(_testClient);
        const int initialBerries = 50;
        player.Berries = initialBerries;
        const int amountToAdd = -10;

        // Act
        player.AddBerries(amountToAdd);

        // Assert
        Assert.Equal(initialBerries, player.Berries);
        Assert.Equal(0, player.Stats.GainedBerries);
    }

    [Theory]
    [InlineData(100, 50, true, 50, 50)] // Sufficient berries
    [InlineData(50, 50, true, 0, 50)]   // Exact amount of berries
    [InlineData(30, 50, false, 30, 0)]  // Insufficient berries
    public void SpendBerries_HandlesTransactionCorrectly(int initialBerries, int amountToSpend, bool expectedResult, int expectedFinalBerries, int expectedExpenses)
    {
        // Arrange
        var player = new IngamePlayer(_testClient);
        player.Berries = initialBerries;

        // Act
        var result = player.SpendBerries(amountToSpend);

        // Assert
        Assert.Equal(expectedResult, result);
        Assert.Equal(expectedFinalBerries, player.Berries);
        Assert.Equal(expectedExpenses, player.Stats.SoldBerries);
    }

    [Fact]
    public void SpendBerries_WithNegativeAmount_DoesNothing()
    {
        // Arrange
        var player = new IngamePlayer(_testClient);
        player.Berries = 100;

        // Act
        var result = player.SpendBerries(-20);

        // Assert
        Assert.False(result);
        Assert.Equal(100, player.Berries);
        Assert.Equal(0, player.Stats.SoldBerries);
    }
}

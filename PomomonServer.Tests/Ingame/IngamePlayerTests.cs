using PomomonServer.Ingame;
using PomomonShared.Models;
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

    [Theory]
    [InlineData(50, 30, 80, 30)]
    [InlineData(50, 0, 50, 0)]
    [InlineData(50, -10, 50, 0)]
    public void AddBerries_HandlesDifferentAmounts(int initialBerries, int amountToAdd, int expectedFinalBerries, int expectedGained)
    {
        // Arrange
        var player = new IngamePlayer(_testClient);
        player.Berries = initialBerries;

        // Act
        player.AddBerries(amountToAdd);

        // Assert
        Assert.Equal(expectedFinalBerries, player.Berries);
        Assert.Equal(expectedGained, player.Stats.GainedBerries);
    }

    [Theory]
    [InlineData(100, 50, false, true, 50, 50)]  // Sufficient berries
    [InlineData(50, 50, false, true, 0, 50)]    // Exact amount
    [InlineData(30, 50, false, false, 30, 0)]   // Insufficient
    [InlineData(100, 50, true, true, 50, 0)]    // Feeding poms (no expense tracking)
    [InlineData(100, 0, false, false, 100, 0)]  // Zero amount
    [InlineData(100, -10, false, false, 100, 0)] // Negative amount
    public void SpendBerries_HandlesScenarios(int initialBerries, int amountToSpend, bool feedingPoms, bool expectedResult, int expectedFinalBerries, int expectedExpenses)
    {
        // Arrange
        var player = new IngamePlayer(_testClient);
        player.Berries = initialBerries;

        // Act
        var result = player.SpendBerries(amountToSpend, feedingPoms);

        // Assert
        Assert.Equal(expectedResult, result);
        Assert.Equal(expectedFinalBerries, player.Berries);
        Assert.Equal(expectedExpenses, player.Stats.SoldBerries);
    }

    [Theory]
    [InlineData(PomType.WATER, 5, 5)]
    [InlineData(PomType.FIRE, 0, 0)]
    [InlineData(PomType.PLANT, -1, 0)]
    public void TrackBoughtPoms_HandlesAmounts(PomType type, int count, int expectedTracked)
    {
        // Arrange
        var player = new IngamePlayer(_testClient);

        // Act
        player.TrackBoughtPoms(type, count);

        // Assert
        Assert.Equal(expectedTracked, player.Stats.BoughtPoms);
        Assert.Equal(expectedTracked, player.UsedPomTypes[type]);
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    public void TrackLostPoms_HandlesAmounts(int count, int expectedTracked)
    {
        // Arrange
        var player = new IngamePlayer(_testClient);

        // Act
        player.TrackLostPoms(count);

        // Assert
        Assert.Equal(expectedTracked, player.Stats.LostPoms);
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    public void TrackFledPoms_HandlesAmounts(int count, int expectedTracked)
    {
        // Arrange
        var player = new IngamePlayer(_testClient);

        // Act
        player.TrackFledPoms(count);

        // Assert
        Assert.Equal(expectedTracked, player.Stats.FledPoms);
    }

    [Fact]
    public void UpdateMostUsedPomType_CorrectlyIdentifiesMostUsed()
    {
        // Arrange
        var player = new IngamePlayer(_testClient);
        player.TrackBoughtPoms(PomType.WATER, 5);
        player.TrackBoughtPoms(PomType.FIRE, 10);
        player.TrackBoughtPoms(PomType.PLANT, 3);

        // Act
        player.UpdateMostUsedPomType();

        // Assert
        Assert.Equal(PomType.FIRE, player.Stats.MostUsedPomType);
    }

    [Fact]
    public void ResetRoundState_ClearsRoundData()
    {
        // Arrange
        var player = new IngamePlayer(_testClient);
        player.TrackWonFight();
        player.PaidWaterRoutes.Add(((0, 0), (0, 1)));

        // Act
        player.ResetRoundState();

        // Assert
        Assert.Equal(0, player.WonFightsThisRound);
        Assert.Empty(player.PaidWaterRoutes);
        Assert.Equal(1, player.Stats.WonFights); // Global stats should persist
    }

    [Fact]
    public void SimpleTrackingMethods_UpdateStats()
    {
        // Arrange
        var player = new IngamePlayer(_testClient);

        // Act
        player.TrackSwim();
        player.TrackLostFight();
        player.TrackGainedTile();
        player.TrackLostTile();

        // Assert
        Assert.Equal(1, player.Stats.SwimAmount);
        Assert.Equal(1, player.Stats.LostFights);
        Assert.Equal(1, player.Stats.GainedTiles);
        Assert.Equal(1, player.Stats.LostTiles);
    }

    [Fact]
    public void ReconnectClient_UpdatesClientReference()
    {
        // Arrange
        var player = new IngamePlayer(_testClient);
        var newClient = Helpers.CreateTestConnectedClient();

        // Act
        player.ReconnectClient(newClient);

        // Assert
        Assert.Equal(newClient, player.Client);
    }
}

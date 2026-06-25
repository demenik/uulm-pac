using PomomonAI.Tools;
using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tests;

public class ArenaRunnerTests
{
    [Fact]
    public void CreateStateFromConfig_ShouldCreateValidInitialState()
    {
        var state = ArenaRunner.CreateStateFromConfig(MatchConfig.Default, BoardConfig.Default);

        Assert.Equal(1, state.EnemyCount);
        Assert.Equal(BoardConfig.Default.Tiles.Count, state.TerritoryCount);
        Assert.Equal(0, state.PomCount);
        Assert.Equal(10, state.Player.OwnedBerries);
        Assert.Equal(10, state.Enemies[0].OwnedBerries);
        Assert.Equal(PhaseType.SUPPLY_PHASE, state.CurrentPhase);
        Assert.Equal(1, state.CurrentRound);

        Assert.Equal(1, SimGameState.TotalArenas);
    }

    [Theory]
    [InlineData(2, 0, 1)] // P1 has 2 arenas, P2 has 0 => P1 wins (1)
    [InlineData(0, 2, 2)] // P1 has 0 arenas, P2 has 2 => P2 wins (2)
    [InlineData(1, 1, 0)] // Both have 1 arena => Tie (0)
    public void CheckGameOver_ArenaCapture_ShouldReturnCorrectWinner(int p1Arenas, int p2Arenas, int expectedWinner)
    {
        var state = ArenaRunner.CreateStateFromConfig(MatchConfig.Default, BoardConfig.Default);
        short p1 = state.Player.PlayerId;
        short p2 = state.Enemies[0].PlayerId;

        // Clear default territories and expand capacity for testing
        state.Territories = new SimTerritory[50];
        state.TerritoryCount = 0;
        SimGameState.TotalArenas = 2;

        for (int i = 0; i < p1Arenas; i++)
            state.Territories[state.TerritoryCount++] = new SimTerritory { OwnerId = p1, TileType = TileType.ARENA };
        for (int i = 0; i < p2Arenas; i++)
            state.Territories[state.TerritoryCount++] = new SimTerritory { OwnerId = p2, TileType = TileType.ARENA };

        bool isGameOver = ArenaRunner.CheckGameOver(ref state, out int winner, out _);

        if (expectedWinner == 0)
        {
            Assert.False(isGameOver);
            Assert.Equal(0, winner);
        }
        else
        {
            Assert.True(isGameOver);
            Assert.Equal(expectedWinner, winner);
        }
    }

    [Theory]
    [InlineData(true, false, 1)] // P1 alive, P2 dead => P1 wins (1)
    [InlineData(false, true, 2)] // P1 dead, P2 alive => P2 wins (2)
    [InlineData(true, true, 0)] // Both alive => Tie (0)
    public void CheckGameOver_Elimination_ShouldReturnCorrectWinner(bool p1Alive, bool p2Alive, int expectedWinner)
    {
        var state = ArenaRunner.CreateStateFromConfig(MatchConfig.Default, BoardConfig.Default);
        short p1 = state.Player.PlayerId;
        short p2 = state.Enemies[0].PlayerId;

        // Reset state
        state.TerritoryCount = 0;
        state.PomCount = 0;
        SimGameState.TotalArenas = 0; // Ignore arenas for this test

        state.Player.OwnedBerries = p1Alive ? 10 : 0;
        state.Enemies[0].OwnedBerries = p2Alive ? 10 : 0;

        bool isGameOver = ArenaRunner.CheckGameOver(ref state, out int winner, out _);

        if (expectedWinner == 0)
        {
            Assert.False(isGameOver);
            Assert.Equal(0, winner);
        }
        else
        {
            Assert.True(isGameOver);
            Assert.Equal(expectedWinner, winner);
        }
    }

    [Theory]
    // 1. Arenas Test
    [InlineData(2, 1, 0, 0, 0, 0, 0, 0, 1, WinReason.MOST_ARENAS_CONTROLLED)] // P1 has more arenas
    [InlineData(1, 2, 0, 0, 0, 0, 0, 0, 2, WinReason.MOST_ARENAS_CONTROLLED)] // P2 has more arenas
    // 2. Territories Test
    [InlineData(1, 1, 5, 3, 0, 0, 0, 0, 1, WinReason.MOST_TERRITORY_CONTROLLED)] // Equal arenas, P1 more territories
    [InlineData(1, 1, 3, 5, 0, 0, 0, 0, 2, WinReason.MOST_TERRITORY_CONTROLLED)] // Equal arenas, P2 more territories
    // 3. Poms Test
    [InlineData(1, 1, 3, 3, 10, 5, 0, 0, 1, WinReason.MOST_POMS_OWNED)] // Equal arenas/territories, P1 more poms
    [InlineData(1, 1, 3, 3, 5, 10, 0, 0, 2, WinReason.MOST_POMS_OWNED)] // Equal arenas/territories, P2 more poms
    // 4. Berries Test
    [InlineData(1, 1, 3, 3, 5, 5, 20, 10, 1, WinReason.MOST_BERRIES_OWNED)] // Equal arenas/territories/poms, P1 more berries
    [InlineData(1, 1, 3, 3, 5, 5, 10, 20, 2, WinReason.MOST_BERRIES_OWNED)] // Equal arenas/territories/poms, P2 more berries
    // 5. Total Tie
    [InlineData(1, 1, 3, 3, 5, 5, 10, 10, 1, WinReason.RANDOM_ALGO)] // Total tie defaults to P1
    public void DetermineWinnerByTiebreakers_ShouldFollowLastenheftCascade(
        int p1Arenas, int p2Arenas,
        int p1Territories, int p2Territories,
        int p1Poms, int p2Poms,
        int p1Berries, int p2Berries,
        int expectedWinner, WinReason expectedReason
    )
    {
        var state = ArenaRunner.CreateStateFromConfig(MatchConfig.Default, BoardConfig.Default);
        short p1 = state.Player.PlayerId;
        short p2 = state.Enemies[0].PlayerId;

        state.Territories = new SimTerritory[50];
        state.TerritoryCount = 0;
        state.PomCount = 0;

        // Setup Arenas
        for (int i = 0; i < p1Arenas; i++)
            state.Territories[state.TerritoryCount++] = new SimTerritory { OwnerId = p1, TileType = TileType.ARENA };
        for (int i = 0; i < p2Arenas; i++)
            state.Territories[state.TerritoryCount++] = new SimTerritory { OwnerId = p2, TileType = TileType.ARENA };

        // Setup Normal Territories
        for (int i = 0; i < p1Territories; i++)
            state.Territories[state.TerritoryCount++] = new SimTerritory { OwnerId = p1, TileType = TileType.NORMAL };
        for (int i = 0; i < p2Territories; i++)
            state.Territories[state.TerritoryCount++] = new SimTerritory { OwnerId = p2, TileType = TileType.NORMAL };

        // Setup Poms
        for (int i = 0; i < p1Poms; i++)
            state.Poms[state.PomCount++] = new SimPom { OwnerId = p1 };
        for (int i = 0; i < p2Poms; i++)
            state.Poms[state.PomCount++] = new SimPom { OwnerId = p2 };

        // Setup Berries
        state.Player.OwnedBerries = p1Berries;
        state.Enemies[0].OwnedBerries = p2Berries;

        var result = ArenaRunner.DetermineWinnerByTiebreakers(ref state);
        int winner = result.Winner;

        Assert.Equal(expectedWinner, winner);
        Assert.Equal(expectedReason, result.Reason);
    }
}

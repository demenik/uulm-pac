using PomomonShared.Models;
using PomomonAI.State;

namespace PomomonAI.Tests.State;

public class SupplyPhaseTests
{
    private SimGameState CreateState()
    {
        var state = Helpers.CreateEmptyState(PhaseType.END_PHASE, 10, 20, 20);
        state.Player = new SimPlayer { PlayerId = 1, OwnedBerries = 0 };
        state.AddEnemy(new SimPlayer { PlayerId = 2, OwnedBerries = 0 });

        state.TerritoryCount = 3;
        state.Territories[0] = new SimTerritory { X = 0, Y = 0, OwnerId = 1 };
        state.Territories[1] = new SimTerritory { X = 1, Y = 1, OwnerId = 2 };
        state.Territories[2] = new SimTerritory { X = 2, Y = 2, OwnerId = -1 }; // Neutral

        SimGameState.TerritoryIndexMap[(0, 0)] = 0;
        SimGameState.TerritoryIndexMap[(1, 1)] = 1;
        SimGameState.TerritoryIndexMap[(2, 2)] = 2;

        return state;
    }

    [Fact]
    public void SupplyPhase_CalculatesIncomeCorrectly()
    {
        var state = CreateState();
        var config = MatchConfig.Default;
        int tileIncome = config.Economy.Income.Tile;
        int farmIncome = config.Economy.Income.FarmBonus;

        // Tile (0,0) is berry farm
        SimGameState.TileTypeMap[(0, 0)] = TileType.BERRYFARM;
        state.Territories[0].TileType = TileType.BERRYFARM;

        state.AdvancePhase(config, new Random());

        // Player 1: 1 territory + 1 farm
        Assert.Equal(tileIncome + farmIncome, state.Player.OwnedBerries);
        // Player 2: 1 territory + 0 farm
        Assert.Equal(tileIncome, state.Enemies[0].OwnedBerries);
    }

    [Theory]
    [InlineData(PomType.WATER)]
    [InlineData(PomType.PLANT)]
    [InlineData(PomType.FIRE)]
    public void SupplyPhase_FeedsPomAndReducesBerries(PomType type)
    {
        var state = CreateState();
        var config = MatchConfig.Default;
        int tileIncome = config.Economy.Income.Tile;

        int hunger = type switch
        {
            PomType.WATER => SimGameState.HungerWater,
            PomType.PLANT => SimGameState.HungerPlant,
            PomType.FIRE => SimGameState.HungerFire,
            _ => 2
        };

        state.Player.OwnedBerries = 10;
        state.AddPom(new SimPom { PomId = 100, OwnerId = 1, X = 0, Y = 0, Type = type });

        state.AdvancePhase(config, new Random());

        Assert.Equal(tileIncome + 10 - hunger, state.Player.OwnedBerries);
        Assert.True(state.Poms[0].Fed);
    }

    [Fact]
    public void SupplyPhase_ArenaExtraHunger_AppliesCorrectly()
    {
        var state = CreateState();
        var config = MatchConfig.Default;
        int tileIncome = config.Economy.Income.Tile;

        SimGameState.TileTypeMap[(0, 0)] = TileType.ARENA; // Player 1 territory is arena
        state.Territories[0].TileType = TileType.ARENA;

        state.Player.OwnedBerries = 10;
        state.AddPom(new SimPom { PomId = 100, OwnerId = 1, X = 0, Y = 0, Type = PomType.WATER });

        state.AdvancePhase(config, new Random());

        // Hunger: Water + Arena
        int expectedHunger = SimGameState.HungerWater + SimGameState.ArenaExtraHunger;

        Assert.Equal(tileIncome + 10 - expectedHunger, state.Player.OwnedBerries);
        Assert.True(state.Poms[0].Fed);
    }

    [Fact]
    public void SupplyPhase_DoesNotFeed_IfInsufficientBerries()
    {
        var state = CreateState();
        var config = MatchConfig.Default;
        int tileIncome = config.Economy.Income.Tile;

        // Temporarily increase hunger to be larger than income
        int originalHunger = SimGameState.HungerWater;
        SimGameState.HungerWater = tileIncome + 10;

        state.AddPom(new SimPom { PomId = 100, OwnerId = 1, X = 0, Y = 0, Type = PomType.WATER });

        state.AdvancePhase(config, new Random());

        Assert.Equal(tileIncome, state.Player.OwnedBerries); // Berries untouched
        Assert.False(state.Poms[0].Fed);

        SimGameState.HungerWater = originalHunger;
    }

    [Fact]
    public void SupplyPhase_FeedsEnemyPomsCorrectly()
    {
        var state = CreateState();
        var config = MatchConfig.Default;
        int tileIncome = config.Economy.Income.Tile;

        state.Enemies[0].OwnedBerries = 10;
        state.AddPom(new SimPom { PomId = 200, OwnerId = 2, X = 1, Y = 1, Type = PomType.WATER });

        state.AdvancePhase(config, new Random());

        Assert.Equal(tileIncome + 10 - SimGameState.HungerWater, state.Enemies[0].OwnedBerries);
        Assert.True(state.Poms[0].Fed);
    }

    [Fact]
    public void SupplyPhase_IgnoresUnknownOwner()
    {
        var state = CreateState();
        var config = MatchConfig.Default;

        // Pom belongs to non-existent player 3
        state.AddPom(new SimPom { PomId = 300, OwnerId = 3, X = 0, Y = 0, Type = PomType.WATER });

        state.AdvancePhase(config, new Random());

        Assert.False(state.Poms[0].Fed);
    }
}

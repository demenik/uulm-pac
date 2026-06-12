using PomomonAI.State;
using PomomonShared.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class PlacementStrategyTests
{
    private static MatchConfig CreateConfig(int maxPomsOnNormal = 5)
    {
        var config = MatchConfig.Default;
        config.Match.MaxPoms = new Dictionary<TileType, int>
        {
            { TileType.NORMAL, maxPomsOnNormal },
            { TileType.BERRYFARM, 8 },
            { TileType.ARENA, 8 }
        };
        config.Poms = new Dictionary<PomType, PomStats>
        {
            { PomType.WATER, new PomStats { Cost = 2 } },
            { PomType.PLANT, new PomStats { Cost = 3 } },
            { PomType.FIRE, new PomStats { Cost = 4 } }
        };
        return config;
    }

    [Fact]
    public void GenerateRandomPlacementActions_NoOwnedTerritories_ReturnsEmpty()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };

        var config = CreateConfig();
        var random = new Random(42);

        var actions = state.GenerateRandomPlacementActions(aiId, config, random);

        Assert.Empty(actions);
    }

    [Fact]
    public void GenerateRandomPlacementActions_NoBerries_ReturnsEmpty()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 0 };
        state.Territories[0] = new SimTerritory { X = 0, Y = 0, OwnerId = aiId };
        state.TerritoryCount = 1;

        var config = CreateConfig();
        var random = new Random(42);

        var actions = state.GenerateRandomPlacementActions(aiId, config, random);

        Assert.Empty(actions);
    }

    [Fact]
    public void GenerateRandomPlacementActions_RespectsBerryBudget()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 7 }; // Can place at most 7 cost
        state.Territories[0] = new SimTerritory { X = 1, Y = 1, OwnerId = aiId };
        state.TerritoryCount = 1;

        // Static maps
        SimGameState.TileTypeMap = new TileType[5, 5];
        SimGameState.TileTypeMap[1, 1] = TileType.NORMAL;
        SimGameState.TerrainTypeMap = new TerrainType[5, 5];
        SimGameState.TerrainTypeMap[1, 1] = TerrainType.SAVANNA;

        var config = CreateConfig(maxPomsOnNormal: 10);
        var random = new Random(42);

        var actions = state.GenerateRandomPlacementActions(aiId, config, random);

        Assert.NotEmpty(actions);
        int totalCost = 0;
        foreach (var action in actions)
        {
            Assert.Equal(1, action.PlaceX);
            Assert.Equal(1, action.PlaceY);
            totalCost += (action.PlaceWaterCount * 2) + (action.PlacePlantCount * 3) + (action.PlaceFireCount * 4);
        }

        Assert.True(totalCost <= 7, $"Total cost {totalCost} exceeds berry budget of 7");
        Assert.True(totalCost >= 4, $"Total cost {totalCost} is too small for a budget of 7"); // should place at least 1 Pom
    }

    [Fact]
    public void GenerateRandomPlacementActions_RespectsTerritoryCapacityLimit()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 100 }; // infinite budget
        state.Territories[0] = new SimTerritory { X = 2, Y = 2, OwnerId = aiId };
        state.TerritoryCount = 1;

        // Current Poms: 3 Water Poms already on (2,2)
        state.Poms[0] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 2, Y = 2, Type = PomType.WATER };
        state.Poms[1] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 2, Y = 2, Type = PomType.WATER };
        state.Poms[2] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 2, Y = 2, Type = PomType.WATER };
        state.PomCount = 3;

        // Static maps: NORMAL limit = 5. So we can add at most 2 new Poms.
        SimGameState.TileTypeMap = new TileType[5, 5];
        SimGameState.TileTypeMap[2, 2] = TileType.NORMAL;
        SimGameState.TerrainTypeMap = new TerrainType[5, 5];
        SimGameState.TerrainTypeMap[2, 2] = TerrainType.GLACIER;

        var config = CreateConfig(maxPomsOnNormal: 5);
        var random = new Random(42);

        var actions = state.GenerateRandomPlacementActions(aiId, config, random);

        Assert.Single(actions);
        var action = actions[0];
        Assert.Equal(2, action.PlaceX);
        Assert.Equal(2, action.PlaceY);

        int newlyPlaced = action.PlaceWaterCount + action.PlacePlantCount + action.PlaceFireCount;
        Assert.True(newlyPlaced <= 2, $"Newly placed {newlyPlaced} exceeds remaining capacity of 2");
    }

    [Fact]
    public void GenerateRandomPlacementActions_RoughlyRespectsTerrainType()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[100], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 20 };
        state.Territories[0] = new SimTerritory { X = 0, Y = 0, OwnerId = aiId };
        state.TerritoryCount = 1;

        // Static maps: Savannah -> Fire Pom is preferred (Cost = 4)
        SimGameState.TileTypeMap = new TileType[5, 5];
        SimGameState.TileTypeMap[0, 0] = TileType.NORMAL;
        SimGameState.TerrainTypeMap = new TerrainType[5, 5];
        SimGameState.TerrainTypeMap[0, 0] = TerrainType.SAVANNA;

        var config = CreateConfig(maxPomsOnNormal: 10);

        // We run multiple trials and should see that Fire Poms are placed more often than others
        int totalFire = 0;
        int totalOthers = 0;

        for (int seed = 0; seed < 50; seed++)
        {
            var random = new Random(seed);
            var actions = state.GenerateRandomPlacementActions(aiId, config, random);
            foreach (var action in actions)
            {
                totalFire += action.PlaceFireCount;
                totalOthers += action.PlaceWaterCount + action.PlacePlantCount;
            }
        }

        // Fire Poms (preferred on SAVANNA) should have a significantly higher count
        Assert.True(totalFire > totalOthers, $"Fire Poms: {totalFire}, Others: {totalOthers}. Fire should dominate on Savannah.");
    }
}

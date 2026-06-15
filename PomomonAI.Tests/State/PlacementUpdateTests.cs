using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class PlacementUpdateTests
{
    [Fact]
    public void ApplyPlaceUpdate_UpdatesPlayerAndEnemyBerriesAndPoms()
    {
        // Arrange
        var aiPlayerId = Guid.NewGuid();
        var enemyPlayerId = Guid.NewGuid();

        var enemiesArr = new SimPlayer[2];
        var pomsArr = new SimPom[10];
        var territoriesArr = new SimTerritory[5];

        var state = new SimGameState(enemiesArr, pomsArr, territoriesArr)
        {
            EnemyCount = 1
        };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyPlayerId, OwnedBerries = 10 };

        var newPomId = Guid.NewGuid();
        var placeUpdate = new PlaceUpdateData
        {
            BerriesAmount = new List<BerryInfo>
            {
                new BerryInfo { PlayerId = aiPlayerId, Total = 8, Spent = 2, Gained = 1 },
                new BerryInfo { PlayerId = enemyPlayerId, Total = 15, Spent = 5, Gained = 2 }
            },
            Poms = new List<Pom>
            {
                new Pom { PomId = newPomId, OwnerId = aiPlayerId, Type = PomType.WATER, X = 1, Y = 1, Fed = true }
            }
        };

        // Act
        state.ApplyPlaceUpdate(placeUpdate, aiPlayerId);

        // Assert AI Player resources
        Assert.Equal(aiPlayerId, state.Player.PlayerId);
        Assert.Equal(8, state.Player.OwnedBerries);
        Assert.Equal(2, state.Player.SpentBerries);
        Assert.Equal(1, state.Player.GainedBerries);

        // Assert Enemy resources
        Assert.Equal(1, state.EnemyCount);
        Assert.Equal(enemyPlayerId, state.Enemies[0].PlayerId);
        Assert.Equal(15, state.Enemies[0].OwnedBerries);
        Assert.Equal(5, state.Enemies[0].SpentBerries);
        Assert.Equal(2, state.Enemies[0].GainedBerries);

        // Assert newly placed Pom
        Assert.Equal(1, state.PomCount);
        Assert.Equal(newPomId, state.Poms[0].PomId);
        Assert.Equal(aiPlayerId, state.Poms[0].OwnerId);
        Assert.Equal(PomType.WATER, state.Poms[0].Type);
        Assert.Equal(1, state.Poms[0].X);
        Assert.Equal(1, state.Poms[0].Y);
    }

    [Fact]
    public void ApplyPlacementAction_WithAffordableCost_UpdatesState()
    {
        // Arrange
        var aiPlayerId = Guid.NewGuid();
        var enemiesArr = new SimPlayer[2];
        var pomsArr = new SimPom[10];
        var territoriesArr = new SimTerritory[5];

        var state = new SimGameState(enemiesArr, pomsArr, territoriesArr);
        state.Player = new SimPlayer
        {
            PlayerId = aiPlayerId,
            OwnedBerries = 10,
            SpentBerries = 0
        };

        var config = MatchConfig.Default;
        config.Poms[PomType.WATER].Cost = 2;
        config.Poms[PomType.PLANT].Cost = 3;

        var action = new PomomonAI.DUCT.Action
        {
            Type = PomomonAI.DUCT.ActionType.Placement,
            PlaceX = 3,
            PlaceY = 4,
            PlaceWaterCount = 2, // 4 berries
            PlacePlantCount = 1, // 3 berries
            PlaceFireCount = 0
        };

        // Act
        state.ApplyPlacementAction(aiPlayerId, ref action, config);


        // Assert
        Assert.Equal(3, state.Player.OwnedBerries);
        Assert.Equal(7, state.Player.SpentBerries);

        Assert.Equal(3, state.PomCount);

        int waterPoms = 0;
        int plantPoms = 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            Assert.Equal(aiPlayerId, state.Poms[i].OwnerId);
            Assert.Equal(3, state.Poms[i].X);
            Assert.Equal(4, state.Poms[i].Y);
            Assert.True(state.Poms[i].Fed);

            if (state.Poms[i].Type == PomType.WATER) waterPoms++;
            if (state.Poms[i].Type == PomType.PLANT) plantPoms++;
        }

        Assert.Equal(2, waterPoms);
        Assert.Equal(1, plantPoms);
    }

    [Fact]
    public void ApplyPlacementAction_WithUnaffordableCost_AbortsAndDoesNotUpdateState()
    {
        // Arrange
        var aiPlayerId = Guid.NewGuid();
        var enemiesArr = new SimPlayer[2];
        var pomsArr = new SimPom[10];
        var territoriesArr = new SimTerritory[5];

        var state = new SimGameState(enemiesArr, pomsArr, territoriesArr);
        state.Player = new SimPlayer
        {
            PlayerId = aiPlayerId,
            OwnedBerries = 5,
            SpentBerries = 0
        };

        var config = MatchConfig.Default;
        config.Poms[PomType.FIRE].Cost = 4;

        var action = new PomomonAI.DUCT.Action
        {
            Type = PomomonAI.DUCT.ActionType.Placement,
            PlaceX = 1,
            PlaceY = 1,
            PlaceWaterCount = 0,
            PlacePlantCount = 0,
            PlaceFireCount = 2 // 8 berries (cost > 5)
        };

        // Act
        state.ApplyPlacementAction(aiPlayerId, ref action, config);

        // Assert
        Assert.Equal(5, state.Player.OwnedBerries);
        Assert.Equal(0, state.Player.SpentBerries);
        Assert.Equal(0, state.PomCount);
    }

    [Fact]
    public void ApplyPlacementAction_EnemyAction_UpdatesEnemyStateAndPoms()
    {
        // Apply
        var aiPlayerId = Guid.NewGuid();
        var enemyPlayerId = Guid.NewGuid();
        var enemiesArr = new SimPlayer[2];
        var pomsArr = new SimPom[10];
        var territoriesArr = new SimTerritory[5];

        var state = new SimGameState(enemiesArr, pomsArr, territoriesArr)
        {
            EnemyCount = 1
        };
        state.Player = new SimPlayer { PlayerId = aiPlayerId, OwnedBerries = 10 };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyPlayerId, OwnedBerries = 8, SpentBerries = 0 };

        var config = MatchConfig.Default;
        config.Poms[PomType.PLANT].Cost = 3;

        var action = new PomomonAI.DUCT.Action
        {
            Type = PomomonAI.DUCT.ActionType.Placement,
            PlaceX = 5,
            PlaceY = 5,
            PlaceWaterCount = 0,
            PlacePlantCount = 2, // 6 berries
            PlaceFireCount = 0
        };

        // Act
        state.ApplyPlacementAction(enemyPlayerId, ref action, config);

        // Assert
        Assert.Equal(2, state.Enemies[0].OwnedBerries); // 8 - 6
        Assert.Equal(6, state.Enemies[0].SpentBerries);

        Assert.Equal(2, state.PomCount);
        for (int i = 0; i < state.PomCount; i++)
        {
            Assert.Equal(enemyPlayerId, state.Poms[i].OwnerId);
            Assert.Equal(PomType.PLANT, state.Poms[i].Type);
            Assert.Equal(5, state.Poms[i].X);
            Assert.Equal(5, state.Poms[i].Y);
        }
    }
}

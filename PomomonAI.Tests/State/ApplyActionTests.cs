using PomomonAI.DUCT;
using PomomonAI.State;
using PomomonShared.Models;
using Action = PomomonAI.DUCT.Action;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class ApplyActionTests
{
    private SimGameState CreateEmptyState() =>
        new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[10]);

    [Fact]
    public void ApplyMovementAction_UpdatesPomCoordinates()
    {
        var state = CreateEmptyState();
        var ownerId = Guid.NewGuid();
        var pomId = Guid.NewGuid();

        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = ownerId, X = 1, Y = 1 };
        state.PomCount = 1;

        var action = new Action
        {
            Type = ActionType.Movement,
            MovePomId = pomId,
            MoveToX = 3,
            MoveToY = 4
        };

        state.ApplyMovementAction(ownerId, ref action, MatchConfig.Default);

        Assert.Equal(3, state.Poms[0].X);
        Assert.Equal(4, state.Poms[0].Y);
    }

    [Fact]
    public void ApplyMovementAction_IgnoresIfPomDoesNotBelongToPlayer()
    {
        var state = CreateEmptyState();
        var ownerId = Guid.NewGuid();
        var otherPlayerId = Guid.NewGuid();
        var pomId = Guid.NewGuid();

        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = ownerId, X = 1, Y = 1 };
        state.PomCount = 1;

        var action = new Action
        {
            Type = ActionType.Movement,
            MovePomId = pomId,
            MoveToX = 3,
            MoveToY = 4
        };

        // Try to move it as a different player
        state.ApplyMovementAction(otherPlayerId, ref action, MatchConfig.Default);

        // Coordinates should remain unchanged
        Assert.Equal(1, state.Poms[0].X);
        Assert.Equal(1, state.Poms[0].Y);
    }

    [Fact]
    public void ApplyFightingAction_CallsCombatEvaluator()
    {
        SimCombatEvaluator.ClearCache();
        var state = CreateEmptyState();
        var attackerId = Guid.NewGuid();
        var defenderId = Guid.NewGuid();

        state.Poms[0] = new SimPom { OwnerId = attackerId, Type = PomType.FIRE, X = 2, Y = 2 };
        state.Poms[1] = new SimPom { OwnerId = defenderId, Type = PomType.PLANT, X = 2, Y = 2 };
        state.PomCount = 2;

        SimGameState.TerrainTypeMap = new TerrainType[10, 10];
        SimGameState.TerrainTypeMap[2, 2] = TerrainType.SAVANNA;

        var config = MatchConfig.Default;
        config.Poms[PomType.FIRE].Strength = 1000;
        config.Battles.CalculationConstants.WinnerFactor = 0f;

        var action = new Action
        {
            Type = ActionType.Fighting,
            FightTargetId = defenderId,
            FightX = 2,
            FightY = 2
        };

        state.ApplyFightingAction(attackerId, ref action, config);

        Assert.Equal(1, state.PomCount);
        Assert.Equal(attackerId, state.Poms[0].OwnerId);
    }

    [Fact]
    public void ApplyAction_RoutesCorrectly()
    {
        var state = CreateEmptyState();
        var ownerId = Guid.NewGuid();
        var pomId = Guid.NewGuid();

        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = ownerId, X = 0, Y = 0 };
        state.PomCount = 1;

        var action = new Action
        {
            Type = ActionType.Movement,
            MovePomId = pomId,
            MoveToX = 5,
            MoveToY = 5
        };

        state.ApplyAction(ownerId, ref action, MatchConfig.Default);

        Assert.Equal(5, state.Poms[0].X);
        Assert.Equal(5, state.Poms[0].Y);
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

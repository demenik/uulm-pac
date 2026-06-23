using PomomonAI.MCTS;
using PomomonAI.State;
using PomomonShared.Models;
using Action = PomomonAI.MCTS.Action;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class ApplyActionTests
{
    private SimGameState CreateEmptyState() =>
        Helpers.CreateEmptyState(PhaseType.SUPPLY_PHASE, 2, 10, 10);

    [Fact]
    public void ApplyMovementAction_UpdatesPomCoordinates()
    {
        var state = CreateEmptyState();
        short ownerId = (short)Random.Shared.Next(1, 10000);
        short pomId = (short)Random.Shared.Next(1, 10000);

        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = ownerId, X = 1, Y = 1 };
        state.PomCount = 1;

        var action = new Action
        {
            Type = ActionType.Movement,
            MovePomType = PomType.WATER,
            MoveCount = 1,
            MoveFromX = 1,
            MoveFromY = 1,
            MoveToX = 3,
            MoveToY = 4
        };

        state.ApplyMovementAction(ownerId, ref action, MatchConfig.Default);

        Assert.Equal(3, state.Poms[0].X);
        Assert.Equal(4, state.Poms[0].Y);
        Assert.True(state.Poms[0].ActedThisPhase);
    }

    [Fact]
    public void ApplyMovementAction_IgnoresIfPomDoesNotBelongToPlayer()
    {
        var state = CreateEmptyState();
        short ownerId = (short)Random.Shared.Next(1, 10000);
        short otherPlayerId = (short)Random.Shared.Next(1, 10000);
        short pomId = (short)Random.Shared.Next(1, 10000);

        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = ownerId, X = 1, Y = 1 };
        state.PomCount = 1;

        var action = new Action
        {
            Type = ActionType.Movement,
            MovePomType = PomType.WATER,
            MoveCount = 1,
            MoveFromX = 1,
            MoveFromY = 1,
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
    public void ApplyMovementAction_WaterRoute_DeductsBerriesAndMarksPaid()
    {
        var state = CreateEmptyState();
        short ownerId = (short)Random.Shared.Next(1, 10000);
        short pomId = (short)Random.Shared.Next(1, 10000);

        state.Player = new SimPlayer { PlayerId = ownerId, OwnedBerries = 10, SpentBerries = 0 };
        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = ownerId, X = 1, Y = 1 };
        state.PomCount = 1;

        SimGameState.InitializeWaterRoutes(new List<List<Coordinate>>
        {
            new List<Coordinate> { new Coordinate { X = 1, Y = 1 }, new Coordinate { X = 3, Y = 4 } }
        });

        var config = MatchConfig.Default;
        config.Economy.Cost.WaterRoutes = 2;

        var action = new Action
        {
            Type = ActionType.Movement,
            MovePomType = PomType.WATER,
            MoveCount = 1,
            MoveFromX = 1,
            MoveFromY = 1,
            MoveToX = 3,
            MoveToY = 4,
            MoveWaterRoute = true
        };

        SimGameState.WaterRouteToll = 2;
        state.ApplyMovementAction(ownerId, ref action, config);

        Assert.Equal(3, state.Poms[0].X);
        Assert.Equal(4, state.Poms[0].Y);
        Assert.Equal(8, state.Player.OwnedBerries);
        Assert.Equal(2, state.Player.SpentBerries);
        Assert.True(state.IsWaterRoutePaid(0));
    }

    [Fact]
    public void ApplyMovementAction_WaterRouteAlreadyPaid_DoesNotDeductBerries()
    {
        var state = CreateEmptyState();
        short ownerId = (short)Random.Shared.Next(1, 10000);
        short pomId = (short)Random.Shared.Next(1, 10000);

        state.Player = new SimPlayer { PlayerId = ownerId, OwnedBerries = 10, SpentBerries = 0 };
        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = ownerId, X = 1, Y = 1 };
        state.PomCount = 1;

        SimGameState.InitializeWaterRoutes(new List<List<Coordinate>>
        {
            new List<Coordinate> { new Coordinate { X = 1, Y = 1 }, new Coordinate { X = 3, Y = 4 } }
        });
        state.MarkWaterRoutePaid(0);

        var config = MatchConfig.Default;
        config.Economy.Cost.WaterRoutes = 2;

        var action = new Action
        {
            Type = ActionType.Movement,
            MovePomType = PomType.WATER,
            MoveCount = 1,
            MoveFromX = 1,
            MoveFromY = 1,
            MoveToX = 3,
            MoveToY = 4,
            MoveWaterRoute = true
        };

        SimGameState.WaterRouteToll = 2;
        state.ApplyMovementAction(ownerId, ref action, config);

        Assert.Equal(3, state.Poms[0].X);
        Assert.Equal(4, state.Poms[0].Y);
        Assert.Equal(10, state.Player.OwnedBerries);
        Assert.Equal(0, state.Player.SpentBerries);
    }

    [Fact]
    public void IsWaterRoutePaid_OutOfBounds_ReturnsTrue()
    {
        var state = CreateEmptyState();

        // Ensure index out of bounds doesn't crash but correctly handles fallback
        bool isPaid = state.IsWaterRoutePaid(128);
        Assert.True(isPaid);
    }

    [Fact]
    public void ApplyFightingAction_CallsCombatEvaluator()
    {
        SimCombatEvaluator.ClearCache();
        var state = CreateEmptyState();
        short attackerId = (short)Random.Shared.Next(1, 10000);
        short defenderId = (short)Random.Shared.Next(1, 10000);

        state.Poms[0] = new SimPom { OwnerId = attackerId, Type = PomType.FIRE, X = 2, Y = 2 };
        state.Poms[1] = new SimPom { OwnerId = defenderId, Type = PomType.PLANT, X = 2, Y = 2 };
        state.PomCount = 2;

        SimGameState.TerrainTypeMap = new Dictionary<(int, int), TerrainType>();
        SimGameState.TerrainTypeMap[(2, 2)] = TerrainType.SAVANNA;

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

        state.ApplyFightingAction(attackerId, ref action, config, new Random(42));

        Assert.Equal(1, state.PomCount);
        Assert.Equal(attackerId, state.Poms[0].OwnerId);
        Assert.True(state.Poms[0].ActedThisPhase);
    }

    [Fact]
    public void ApplyAction_RoutesCorrectly()
    {
        var state = CreateEmptyState();
        short ownerId = (short)Random.Shared.Next(1, 10000);
        short pomId = (short)Random.Shared.Next(1, 10000);

        state.Poms[0] = new SimPom { PomId = pomId, OwnerId = ownerId, X = 0, Y = 0 };
        state.PomCount = 1;

        var action = new Action
        {
            Type = ActionType.Movement,
            MovePomType = PomType.WATER,
            MoveCount = 1,
            MoveFromX = 0,
            MoveFromY = 0,
            MoveToX = 5,
            MoveToY = 5
        };

        state.ApplyAction(ownerId, ref action, MatchConfig.Default, new Random(42));

        Assert.Equal(5, state.Poms[0].X);
        Assert.Equal(5, state.Poms[0].Y);
    }

    [Fact]
    public void ApplyPlacementAction_WithAffordableCost_UpdatesState()
    {
        // Arrange
        short aiPlayerId = (short)Random.Shared.Next(1, 10000);
        var state = Helpers.CreateEmptyState(PhaseType.SUPPLY_PHASE, 2, 10, 5);
        state.Player = new SimPlayer
        {
            PlayerId = aiPlayerId,
            OwnedBerries = 10,
            SpentBerries = 0
        };

        var config = MatchConfig.Default;
        config.Poms[PomType.WATER].Cost = 2;
        config.Poms[PomType.PLANT].Cost = 3;

        var action = new PomomonAI.MCTS.Action
        {
            Type = PomomonAI.MCTS.ActionType.Placement,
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
        short aiPlayerId = (short)Random.Shared.Next(1, 10000);
        var state = Helpers.CreateEmptyState(PhaseType.SUPPLY_PHASE, 2, 10, 5);
        state.Player = new SimPlayer
        {
            PlayerId = aiPlayerId,
            OwnedBerries = 5,
            SpentBerries = 0
        };

        var config = MatchConfig.Default;
        config.Poms[PomType.FIRE].Cost = 4;

        var action = new PomomonAI.MCTS.Action
        {
            Type = PomomonAI.MCTS.ActionType.Placement,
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
        short aiPlayerId = (short)Random.Shared.Next(1, 10000);
        short enemyPlayerId = (short)Random.Shared.Next(1, 10000);
        var state = Helpers.CreateEmptyState(PhaseType.SUPPLY_PHASE, 2, 10, 5);
        state.EnemyCount = 1;
        state.Player = new SimPlayer { PlayerId = aiPlayerId, OwnedBerries = 10 };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyPlayerId, OwnedBerries = 8, SpentBerries = 0 };

        var config = MatchConfig.Default;
        config.Poms[PomType.PLANT].Cost = 3;

        var action = new PomomonAI.MCTS.Action
        {
            Type = PomomonAI.MCTS.ActionType.Placement,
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

    [Fact]
    public void UpdateTerritoryOwnership_CapturesIfThresholdMet()
    {
        var state = CreateEmptyState();
        short p1Id = 1;
        short p2Id = 2;

        state.Player = new SimPlayer { PlayerId = p1Id };
        state.Enemies[0] = new SimPlayer { PlayerId = p2Id };
        state.EnemyCount = 1;

        state.Territories[0] = new SimTerritory { X = 2, Y = 2, OwnerId = p2Id, TileType = TileType.NORMAL };
        SimGameState.TerritoryIndexMap[(2, 2)] = 0;
        state.TerritoryCount = 1;

        // Player 1 has 3 Poms on (2,2)
        state.Poms[0] = new SimPom { OwnerId = p1Id, X = 2, Y = 2 };
        state.Poms[1] = new SimPom { OwnerId = p1Id, X = 2, Y = 2 };
        state.Poms[2] = new SimPom { OwnerId = p1Id, X = 2, Y = 2 };
        // Player 2 has 1 Pom on (2,2)
        state.Poms[3] = new SimPom { OwnerId = p2Id, X = 2, Y = 2 };
        state.PomCount = 4;

        var config = MatchConfig.Default;
        config.Match.PomsToCaptureTile = new Dictionary<TileType, int> { { TileType.NORMAL, 2 } };

        state.UpdateTerritoryOwnership(2, 2, config);

        Assert.Equal(p1Id, state.Territories[0].OwnerId);
    }

    [Fact]
    public void UpdateTerritoryOwnership_DoesNotCaptureIfTie()
    {
        var state = CreateEmptyState();
        short p1Id = 1;
        short p2Id = 2;

        state.Player = new SimPlayer { PlayerId = p1Id };
        state.Enemies[0] = new SimPlayer { PlayerId = p2Id };
        state.EnemyCount = 1;

        state.Territories[0] = new SimTerritory { X = 2, Y = 2, OwnerId = p2Id, TileType = TileType.NORMAL };
        SimGameState.TerritoryIndexMap[(2, 2)] = 0;
        state.TerritoryCount = 1;

        // Player 1 has 2 Poms on (2,2)
        state.Poms[0] = new SimPom { OwnerId = p1Id, X = 2, Y = 2 };
        state.Poms[1] = new SimPom { OwnerId = p1Id, X = 2, Y = 2 };
        // Player 2 has 2 Poms on (2,2)
        state.Poms[2] = new SimPom { OwnerId = p2Id, X = 2, Y = 2 };
        state.Poms[3] = new SimPom { OwnerId = p2Id, X = 2, Y = 2 };
        state.PomCount = 4;

        var config = MatchConfig.Default;
        config.Match.PomsToCaptureTile = new Dictionary<TileType, int> { { TileType.NORMAL, 2 } };

        state.UpdateTerritoryOwnership(2, 2, config);

        // Remains p2Id because it was a tie
        Assert.Equal(p2Id, state.Territories[0].OwnerId);
    }

    [Fact]
    public void UpdateTerritoryOwnership_DoesNotCaptureIfThresholdNotMet()
    {
        var state = CreateEmptyState();
        short p1Id = 1;
        short p2Id = 2;

        state.Player = new SimPlayer { PlayerId = p1Id };
        state.Enemies[0] = new SimPlayer { PlayerId = p2Id };
        state.EnemyCount = 1;

        state.Territories[0] = new SimTerritory { X = 2, Y = 2, OwnerId = p2Id, TileType = TileType.NORMAL };
        SimGameState.TerritoryIndexMap[(2, 2)] = 0;
        state.TerritoryCount = 1;

        // Player 1 has 2 Poms on (2,2)
        state.Poms[0] = new SimPom { OwnerId = p1Id, X = 2, Y = 2 };
        state.Poms[1] = new SimPom { OwnerId = p1Id, X = 2, Y = 2 };
        state.PomCount = 2;

        var config = MatchConfig.Default;
        config.Match.PomsToCaptureTile = new Dictionary<TileType, int> { { TileType.NORMAL, 3 } };

        state.UpdateTerritoryOwnership(2, 2, config);

        // Remains p2Id because Player 1 does not meet threshold 3
        Assert.Equal(p2Id, state.Territories[0].OwnerId);
    }
}

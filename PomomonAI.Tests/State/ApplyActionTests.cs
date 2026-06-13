using PomomonAI.DUCT;
using PomomonAI.State;
using PomomonShared.Models;
using Action = PomomonAI.DUCT.Action;

namespace PomomonAI.Tests.State;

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

        state.ApplyMovementAction(ownerId, ref action);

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
        state.ApplyMovementAction(otherPlayerId, ref action);

        // Coordinates should remain unchanged
        Assert.Equal(1, state.Poms[0].X);
        Assert.Equal(1, state.Poms[0].Y);
    }

    [Fact]
    public void ApplyFightingAction_CallsCombatEvaluator()
    {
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
}

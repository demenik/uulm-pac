using PomomonAI.MCTS;
using PomomonAI.State;
using PomomonShared.Models;
using Action = PomomonAI.MCTS.Action;

namespace PomomonAI.Tests.MCTS;

[Collection("MCTSTests")]
public class ActionTests
{
    [Fact]
    public void AggregateToPayload_PlacementPhase_AggregatesCorrectly()
    {
        var mapper = new GuidMapper();
        var actions = new List<Action>
        {
            new Action { Type = ActionType.Placement, PlaceX = 0, PlaceY = 0, PlaceWaterCount = 1, PlacePlantCount = 0, PlaceFireCount = 0 },
            new Action { Type = ActionType.Placement, PlaceX = 0, PlaceY = 0, PlaceWaterCount = 0, PlacePlantCount = 2, PlaceFireCount = 0 },
            new Action { Type = ActionType.Placement, PlaceX = 1, PlaceY = 1, PlaceWaterCount = 0, PlacePlantCount = 0, PlaceFireCount = 3 }
        };

        var state = new SimGameState(new SimPlayer[0], new SimPom[0], new SimTerritory[0]);

        var payload = Action.AggregateToPayload(actions, PhaseType.PLACEMENT_PHASE, in state, mapper);

        var placeUpdate = Assert.IsType<PomPlacementData>(payload);
        Assert.Equal(2, placeUpdate.Placements.Count);

        var place0 = placeUpdate.Placements.Find(p => p.X == 0 && p.Y == 0);
        Assert.NotNull(place0);
        Assert.Equal(1, place0.Amount.Water);
        Assert.Equal(2, place0.Amount.Plant);

        var place1 = placeUpdate.Placements.Find(p => p.X == 1 && p.Y == 1);
        Assert.NotNull(place1);
        Assert.Equal(3, place1.Amount.Fire);
    }

    [Fact]
    public void AggregateToPayload_MovementPhase_AggregatesCorrectly()
    {
        var mapper = new GuidMapper();
        var pomId1 = Guid.NewGuid();
        var pomId2 = Guid.NewGuid();

        var actions = new List<Action>
        {
            new Action
            {
                Type = ActionType.Movement,
                MoveFromX = 0,
                MoveFromY = 0,
                MovePomType = PomType.WATER,
                MoveCount = 1,
                MoveToX = 2,
                MoveToY = 2,
                MoveWaterRoute = true,
            },
            new Action
            {
                Type = ActionType.Movement,
                MoveFromX = 0,
                MoveFromY = 0,
                MovePomType = PomType.WATER,
                MoveCount = 1,
                MoveToX = 3,
                MoveToY = 3,
                MoveWaterRoute = false,
            },
        };

        var state = new SimGameState(new SimPlayer[0], new SimPom[10], new SimTerritory[0]);
        state.Player = new SimPlayer { PlayerId = 1 };
        state.AddPom(new SimPom { PomId = mapper.GetOrAdd(pomId1), OwnerId = 1, X = 0, Y = 0, Type = PomType.WATER });
        state.AddPom(new SimPom { PomId = mapper.GetOrAdd(pomId2), OwnerId = 1, X = 0, Y = 0, Type = PomType.WATER });

        var payload = Action.AggregateToPayload(actions, PhaseType.MOVEMENT_PHASE, in state, mapper);

        var moveUpdate = Assert.IsType<PomMovementData>(payload);
        Assert.Equal(2, moveUpdate.Moves.Count);

        var move1 = moveUpdate.Moves.Find(m => m.PomId == pomId1);
        Assert.NotNull(move1);
        Assert.Equal(2, move1.To.X);
        Assert.Equal(2, move1.To.Y);
        Assert.True(move1.WaterRoute);

        var move2 = moveUpdate.Moves.Find(m => m.PomId == pomId2);
        Assert.NotNull(move2);
        Assert.False(move2.WaterRoute);
    }

    [Fact]
    public void AggregateToPayload_Fighting_TakesAllActions()
    {
        var mapper = new GuidMapper();
        var target1 = Guid.NewGuid();
        var target2 = Guid.NewGuid();

        var actions = new List<Action>
        {
            new Action { Type = ActionType.Fighting, FightTargetId = mapper.GetOrAdd(target1), FightX = 1, FightY = 1 },
            new Action { Type = ActionType.Fighting, FightTargetId = mapper.GetOrAdd(target2), FightX = 2, FightY = 2 }
        };

        var state = new SimGameState(new SimPlayer[0], new SimPom[0], new SimTerritory[0]);

        var payload = Action.AggregateToPayload(actions, PhaseType.FIGHT_PHASE, in state, mapper);

        var fightUpdate = Assert.IsType<PomFightData>(payload);
        Assert.Equal(2, fightUpdate.Attacks.Count);
        Assert.Equal(target1, fightUpdate.Attacks[0].Target);
        Assert.Equal(1, fightUpdate.Attacks[0].X);
        Assert.Equal(1, fightUpdate.Attacks[0].Y);
        Assert.Equal(target2, fightUpdate.Attacks[1].Target);
        Assert.Equal(2, fightUpdate.Attacks[1].X);
        Assert.Equal(2, fightUpdate.Attacks[1].Y);
    }

    [Fact]
    public void AggregateToPayload_UnexpectedPhase_ThrowsInvalidOperationException()
    {
        var mapper = new GuidMapper();
        var actions = new List<Action>();
        var state = new SimGameState(new SimPlayer[0], new SimPom[0], new SimTerritory[0]);

        Assert.Throws<InvalidOperationException>(() => Action.AggregateToPayload(actions, PhaseType.SUPPLY_PHASE, in state, mapper));
    }
}

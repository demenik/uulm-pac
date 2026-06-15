using PomomonAI.DUCT;
using PomomonAI.State;
using PomomonShared.Models;
using Action = PomomonAI.DUCT.Action;

namespace PomomonAI.Tests.DUCT;

public class ActionGeneratorTests
{
    private SimGameState CreateBaseState(PhaseType phase)
    {
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.CurrentPhase = phase;
        return state;
    }

    private MatchConfig CreateMatchConfig()
    {
        return MatchConfig.Default;
    }

    [Theory]
    [InlineData(PhaseType.SUPPLY_PHASE)]
    [InlineData(PhaseType.END_PHASE)]
    public void GetPossibleMoves_ReturnsPassMove_WhenNoMovesAvailable(PhaseType phase)
    {
        var state = CreateBaseState(phase);
        var config = CreateMatchConfig();
        Span<Action> buffer = stackalloc Action[10];

        int count = ActionGenerator.GetPossibleMoves(ref state, Guid.NewGuid(), config, buffer);

        Assert.Equal(1, count);
        Assert.Equal(ActionType.None, buffer[0].Type);
    }

    [Fact]
    public void GetPossibleMoves_PlacementPhase_GeneratesMovesBasedOnBerries()
    {
        var state = CreateBaseState(PhaseType.PLACEMENT_PHASE);
        var config = CreateMatchConfig();
        var playerId = Guid.NewGuid();

        state.Player = new SimPlayer { PlayerId = playerId, OwnedBerries = 8 };
        state.Territories[0] = new SimTerritory { OwnerId = playerId, X = 1, Y = 1 };
        state.TerritoryCount = 1;

        Span<Action> buffer = stackalloc Action[10];
        int count = ActionGenerator.GetPossibleMoves(ref state, playerId, config, buffer);

        // Expect Water(8/2=4), Plant(8/3=2), Fire(8/4=2) -> 3 valid actions
        Assert.Equal(3, count);

        // Water
        Assert.Equal(ActionType.Placement, buffer[0].Type);
        Assert.Equal(4, buffer[0].PlaceWaterCount);

        // Plant
        Assert.Equal(ActionType.Placement, buffer[1].Type);
        Assert.Equal(2, buffer[1].PlacePlantCount);

        // Fire
        Assert.Equal(ActionType.Placement, buffer[2].Type);
        Assert.Equal(2, buffer[2].PlaceFireCount);
    }

    [Fact]
    public void GetPossibleMoves_PlacementPhase_EnemyBerries()
    {
        var state = CreateBaseState(PhaseType.PLACEMENT_PHASE);
        var config = CreateMatchConfig();
        var playerId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();

        state.Player = new SimPlayer { PlayerId = playerId, OwnedBerries = 0 };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyId, OwnedBerries = 5 };
        state.EnemyCount = 1;

        state.Territories[0] = new SimTerritory { OwnerId = enemyId, X = 2, Y = 2 };
        state.TerritoryCount = 1;

        Span<Action> buffer = stackalloc Action[10];
        int count = ActionGenerator.GetPossibleMoves(ref state, enemyId, config, buffer);

        // Expect Water(5/2=2), Plant(5/3=1), Fire(5/4=1)
        Assert.Equal(3, count);
        Assert.Equal(2, buffer[0].PlaceWaterCount);
        Assert.Equal(1, buffer[1].PlacePlantCount);
        Assert.Equal(1, buffer[2].PlaceFireCount);
    }

    [Fact]
    public void GetPossibleMoves_MovementPhase_GeneratesMovesToNeighbors()
    {
        var state = CreateBaseState(PhaseType.MOVEMENT_PHASE);
        var config = CreateMatchConfig();
        var playerId = Guid.NewGuid();
        var pomId = Guid.NewGuid();

        SimGameState.NeighborMap = new (int X, int Y)[5, 5][];
        SimGameState.NeighborMap[2, 2] = new[] { (2, 1), (3, 2), (2, 3), (1, 2) }; // 4 mock neighbors

        state.Poms[0] = new SimPom { OwnerId = playerId, PomId = pomId, X = 2, Y = 2 };
        state.PomCount = 1;

        Span<Action> buffer = stackalloc Action[10];
        int count = ActionGenerator.GetPossibleMoves(ref state, playerId, config, buffer);

        Assert.Equal(4, count);
        Assert.All(buffer.Slice(0, count).ToArray(), a =>
        {
            Assert.Equal(ActionType.Movement, a.Type);
            Assert.Equal(pomId, a.MovePomId);
        });

        Assert.Equal(2, buffer[0].MoveToX);
        Assert.Equal(1, buffer[0].MoveToY);
        Assert.Equal(3, buffer[1].MoveToX);
        Assert.Equal(2, buffer[1].MoveToY);
    }

    [Fact]
    public void GetPossibleMoves_FightPhase_FindsEnemiesOnSameTile()
    {
        var state = CreateBaseState(PhaseType.FIGHT_PHASE);
        var config = CreateMatchConfig();
        var playerId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();

        state.Poms[0] = new SimPom { OwnerId = playerId, X = 3, Y = 3 };
        state.Poms[1] = new SimPom { OwnerId = enemyId, X = 3, Y = 3 }; // Target
        state.Poms[2] = new SimPom { OwnerId = enemyId, X = 4, Y = 4 }; // Not on same tile
        state.PomCount = 3;

        Span<Action> buffer = stackalloc Action[10];
        int count = ActionGenerator.GetPossibleMoves(ref state, playerId, config, buffer);

        Assert.Equal(1, count);
        Assert.Equal(ActionType.Fighting, buffer[0].Type);
        Assert.Equal(enemyId, buffer[0].FightTargetId);
        Assert.Equal(3, buffer[0].FightX);
        Assert.Equal(3, buffer[0].FightY);
    }
}

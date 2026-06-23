using PomomonAI.MCTS;
using PomomonAI.State;
using PomomonShared.Models;
using Action = PomomonAI.MCTS.Action;

namespace PomomonAI.Tests.DUCT;

public class ActionGeneratorTests
{
    private MatchConfig CreateMatchConfig()
    {
        return MatchConfig.Default;
    }

    [Theory]
    [InlineData(PhaseType.SUPPLY_PHASE)]
    [InlineData(PhaseType.END_PHASE)]
    public void GetPossibleMoves_ReturnsPassMove_WhenNoMovesAvailable(PhaseType phase)
    {
        var state = Helpers.CreateEmptyState(phase);
        var config = CreateMatchConfig();
        Span<Action> buffer = stackalloc Action[10];

        int count = state.GetPossibleMoves((short)Random.Shared.Next(1, 10000), config, buffer);

        Assert.Equal(1, count);
        Assert.Equal(ActionType.None, buffer[0].Type);
    }

    [Fact]
    public void GetPossibleMoves_PlacementPhase_GeneratesMovesBasedOnBerries()
    {
        var state = Helpers.CreateEmptyState(PhaseType.PLACEMENT_PHASE);
        var config = CreateMatchConfig();
        short playerId = (short)Random.Shared.Next(1, 10000);

        state.Player = new SimPlayer { PlayerId = playerId, OwnedBerries = 8 };
        state.Territories[0] = new SimTerritory { OwnerId = playerId, X = 1, Y = 1 };
        state.TerritoryCount = 1;

        Span<Action> buffer = stackalloc Action[10];
        int count = state.GetPossibleMoves(playerId, config, buffer);

        // Expect None + Water(8/2=4, so 1..4), Plant(8/3=2, so 1..2), Fire(8/4=2, so 1..2) -> 9 valid actions
        Assert.Equal(9, count);

        // Water
        Assert.Equal(ActionType.Placement, buffer[4].Type);
        Assert.Equal(4, buffer[4].PlaceWaterCount);

        // Plant
        Assert.Equal(ActionType.Placement, buffer[6].Type);
        Assert.Equal(2, buffer[6].PlacePlantCount);

        // Fire
        Assert.Equal(ActionType.Placement, buffer[8].Type);
        Assert.Equal(2, buffer[8].PlaceFireCount);
    }

    [Fact]
    public void GetPossibleMoves_PlacementPhase_EnemyBerries()
    {
        var state = Helpers.CreateEmptyState(PhaseType.PLACEMENT_PHASE);
        var config = CreateMatchConfig();
        short playerId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);

        state.Player = new SimPlayer { PlayerId = playerId, OwnedBerries = 0 };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyId, OwnedBerries = 5 };
        state.EnemyCount = 1;

        state.Territories[0] = new SimTerritory { OwnerId = enemyId, X = 2, Y = 2 };
        state.TerritoryCount = 1;

        Span<Action> buffer = stackalloc Action[10];
        int count = state.GetPossibleMoves(enemyId, config, buffer);

        // Expect None + Water(5/2=2, so 1..2), Plant(5/3=1, so 1..1), Fire(5/4=1, so 1..1) -> 5 valid actions
        Assert.Equal(5, count);
        Assert.Equal(2, buffer[2].PlaceWaterCount);
        Assert.Equal(1, buffer[3].PlacePlantCount);
        Assert.Equal(1, buffer[4].PlaceFireCount);
    }

    [Fact]
    public void GetPossibleMoves_MovementPhase_GeneratesMovesToNeighbors()
    {
        var state = Helpers.CreateEmptyState(PhaseType.MOVEMENT_PHASE);
        var config = CreateMatchConfig();
        short playerId = (short)Random.Shared.Next(1, 10000);
        short pomId = (short)Random.Shared.Next(1, 10000);

        SimGameState.NeighborMap = new Dictionary<(int, int), (int, int)[]>();
        SimGameState.NeighborMap[(2, 2)] = new[] { (2, 1), (3, 2), (2, 3), (1, 2) }; // 4 mock neighbors

        state.Poms[0] = new SimPom { OwnerId = playerId, PomId = pomId, X = 2, Y = 2 };
        state.PomCount = 1;

        Span<Action> buffer = stackalloc Action[10];
        int count = state.GetPossibleMoves(playerId, config, buffer);

        Assert.Equal(6, count);
        Assert.Equal(ActionType.None, buffer[0].Type);
        Assert.All(buffer.Slice(1, count - 1).ToArray(), a =>
        {
            Assert.Equal(ActionType.Movement, a.Type);
            Assert.Equal(2, a.MoveFromX);
        });

        Assert.Equal(2, buffer[1].MoveToX);
        Assert.Equal(1, buffer[1].MoveToY);
        Assert.Equal(3, buffer[2].MoveToX);
        Assert.Equal(2, buffer[2].MoveToY);
    }

    [Fact]
    public void GetPossibleMoves_FightPhase_FindsEnemiesOnSameTile()
    {
        var state = Helpers.CreateEmptyState(PhaseType.FIGHT_PHASE);
        var config = CreateMatchConfig();
        short playerId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);

        state.Poms[0] = new SimPom { OwnerId = playerId, X = 3, Y = 3 };
        state.Poms[1] = new SimPom { OwnerId = enemyId, X = 3, Y = 3 }; // Target
        state.Poms[2] = new SimPom { OwnerId = enemyId, X = 4, Y = 4 }; // Not on same tile
        state.PomCount = 3;

        Span<Action> buffer = stackalloc Action[10];
        int count = state.GetPossibleMoves(playerId, config, buffer);

        Assert.Equal(2, count);
        Assert.Equal(ActionType.None, buffer[0].Type);
        Assert.Equal(ActionType.Fighting, buffer[1].Type);
        Assert.Equal(enemyId, buffer[1].FightTargetId);
        Assert.Equal(3, buffer[1].FightX);
        Assert.Equal(3, buffer[1].FightY);
    }
}

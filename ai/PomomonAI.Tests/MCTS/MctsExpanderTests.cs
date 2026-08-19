using PomomonAI.MCTS;
using PomomonAI.State;
using PomomonShared.Models;
using Action = PomomonAI.MCTS.Action;

namespace PomomonAI.Tests.DUCT;

public class MctsExpanderTests
{
    [Fact]
    public void Expand_GeneratesNodesAndLinksThem()
    {
        var tree = new MctsTree(100);
        int rootIndex = tree.AllocateNode(-1, -1);

        var state = Helpers.CreateEmptyState(PhaseType.PLACEMENT_PHASE);
        var config = MatchConfig.Default;
        short playerId = (short)Random.Shared.Next(1, 10000);

        state.Player = new SimPlayer { PlayerId = playerId, OwnedBerries = 10 };
        state.Territories[0] = new SimTerritory { OwnerId = playerId, X = 0, Y = 0 };
        state.TerritoryCount = 1;

        Action[] actionLookup = new Action[100];
        int actionCount = 0;

        MctsExpander.Expand(tree, rootIndex, ref state, playerId, config, actionLookup, ref actionCount);

        // Expecting 11 actions generated for 10 berries (None + Water: 1..5, Plant: 1..3, Fire: 1..2)
        Assert.Equal(11, actionCount);

        Assert.Equal(12, tree.NodeCount); // Root + 11 children

        ref MctsNode root = ref tree.GetNode(rootIndex);
        Assert.NotEqual(-1, root.FirstChildIndex);

        int child1 = root.FirstChildIndex;
        ref MctsNode c1 = ref tree.GetNode(child1);
        Assert.Equal(rootIndex, c1.ParentIndex);
        Assert.Equal(0, c1.MoveIndex);
        Assert.NotEqual(-1, c1.NextSiblingIndex);

        // Verify Lookup table
        Assert.Equal(ActionType.Placement, actionLookup[5].Type);
        Assert.Equal(5, actionLookup[5].PlaceWaterCount);

        Assert.Equal(ActionType.Placement, actionLookup[8].Type);
        Assert.Equal(3, actionLookup[8].PlacePlantCount);

        Assert.Equal(ActionType.Placement, actionLookup[10].Type);
        Assert.Equal(2, actionLookup[10].PlaceFireCount);
    }

    [Fact]
    public void Expand_AbortsWhenTreeIsFull()
    {
        var tree = new MctsTree(2); // Only space for 2 nodes
        int rootIndex = tree.AllocateNode(-1, -1);

        var state = Helpers.CreateEmptyState(PhaseType.PLACEMENT_PHASE);
        var config = MatchConfig.Default;
        short playerId = (short)Random.Shared.Next(1, 10000);

        state.Player = new SimPlayer { PlayerId = playerId, OwnedBerries = 10 };
        state.Territories[0] = new SimTerritory { OwnerId = playerId, X = 0, Y = 0 };
        state.TerritoryCount = 1;

        Action[] actionLookup = new Action[100];
        int actionCount = 0;

        MctsExpander.Expand(tree, rootIndex, ref state, playerId, config, actionLookup, ref actionCount);

        // Tree is full, it should have allocated only 1 child
        Assert.Equal(2, tree.NodeCount); // Root + 1 child

        ref MctsNode root = ref tree.GetNode(rootIndex);
        Assert.NotEqual(-1, root.FirstChildIndex);

        int child1 = root.FirstChildIndex;
        ref MctsNode c1 = ref tree.GetNode(child1);
        Assert.Equal(-1, c1.NextSiblingIndex); // No further children were linked
    }

    [Fact]
    public void Expand_DoesNotCrashWhenLookupTableFull()
    {
        var tree = new MctsTree(100);
        int rootIndex = tree.AllocateNode(-1, -1);

        var state = Helpers.CreateEmptyState(PhaseType.PLACEMENT_PHASE);
        state.Player = new SimPlayer { PlayerId = (short)Random.Shared.Next(1, 10000), OwnedBerries = 100 };
        state.Territories[0] = new SimTerritory { OwnerId = state.Player.PlayerId, X = 0, Y = 0 };
        state.TerritoryCount = 1;

        Action[] actionLookup = new Action[1]; // Very small lookup table
        int actionCount = 0;

        // Shouldn't throw IndexOutOfRangeException
        MctsExpander.Expand(tree, rootIndex, ref state, state.Player.PlayerId, MatchConfig.Default, actionLookup, ref actionCount);

        // Expansion is stopped when the lookup table is full to prevent exceptions
        // NodeCount will be 2 (1 root node + 1 child node fitting into actionLookup).
        Assert.Equal(2, tree.NodeCount);
    }
}

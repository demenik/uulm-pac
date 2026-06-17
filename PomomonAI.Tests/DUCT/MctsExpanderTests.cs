using PomomonAI.DUCT;
using PomomonAI.State;
using PomomonShared.Models;
using Action = PomomonAI.DUCT.Action;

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
        var playerId = Guid.NewGuid();

        state.Player = new SimPlayer { PlayerId = playerId, OwnedBerries = 10 };
        state.Territories[0] = new SimTerritory { OwnerId = playerId, X = 0, Y = 0 };
        state.TerritoryCount = 1;

        Action[] actionLookup = new Action[100];
        int actionCount = 0;

        MctsExpander.Expand(tree, rootIndex, ref state, playerId, config, actionLookup, ref actionCount);

        // Expecting 3 actions generated for 10 berries (Water: 5, Plant: 3, Fire: 2)
        Assert.Equal(3, actionCount);

        Assert.Equal(4, tree.NodeCount); // Root + 3 children

        ref MctsNode root = ref tree.GetNode(rootIndex);
        Assert.NotEqual(-1, root.FirstChildIndex);

        int child1 = root.FirstChildIndex;
        ref MctsNode c1 = ref tree.GetNode(child1);
        Assert.Equal(rootIndex, c1.ParentIndex);
        Assert.Equal(0, c1.MoveIndex);
        Assert.NotEqual(-1, c1.NextSiblingIndex);

        int child2 = c1.NextSiblingIndex;
        ref MctsNode c2 = ref tree.GetNode(child2);
        Assert.Equal(rootIndex, c2.ParentIndex);
        Assert.Equal(1, c2.MoveIndex);
        Assert.NotEqual(-1, c2.NextSiblingIndex);

        int child3 = c2.NextSiblingIndex;
        ref MctsNode c3 = ref tree.GetNode(child3);
        Assert.Equal(rootIndex, c3.ParentIndex);
        Assert.Equal(2, c3.MoveIndex);
        Assert.Equal(-1, c3.NextSiblingIndex); // Last child

        // Verify Lookup table
        Assert.Equal(ActionType.Placement, actionLookup[0].Type);
        Assert.Equal(5, actionLookup[0].PlaceWaterCount);

        Assert.Equal(ActionType.Placement, actionLookup[1].Type);
        Assert.Equal(3, actionLookup[1].PlacePlantCount);

        Assert.Equal(ActionType.Placement, actionLookup[2].Type);
        Assert.Equal(2, actionLookup[2].PlaceFireCount);
    }

    [Fact]
    public void Expand_AbortsWhenTreeIsFull()
    {
        var tree = new MctsTree(2); // Only space for 2 nodes
        int rootIndex = tree.AllocateNode(-1, -1);

        var state = Helpers.CreateEmptyState(PhaseType.PLACEMENT_PHASE);
        var config = MatchConfig.Default;
        var playerId = Guid.NewGuid();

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
        state.Player = new SimPlayer { PlayerId = Guid.NewGuid(), OwnedBerries = 100 };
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

using PomomonAI.DUCT;

namespace PomomonAI.Tests.DUCT;

public class MctsTreeTests
{
    [Theory]
    [InlineData(10)]
    [InlineData(100)]
    public void AllocateNode_IncreasesNodeCountAndInitializesCorrectly(int capacity)
    {
        var tree = new MctsTree(capacity);

        int rootIndex = tree.AllocateNode(parentIndex: -1, moveIndex: -1);

        Assert.Equal(1, tree.NodeCount);
        Assert.Equal(0, rootIndex);

        ref MctsNode root = ref tree.GetNode(rootIndex);
        Assert.Equal(-1, root.ParentIndex);
        Assert.Equal(-1, root.FirstChildIndex);
        Assert.Equal(-1, root.NextSiblingIndex);
        Assert.Equal(-1, root.MoveIndex);
        Assert.Equal(0f, root.TotalReward);
        Assert.Equal(0, root.Visits);
    }

    [Fact]
    public void AllocateNode_ThrowsException_WhenCapacityReached()
    {
        var tree = new MctsTree(2);
        tree.AllocateNode(-1, -1);
        tree.AllocateNode(0, 1);

        var exception = Assert.Throws<InvalidOperationException>(() => tree.AllocateNode(0, 2));
        Assert.Equal("Maximum node capacity reached.", exception.Message);
    }

    [Fact]
    public void Reset_ResetsNodeCountButKeepsArray()
    {
        var tree = new MctsTree(5);
        tree.AllocateNode(-1, -1);
        tree.AllocateNode(0, 1);
        Assert.Equal(2, tree.NodeCount);

        tree.Reset();

        Assert.Equal(0, tree.NodeCount);

        // Ensure we can allocate again from the beginning
        int newIndex = tree.AllocateNode(-1, -1);
        Assert.Equal(0, newIndex);
        Assert.Equal(1, tree.NodeCount);
    }

    [Fact]
    public void RefReturn_AllowsModifyingNodesInPlace()
    {
        var tree = new MctsTree(5);
        int index = tree.AllocateNode(-1, -1);

        ref MctsNode node = ref tree.GetNode(index);
        node.Visits++;
        node.TotalReward += 1.5f;

        // Fetch again to ensure it was modified directly in the array, not as a copy
        ref MctsNode nodeAgain = ref tree.GetNode(index);
        Assert.Equal(1, nodeAgain.Visits);
        Assert.Equal(1.5f, nodeAgain.TotalReward);
    }
}

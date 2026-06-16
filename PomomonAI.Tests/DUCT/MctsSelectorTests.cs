using PomomonAI.DUCT;

namespace PomomonAI.Tests.DUCT;

public class MctsSelectorTests
{
    private readonly MctsTree _tree;

    public MctsSelectorTests()
    {
        _tree = new MctsTree(100);
    }

    [Fact]
    public void SelectChild_ShouldReturnUnvisitedChildFirst()
    {
        // Arrange
        int rootIndex = _tree.AllocateNode(-1, -1);
        ref var root = ref _tree.GetNode(rootIndex);
        root.Visits = 1;

        int child1 = _tree.AllocateNode(rootIndex, 1);
        int child2 = _tree.AllocateNode(rootIndex, 2);

        root.FirstChildIndex = child1;
        _tree.GetNode(child1).NextSiblingIndex = child2;

        _tree.GetNode(child1).Visits = 1;
        _tree.GetNode(child1).TotalReward = 0.5f;

        _tree.GetNode(child2).Visits = 0; // Unvisited

        // Act
        int selectedIdx = MctsSelector.SelectChild(_tree, rootIndex);

        // Assert
        Assert.Equal(child2, selectedIdx);
    }

    [Fact]
    public void SelectChild_ShouldUseUCB1WhenAllVisited()
    {
        // Arrange
        int rootIndex = _tree.AllocateNode(-1, -1);
        ref var root = ref _tree.GetNode(rootIndex);
        root.Visits = 10;

        int child1 = _tree.AllocateNode(rootIndex, 1);
        int child2 = _tree.AllocateNode(rootIndex, 2);

        root.FirstChildIndex = child1;
        _tree.GetNode(child1).NextSiblingIndex = child2;

        // Child 1: High visits, low reward
        _tree.GetNode(child1).Visits = 8;
        _tree.GetNode(child1).TotalReward = 2.0f;

        // Child 2: Low visits, high reward
        _tree.GetNode(child2).Visits = 2;
        _tree.GetNode(child2).TotalReward = 1.8f;

        // Act
        int selectedIdx = MctsSelector.SelectChild(_tree, rootIndex);

        // Assert
        Assert.Equal(child2, selectedIdx);
    }
}

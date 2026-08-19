using PomomonAI.MCTS;

namespace PomomonAI.Tests.DUCT;

public class MctsBackpropagatorTests
{
    private readonly MctsTree _tree;

    public MctsBackpropagatorTests() => _tree = new MctsTree(10);

    [Fact]
    public void Backpropagate_UpdatesVisitsAndRewardUpToRoot()
    {
        // Arrange
        int rootIdx = _tree.AllocateNode(-1, -1);
        int childIdx = _tree.AllocateNode(rootIdx, 1);
        int leafIdx = _tree.AllocateNode(childIdx, 2);

        float reward = 0.5f;

        // Act
        MctsBackpropagator.Backpropagate(_tree, leafIdx, reward);

        // Assert
        Assert.Equal(1, _tree.GetNode(leafIdx).Visits);
        Assert.Equal(0.5f, _tree.GetNode(leafIdx).TotalReward);

        Assert.Equal(1, _tree.GetNode(childIdx).Visits);
        Assert.Equal(0.5f, _tree.GetNode(childIdx).TotalReward);

        Assert.Equal(1, _tree.GetNode(rootIdx).Visits);
        Assert.Equal(0.5f, _tree.GetNode(rootIdx).TotalReward);
    }

    [Fact]
    public void Backpropagate_AccumulatesValuesOverMultipleCalls()
    {
        // Arrange
        int rootIdx = _tree.AllocateNode(-1, -1);
        int childIdx = _tree.AllocateNode(rootIdx, 1);

        // Act
        MctsBackpropagator.Backpropagate(_tree, childIdx, 1.0f);
        MctsBackpropagator.Backpropagate(_tree, childIdx, -0.5f);
        MctsBackpropagator.Backpropagate(_tree, rootIdx, 0.2f); // Root only gets updated directly once more

        // Assert
        Assert.Equal(2, _tree.GetNode(childIdx).Visits);
        Assert.Equal(0.5f, _tree.GetNode(childIdx).TotalReward);

        Assert.Equal(3, _tree.GetNode(rootIdx).Visits);
        Assert.Equal(0.7f, _tree.GetNode(rootIdx).TotalReward);
    }
}

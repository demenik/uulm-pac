using PomomonAI.Configuration;
using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class ComputeValueTests
{
    [Fact]
    public void ComputeValue_NoEnemies_ReturnsPositive()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        var state = Helpers.CreateState(aiId, aiBerries: 10, enemies: [], pomsByOwner: [(aiId, 2)]);

        double value = state.ComputeValue(HeuristicWeights.Default);

        Assert.True(value > 0);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 10)]
    public void ComputeValue_Eliminated_ReturnsMinValue(int pomCount, int berries)
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        var state = Helpers.CreateState(aiId, berries, enemies: [], pomsByOwner: [(aiId, pomCount)]);

        double value = state.ComputeValue(HeuristicWeights.Default);

        Assert.Equal(-1.0, value);
    }

    [Fact]
    public void ComputeValue_AheadOfEnemy_ReturnsPositive()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);
        var state = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 5, 1)],
            pomsByOwner: [(aiId, 2), (enemyId, 1)]
        );

        double value = state.ComputeValue(HeuristicWeights.Default);

        Assert.True(value > 0, "AI is ahead, value should be positive");
    }

    [Fact]
    public void ComputeValue_AllEnemiesDisqualified_ReturnsVictory()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);
        var state = Helpers.CreateState(aiId, aiBerries: 10, enemies: [(enemyId, 10, 1)], pomsByOwner: [(aiId, 1), (enemyId, 1)]);

        state.Enemies[0].IsDisqualified = true;

        double value = state.ComputeValue(HeuristicWeights.Default);

        Assert.Equal(1.0, value);
    }

    [Fact]
    public void ComputeValue_AllEnemiesDeFactoEliminated_ReturnsVictory()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);
        // Enemy exists but has 0 poms and 0 territories
        var state = Helpers.CreateState(aiId, aiBerries: 10, enemies: [(enemyId, 10, 1)], pomsByOwner: [(aiId, 1)]);

        double value = state.ComputeValue(HeuristicWeights.Default);

        Assert.Equal(1.0, value);
    }

    [Fact]
    public void ComputeValue_BehindEnemy_ReturnsNegative()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);
        var state = Helpers.CreateState(
            aiId,
            aiBerries: 5,
            enemies: [(enemyId, 20, 3)],
            pomsByOwner: [(aiId, 1), (enemyId, 3)]
        );

        double value = state.ComputeValue(HeuristicWeights.Default);

        Assert.True(value < 0, "AI is behind, value should be negative");
    }

    [Fact]
    public void ComputeValue_MultipleEnemies_ComparesWithStrongestEnemy()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short weakEnemyId = (short)Random.Shared.Next(1, 10000);
        short strongEnemyId = (short)Random.Shared.Next(1, 10000);

        var state = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(weakEnemyId, 10, 1), (strongEnemyId, 10, 1)],
            pomsByOwner: [(aiId, 5), (weakEnemyId, 5), (strongEnemyId, 5)],
            territories: [(strongEnemyId, TileType.NORMAL)]
        );

        double value = state.ComputeValue(HeuristicWeights.Default);

        Assert.True(value < 0, "AI is worse than the strongest enemy, value should be negative");
    }

    [Theory]
    [InlineData(TileType.NORMAL)]
    [InlineData(TileType.BERRYFARM)]
    [InlineData(TileType.ARENA)]
    public void ComputeValue_WithTerritories_CorrectlyPrioritizes(TileType tileType)
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);

        SimGameState.TotalArenas = 5;
        SimGameState.DistToArenaMap.Clear();

        // Base state with equal berries/poms, but AI has a specific territory, enemy has nothing
        var stateAiHasTerritory = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [(aiId, 5), (enemyId, 5)],
            territories: [(aiId, tileType)]
        );

        // Same base state, but Enemy has the territory, AI has nothing
        var stateEnemyHasTerritory = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [(aiId, 5), (enemyId, 5)],
            territories: [(enemyId, tileType)]
        );

        stateAiHasTerritory.CurrentRound = 30;
        stateEnemyHasTerritory.CurrentRound = 30;

        double valAi = stateAiHasTerritory.ComputeValue(HeuristicWeights.Default);
        double valEnemy = stateEnemyHasTerritory.ComputeValue(HeuristicWeights.Default);

        Assert.True(valAi > 0, $"AI should have positive score when owning a {tileType}");
        Assert.True(valEnemy < 0, $"AI should have negative score when enemy owns a {tileType}");
    }

    [Fact]
    public void ComputeValue_ControlsAllArenas_ReturnsOne()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        SimGameState.TotalArenas = 2;

        var state = Helpers.CreateState(
            aiId,
            aiBerries: 0,
            enemies: [],
            pomsByOwner: [(aiId, 1)], // AI is not eliminated
            territories: [(aiId, TileType.ARENA), (aiId, TileType.ARENA)] // AI owns all 2 arenas
        );

        double value = state.ComputeValue(HeuristicWeights.Default);

        Assert.Equal(1.0, value);
    }

    [Fact]
    public void ComputeValue_PomsCloserToArena_ReturnsHigherValue()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);

        SimGameState.DistToArenaMap.Clear();
        SimGameState.DistToArenaMap[(0, 0)] = 0; // Arena
        SimGameState.DistToArenaMap[(1, 0)] = 1; // Close
        SimGameState.DistToArenaMap[(2, 0)] = 5; // Far

        // State 1: AI has Pom at (1,0) (close), Enemy has Pom at (2,0) (far)
        var stateAiClose = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [],
            territories: []
        );
        stateAiClose.PomCount = 2;
        stateAiClose.Poms[0] = new SimPom { OwnerId = aiId, X = 1, Y = 0 };
        stateAiClose.Poms[1] = new SimPom { OwnerId = enemyId, X = 2, Y = 0 };

        // State 2: AI has Pom at (2,0) (far), Enemy has Pom at (1,0) (close)
        var stateAiFar = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [],
            territories: []
        );
        stateAiFar.PomCount = 2;
        stateAiFar.Poms[0] = new SimPom { OwnerId = aiId, X = 2, Y = 0 };
        stateAiFar.Poms[1] = new SimPom { OwnerId = enemyId, X = 1, Y = 0 };

        double valAiClose = stateAiClose.ComputeValue(HeuristicWeights.Default);
        double valAiFar = stateAiFar.ComputeValue(HeuristicWeights.Default);

        Assert.True(valAiClose > valAiFar, "AI should have a higher score when its Pom is closer to an arena compared to the enemy.");
    }

    [Fact]
    public void ComputeValue_PomOnFavorableTerrain_ReturnsHigherValue()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);

        SimGameState.TerrainTypeMap.Clear();
        SimGameState.TerrainTypeMap[(1, 0)] = TerrainType.SAVANNA; // Favorable for FIRE
        SimGameState.TerrainTypeMap[(2, 0)] = TerrainType.GLACIER; // Favorable for WATER

        // State 1: AI has FIRE on SAVANNA (Favorable), Enemy has FIRE on GLACIER (Neutral)
        var stateAiFavorable = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [],
            territories: []
        );
        stateAiFavorable.PomCount = 2;
        stateAiFavorable.Poms[0] = new SimPom { OwnerId = aiId, Type = PomType.FIRE, X = 1, Y = 0 };
        stateAiFavorable.Poms[1] = new SimPom { OwnerId = enemyId, Type = PomType.FIRE, X = 2, Y = 0 };

        // State 2: AI has FIRE on GLACIER (Neutral), Enemy has FIRE on SAVANNA (Favorable)
        var stateEnemyFavorable = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [],
            territories: []
        );
        stateEnemyFavorable.PomCount = 2;
        stateEnemyFavorable.Poms[0] = new SimPom { OwnerId = aiId, Type = PomType.FIRE, X = 2, Y = 0 };
        stateEnemyFavorable.Poms[1] = new SimPom { OwnerId = enemyId, Type = PomType.FIRE, X = 1, Y = 0 };

        double valAiFavorable = stateAiFavorable.ComputeValue(HeuristicWeights.Default);
        double valEnemyFavorable = stateEnemyFavorable.ComputeValue(HeuristicWeights.Default);

        Assert.True(valAiFavorable > valEnemyFavorable, "AI should have a higher score when its Pom is on favorable terrain.");
    }

    [Fact]
    public void ComputeValue_TypeAdvantage_ReturnsHigherValue()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);

        SimGameState.TerrainTypeMap.Clear();
        SimGameState.DistToArenaMap.Clear();

        // State 1: AI has WATER, Enemy has FIRE (AI has advantage)
        var stateAiAdvantage = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [],
            territories: []
        );
        stateAiAdvantage.PomCount = 2;
        stateAiAdvantage.Poms[0] = new SimPom { OwnerId = aiId, Type = PomType.WATER, X = 1, Y = 0 };
        stateAiAdvantage.Poms[1] = new SimPom { OwnerId = enemyId, Type = PomType.FIRE, X = 2, Y = 0 };

        // State 2: AI has FIRE, Enemy has WATER (Enemy has advantage)
        var stateEnemyAdvantage = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [],
            territories: []
        );
        stateEnemyAdvantage.PomCount = 2;
        stateEnemyAdvantage.Poms[0] = new SimPom { OwnerId = aiId, Type = PomType.FIRE, X = 1, Y = 0 };
        stateEnemyAdvantage.Poms[1] = new SimPom { OwnerId = enemyId, Type = PomType.WATER, X = 2, Y = 0 };

        double valAiAdv = stateAiAdvantage.ComputeValue(HeuristicWeights.Default);
        double valEnemyAdv = stateEnemyAdvantage.ComputeValue(HeuristicWeights.Default);

        Assert.True(
            valAiAdv > valEnemyAdv,
            "AI should have a higher score when having a type advantage (e.g., Water vs Fire) compared to a disadvantage."
        );
    }
    [Fact]
    public void ComputeValue_AlmostDeadEnemy_GetsKillBonus()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);

        // State 1: Enemy has 1 pom, AI has 5 poms
        var state1 = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [(aiId, 5), (enemyId, 1)]
        );

        // State 2: Enemy has 5 poms, AI has 5 poms
        var state2 = Helpers.CreateState(
            aiId,
            aiBerries: 10,
            enemies: [(enemyId, 10, 1)],
            pomsByOwner: [(aiId, 5), (enemyId, 5)]
        );

        double val1 = state1.ComputeValue(HeuristicWeights.Default);
        double val2 = state2.ComputeValue(HeuristicWeights.Default);

        Assert.True(val1 > val2, "AI score should be higher when enemy is close to elimination.");
    }
}

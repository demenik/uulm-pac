using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class FightStrategyTests
{
    [Theory]
    [InlineData(0, 0, false)] // No Poms -> no attack
    [InlineData(0, 1, false)] // Only enemy Pom -> no attack
    [InlineData(1, 0, false)] // Only own Pom -> no attack
    [InlineData(1, 1, true)]  // 1 own, 1 enemy -> attack
    [InlineData(2, 1, true)]  // 2 own, 1 enemy -> attack
    [InlineData(1, 2, true)]  // 1 own, 2 enemy -> attack
    [InlineData(5, 5, true)]  // 5 own, 5 enemy -> attack
    public void GenerateRandomFightActions_VaryingPomCounts_MatchesExpected(int myPomCount, int enemyPomCount, bool shouldAttack)
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[myPomCount + enemyPomCount + 2], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId };
        state.AddEnemy(new SimPlayer { PlayerId = enemyId });
        state.Territories[0] = new SimTerritory { X = 1, Y = 1 };
        SimGameState.TerritoryIndexMap[(1, 1)] = 0;
        state.TerritoryCount = 1;
        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();

        for (int i = 0; i < myPomCount; i++)
            state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = aiId, X = 1, Y = 1, Type = PomType.WATER });
        for (int i = 0; i < enemyPomCount; i++)
            state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = enemyId, X = 1, Y = 1, Type = PomType.WATER });

        var random = new Random(42);
        bool success = state.TryGetRandomFightAction(aiId, random, out var attack);

        if (shouldAttack)
        {
            Assert.True(success);
            Assert.Equal(enemyId, attack.FightTargetId);
            Assert.Equal(1, attack.FightX);
            Assert.Equal(1, attack.FightY);
        }
        else
        {
            Assert.False(success);
        }
    }

    [Theory]
    [InlineData(0, 0, true)] // In bounds -> attack
    [InlineData(-10, -10, true)] // Negative coords -> attack
    public void GenerateRandomFightActions_ArbitraryCoords_MatchesExpected(int x, int y, bool shouldAttack)
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId };
        state.AddEnemy(new SimPlayer { PlayerId = enemyId });
        state.Territories[0] = new SimTerritory { X = x, Y = y };
        SimGameState.TerritoryIndexMap[(x, y)] = 0;
        state.TerritoryCount = 1;
        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();

        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = aiId, X = x, Y = y, Type = PomType.WATER });
        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = enemyId, X = x, Y = y, Type = PomType.WATER });

        var random = new Random(42);
        bool success = state.TryGetRandomFightAction(aiId, random, out var attack);

        if (shouldAttack)
            Assert.True(success);
        else
            Assert.False(success);
    }

    [Theory]
    [InlineData(true, true, true)]    // Both owners registered -> attack
    [InlineData(false, true, false)]  // Own pom owner not registered -> no attack
    [InlineData(true, false, false)]  // Enemy pom owner not registered -> no attack
    public void GenerateRandomFightActions_OwnerRegistration_MatchesExpected(bool ownRegistered, bool enemyRegistered, bool shouldAttack)
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);

        state.Player = new SimPlayer { PlayerId = aiId };
        if (enemyRegistered)
            state.AddEnemy(new SimPlayer { PlayerId = enemyId });

        state.Territories[0] = new SimTerritory { X = 1, Y = 1 };
        SimGameState.TerritoryIndexMap[(1, 1)] = 0;
        state.TerritoryCount = 1;
        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();

        state.AddPom(
            new SimPom
            {
                PomId = (short)Random.Shared.Next(1, 10000),
                OwnerId = ownRegistered ? aiId : (short)Random.Shared.Next(1, 10000),
                X = 1,
                Y = 1,
                Type = PomType.WATER,
            }
        );
        state.AddPom(
            new SimPom
            {
                PomId = (short)Random.Shared.Next(1, 10000),
                OwnerId = enemyRegistered ? enemyId : (short)Random.Shared.Next(1, 10000),
                X = 1,
                Y = 1,
                Type = PomType.WATER,
            }
        );

        var random = new Random(42);
        bool success = state.TryGetRandomFightAction(aiId, random, out var attack);

        if (shouldAttack)
            Assert.True(success);
        else
            Assert.False(success);
    }

    [Fact]
    public void GenerateRandomFightActions_LargeMatrix_UsesHeapAllocationFallback()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId };
        state.AddEnemy(new SimPlayer { PlayerId = enemyId });
        state.Territories[0] = new SimTerritory { X = 10, Y = 10 };
        SimGameState.TerritoryIndexMap[(10, 10)] = 0;
        state.TerritoryCount = 1;

        // maxX * maxY * numPlayers = 100 * 100 * 2 = 20000 > 16384
        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();

        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = aiId, X = 10, Y = 10, Type = PomType.WATER });
        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = enemyId, X = 10, Y = 10, Type = PomType.WATER });

        var random = new Random(42);
        bool success = state.TryGetRandomFightAction(aiId, random, out var attack);

        Assert.True(success);
        Assert.Equal(10, attack.FightX);
        Assert.Equal(10, attack.FightY);
    }

    [Fact]
    public void GenerateRandomFightActions_MultipleEnemies_SelectsCandidate()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyWeakId = (short)Random.Shared.Next(1, 10000);
        short enemyStrongId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[3], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId };
        state.AddEnemy(new SimPlayer { PlayerId = enemyWeakId });
        state.AddEnemy(new SimPlayer { PlayerId = enemyStrongId });
        state.Territories[0] = new SimTerritory { X = 0, Y = 0 };
        SimGameState.TerritoryIndexMap[(0, 0)] = 0;
        state.TerritoryCount = 1;
        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();

        // AI has 2 Poms on (0, 0)
        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER });
        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER });

        // Enemy Weak has 1 Pom on (0, 0)
        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = enemyWeakId, X = 0, Y = 0, Type = PomType.WATER });

        // Enemy Strong has 2 Poms on (0, 0)
        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = enemyStrongId, X = 0, Y = 0, Type = PomType.WATER });
        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = enemyStrongId, X = 0, Y = 0, Type = PomType.WATER });

        var random = new Random(42);

        bool success = state.TryGetRandomFightAction(aiId, random, out var attack);

        Assert.True(success);
        Assert.Contains(attack.FightTargetId, new[] { enemyWeakId, enemyStrongId });
        Assert.Equal(0, attack.FightX);
        Assert.Equal(0, attack.FightY);
    }

    [Fact]
    public void GenerateRandomFightActions_IgnoresPomsThatAlreadyActed()
    {
        short aiId = (short)Random.Shared.Next(1, 10000);
        short enemyId = (short)Random.Shared.Next(1, 10000);
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId };
        state.AddEnemy(new SimPlayer { PlayerId = enemyId });
        state.Territories[0] = new SimTerritory { X = 1, Y = 1 };
        SimGameState.TerritoryIndexMap[(1, 1)] = 0;
        state.TerritoryCount = 1;
        SimGameState.TileTypeMap = new Dictionary<(int, int), TileType>();

        // AI pom has already acted
        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = aiId, X = 1, Y = 1, Type = PomType.WATER, ActedThisPhase = true });
        state.AddPom(new SimPom { PomId = (short)Random.Shared.Next(1, 10000), OwnerId = enemyId, X = 1, Y = 1, Type = PomType.WATER });

        var random = new Random(42);
        bool success = state.TryGetRandomFightAction(aiId, random, out var attack);

        Assert.False(success);
    }
}

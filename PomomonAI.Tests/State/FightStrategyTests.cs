using PomomonAI.State;
using PomomonShared.Models;
using System;
using System.Collections.Generic;
using Xunit;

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
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[myPomCount + enemyPomCount + 2], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyId };
        state.EnemyCount = 1;
        SimGameState.TileTypeMap = new TileType[5, 5];

        int pomIdx = 0;
        for (int i = 0; i < myPomCount; i++)
        {
            state.Poms[pomIdx++] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 1, Y = 1, Type = PomType.WATER };
        }
        for (int i = 0; i < enemyPomCount; i++)
        {
            state.Poms[pomIdx++] = new SimPom { PomId = Guid.NewGuid(), OwnerId = enemyId, X = 1, Y = 1, Type = PomType.WATER };
        }
        state.PomCount = pomIdx;

        var random = new Random(42);
        var attacks = state.GenerateRandomFightActions(aiId, random);

        if (shouldAttack)
        {
            Assert.Single(attacks);
            Assert.Equal(enemyId, attacks[0].Target);
            Assert.Equal(1, attacks[0].X);
            Assert.Equal(1, attacks[0].Y);
        }
        else
        {
            Assert.Empty(attacks);
        }
    }

    [Theory]
    [InlineData(0, 0, 5, 5, true)]   // In bounds -> attack
    [InlineData(-1, 0, 5, 5, false)] // Out of bounds negative X -> no attack
    [InlineData(0, -1, 5, 5, false)] // Out of bounds negative Y -> no attack
    [InlineData(5, 0, 5, 5, false)]  // Out of bounds X >= maxX -> no attack
    [InlineData(0, 5, 5, 5, false)]  // Out of bounds Y >= maxY -> no attack
    public void GenerateRandomFightActions_BoundsCheck_MatchesExpected(int x, int y, int maxX, int maxY, bool shouldAttack)
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyId };
        state.EnemyCount = 1;
        SimGameState.TileTypeMap = new TileType[maxX, maxY];

        state.Poms[0] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = x, Y = y, Type = PomType.WATER };
        state.Poms[1] = new SimPom { PomId = Guid.NewGuid(), OwnerId = enemyId, X = x, Y = y, Type = PomType.WATER };
        state.PomCount = 2;

        var random = new Random(42);
        var attacks = state.GenerateRandomFightActions(aiId, random);

        if (shouldAttack)
        {
            Assert.Single(attacks);
        }
        else
        {
            Assert.Empty(attacks);
        }
    }

    [Theory]
    [InlineData(true, true, true)]    // Both owners registered -> attack
    [InlineData(false, true, false)]  // Own pom owner not registered -> no attack
    [InlineData(true, false, false)]  // Enemy pom owner not registered -> no attack
    public void GenerateRandomFightActions_OwnerRegistration_MatchesExpected(bool ownRegistered, bool enemyRegistered, bool shouldAttack)
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);

        state.Player = new SimPlayer { PlayerId = aiId };
        if (enemyRegistered)
        {
            state.Enemies[0] = new SimPlayer { PlayerId = enemyId };
            state.EnemyCount = 1;
        }
        else
        {
            state.EnemyCount = 0;
        }
        SimGameState.TileTypeMap = new TileType[5, 5];

        state.Poms[0] = new SimPom { PomId = Guid.NewGuid(), OwnerId = ownRegistered ? aiId : Guid.NewGuid(), X = 1, Y = 1, Type = PomType.WATER };
        state.Poms[1] = new SimPom { PomId = Guid.NewGuid(), OwnerId = enemyRegistered ? enemyId : Guid.NewGuid(), X = 1, Y = 1, Type = PomType.WATER };
        state.PomCount = 2;

        var random = new Random(42);
        var attacks = state.GenerateRandomFightActions(aiId, random);

        if (shouldAttack)
        {
            Assert.Single(attacks);
        }
        else
        {
            Assert.Empty(attacks);
        }
    }

    [Fact]
    public void GenerateRandomFightActions_LargeMatrix_UsesHeapAllocationFallback()
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyId };
        state.EnemyCount = 1;

        // maxX * maxY * numPlayers = 100 * 100 * 2 = 20000 > 16384
        SimGameState.TileTypeMap = new TileType[100, 100];

        state.Poms[0] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 10, Y = 10, Type = PomType.WATER };
        state.Poms[1] = new SimPom { PomId = Guid.NewGuid(), OwnerId = enemyId, X = 10, Y = 10, Type = PomType.WATER };
        state.PomCount = 2;

        var random = new Random(42);
        var attacks = state.GenerateRandomFightActions(aiId, random);

        Assert.Single(attacks);
        Assert.Equal(10, attacks[0].X);
        Assert.Equal(10, attacks[0].Y);
    }

    [Fact]
    public void GenerateRandomFightActions_MultipleEnemies_SelectsCandidate()
    {
        var aiId = Guid.NewGuid();
        var enemyWeakId = Guid.NewGuid();
        var enemyStrongId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[3], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyWeakId };
        state.Enemies[1] = new SimPlayer { PlayerId = enemyStrongId };
        state.EnemyCount = 2;
        SimGameState.TileTypeMap = new TileType[5, 5];

        // AI has 2 Poms on (0, 0)
        state.Poms[0] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };
        state.Poms[1] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };

        // Enemy Weak has 1 Pom on (0, 0)
        state.Poms[2] = new SimPom { PomId = Guid.NewGuid(), OwnerId = enemyWeakId, X = 0, Y = 0, Type = PomType.WATER };

        // Enemy Strong has 2 Poms on (0, 0)
        state.Poms[3] = new SimPom { PomId = Guid.NewGuid(), OwnerId = enemyStrongId, X = 0, Y = 0, Type = PomType.WATER };
        state.Poms[4] = new SimPom { PomId = Guid.NewGuid(), OwnerId = enemyStrongId, X = 0, Y = 0, Type = PomType.WATER };

        state.PomCount = 5;

        var random = new Random(42);

        var attacks = state.GenerateRandomFightActions(aiId, random);

        Assert.Single(attacks);
        var attack = attacks[0];
        Assert.Contains(attack.Target, new[] { enemyWeakId, enemyStrongId });
        Assert.Equal(0, attack.X);
        Assert.Equal(0, attack.Y);
    }
}

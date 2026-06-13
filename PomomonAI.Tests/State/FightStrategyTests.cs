using PomomonAI.State;
using PomomonShared.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class FightStrategyTests
{
    [Fact]
    public void GenerateRandomFightActions_NoOwnPoms_ReturnsEmpty()
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyId };
        state.EnemyCount = 1;
        SimGameState.TileTypeMap = new TileType[5, 5];

        // Enemy has a Pom, AI has none
        state.Poms[0] = new SimPom { PomId = Guid.NewGuid(), OwnerId = enemyId, X = 0, Y = 0, Type = PomType.WATER };
        state.PomCount = 1;

        var random = new Random(42);

        var attacks = state.GenerateRandomFightActions(aiId, random);

        Assert.Empty(attacks);
    }

    [Fact]
    public void GenerateRandomFightActions_NoEnemies_ReturnsEmpty()
    {
        var aiId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };
        SimGameState.TileTypeMap = new TileType[5, 5];

        // AI has a Pom, no enemy Poms
        state.Poms[0] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };
        state.PomCount = 1;

        var random = new Random(42);

        var attacks = state.GenerateRandomFightActions(aiId, random);

        Assert.Empty(attacks);
    }

    [Fact]
    public void GenerateRandomFightActions_EvenMatch_DeclaresAttack()
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyId };
        state.EnemyCount = 1;
        SimGameState.TileTypeMap = new TileType[5, 5];

        // AI has 1 Pom, Enemy has 1 Pom on (0, 0)
        state.Poms[0] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };
        state.Poms[1] = new SimPom { PomId = Guid.NewGuid(), OwnerId = enemyId, X = 0, Y = 0, Type = PomType.WATER };
        state.PomCount = 2;

        var random = new Random(42);

        var attacks = state.GenerateRandomFightActions(aiId, random);

        Assert.Single(attacks);
        var attack = attacks[0];
        Assert.Equal(enemyId, attack.Target);
        Assert.Equal(0, attack.X);
        Assert.Equal(0, attack.Y);
    }

    [Fact]
    public void GenerateRandomFightActions_AtOrAboveLimit_DeclaresAttack()
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[2], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };
        state.Enemies[0] = new SimPlayer { PlayerId = enemyId };
        state.EnemyCount = 1;
        SimGameState.TileTypeMap = new TileType[5, 5];

        // AI has 2 Poms, Enemy has 1 Pom on (0, 0)
        state.Poms[0] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };
        state.Poms[1] = new SimPom { PomId = Guid.NewGuid(), OwnerId = aiId, X = 0, Y = 0, Type = PomType.WATER };
        state.Poms[2] = new SimPom { PomId = Guid.NewGuid(), OwnerId = enemyId, X = 0, Y = 0, Type = PomType.WATER };
        state.PomCount = 3;

        var random = new Random(42);

        var attacks = state.GenerateRandomFightActions(aiId, random);

        Assert.Single(attacks);
        var attack = attacks[0];
        Assert.Equal(enemyId, attack.Target);
        Assert.Equal(0, attack.X);
        Assert.Equal(0, attack.Y);
    }

    [Fact]
    public void GenerateRandomFightActions_MultipleEnemies_SelectsCandidate()
    {
        var aiId = Guid.NewGuid();
        var enemyWeakId = Guid.NewGuid();
        var enemyStrongId = Guid.NewGuid();
        var state = new SimGameState(new SimPlayer[3], new SimPom[10], new SimTerritory[5]);
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 10 };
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
        Assert.Contains(attack.Target, new[] { enemyWeakId, enemyStrongId }); // Both are now valid candidates
        Assert.Equal(0, attack.X);
        Assert.Equal(0, attack.Y);
    }
}

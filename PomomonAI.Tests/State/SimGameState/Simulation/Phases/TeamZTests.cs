using PomomonShared.Models;
using PomomonAI.State;

namespace PomomonAI.Tests.State;

public class TeamZTests
{
    private SimGameState CreateState(int currentRound)
    {
        var state = Helpers.CreateEmptyState(PhaseType.MOVEMENT_PHASE, 10, 20, 20);
        state.CurrentRound = currentRound;
        state.Player = new SimPlayer { PlayerId = 1 };
        state.Enemies[0] = new SimPlayer { PlayerId = 2 };
        state.EnemyCount = 1;

        // Setup initial map
        state.Territories[0] = new SimTerritory { X = 0, Y = 0, OwnerId = -1 };
        state.Territories[1] = new SimTerritory { X = 1, Y = 1, OwnerId = 1 };
        state.Territories[2] = new SimTerritory { X = 2, Y = 2, OwnerId = -1 };
        state.TerritoryCount = 3;

        SimGameState.TerritoryIndexMap[(0, 0)] = 0;
        SimGameState.TerritoryIndexMap[(1, 1)] = 1;
        SimGameState.TerritoryIndexMap[(2, 2)] = 2;

        return state;
    }

    private MatchConfig CreateConfig(int blastOffRound, float factor)
    {
        var config = MatchConfig.Default;
        config.BlastOffRound = blastOffRound;
        config.KidnappingFactor = factor;
        return config;
    }

    [Fact]
    public void TeamZ_DoesNotTrigger_BeforeBlastOffRound()
    {
        var state = CreateState(currentRound: 3);
        var config = CreateConfig(blastOffRound: 5, factor: 0.5f);

        state.Poms[0] = new SimPom { PomId = 100, OwnerId = 1, X = 0, Y = 0, Type = PomType.FIRE };
        state.Poms[1] = new SimPom { PomId = 101, OwnerId = 1, X = 0, Y = 0, Type = PomType.WATER };
        state.PomCount = 2;

        state.AdvancePhase(config, new Random());

        Assert.Equal(PhaseType.FIGHT_PHASE, state.CurrentPhase);
        Assert.Equal(2, state.PomCount); // None removed
    }

    [Fact]
    public void TeamZ_DoesNotTrigger_IfBlastOffRoundIsZero()
    {
        var state = CreateState(currentRound: 10);
        var config = CreateConfig(blastOffRound: 0, factor: 0.5f);

        state.Poms[0] = new SimPom { PomId = 100, OwnerId = 1, X = 0, Y = 0, Type = PomType.FIRE };
        state.PomCount = 1;

        state.AdvancePhase(config, new Random());

        Assert.Equal(1, state.PomCount); // None removed
    }

    [Theory]
    [InlineData(0.5f, 2, 1)] // 2 poms, 0.5 factor -> removes 1
    [InlineData(0.3f, 3, 0)] // 3 poms, 0.3 factor -> removes 0 (0.9 cast to int)
    [InlineData(0.9f, 2, 1)] // 2 poms, 0.9 factor -> removes 1 (1.8 cast to int)
    [InlineData(1.0f, 3, 3)] // 3 poms, 1.0 factor -> removes 3
    public void TeamZ_AbductsCorrectPercentage(float factor, int initialPoms, int expectedRemoved)
    {
        var state = CreateState(currentRound: 5);
        var config = CreateConfig(blastOffRound: 5, factor: factor);

        for (int i = 0; i < initialPoms; i++)
            state.Poms[i] = new SimPom { PomId = (short)(100 + i), OwnerId = 1, X = 0, Y = 0, Type = PomType.WATER };
        state.PomCount = initialPoms;

        state.AdvancePhase(config, new Random());

        Assert.Equal(initialPoms - expectedRemoved, state.PomCount);
    }

    [Fact]
    public void TeamZ_OnlyAbductsFromMaxTerritory()
    {
        var state = CreateState(currentRound: 5);
        var config = CreateConfig(blastOffRound: 5, factor: 0.5f);

        // Territory 0 (Max) has 4 Poms
        for (int i = 0; i < 4; i++)
            state.Poms[i] = new SimPom { PomId = (short)(100 + i), OwnerId = 1, X = 0, Y = 0, Type = PomType.WATER };

        // Territory 1 has 2 Poms
        for (int i = 0; i < 2; i++)
            state.Poms[4 + i] = new SimPom { PomId = (short)(200 + i), OwnerId = 1, X = 1, Y = 1, Type = PomType.WATER };

        state.PomCount = 6;

        state.AdvancePhase(config, new Random());

        // Factor 0.5 on Max Territory (4 poms) -> 2 removed.
        // Territory 1 is untouched.
        Assert.Equal(4, state.PomCount);

        int t0Count = 0;
        int t1Count = 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            if (state.Poms[i].X == 0 && state.Poms[i].Y == 0) t0Count++;
            if (state.Poms[i].X == 1 && state.Poms[i].Y == 1) t1Count++;
        }

        Assert.Equal(2, t0Count);
        Assert.Equal(2, t1Count);
    }

    [Fact]
    public void TeamZ_Ties_AbductsFromMultipleMaxTerritories()
    {
        var state = CreateState(currentRound: 5);
        var config = CreateConfig(blastOffRound: 5, factor: 0.5f);

        // Territory 0 has 2 Poms
        state.Poms[0] = new SimPom { PomId = 101, OwnerId = 1, X = 0, Y = 0, Type = PomType.FIRE };
        state.Poms[1] = new SimPom { PomId = 102, OwnerId = 1, X = 0, Y = 0, Type = PomType.FIRE };

        // Territory 1 has 2 Poms (Tie)
        state.Poms[2] = new SimPom { PomId = 103, OwnerId = 1, X = 1, Y = 1, Type = PomType.FIRE };
        state.Poms[3] = new SimPom { PomId = 104, OwnerId = 1, X = 1, Y = 1, Type = PomType.FIRE };

        state.PomCount = 4;

        state.AdvancePhase(config, new Random());

        // Factor 0.5 on both territories (2 poms each) -> 1 removed from each
        Assert.Equal(2, state.PomCount);
    }

    [Fact]
    public void TeamZ_NeutralTerritory_AbductsFromEveryone()
    {
        var state = CreateState(currentRound: 5);
        var config = CreateConfig(blastOffRound: 5, factor: 0.5f);

        // Territory 0 (Neutral) has 4 Poms (2 from Player 1, 2 from Player 2)
        state.Poms[0] = new SimPom { PomId = 101, OwnerId = 1, X = 0, Y = 0, Type = PomType.WATER };
        state.Poms[1] = new SimPom { PomId = 102, OwnerId = 1, X = 0, Y = 0, Type = PomType.WATER };
        state.Poms[2] = new SimPom { PomId = 201, OwnerId = 2, X = 0, Y = 0, Type = PomType.WATER };
        state.Poms[3] = new SimPom { PomId = 202, OwnerId = 2, X = 0, Y = 0, Type = PomType.WATER };
        state.PomCount = 4;

        state.AdvancePhase(config, new Random());

        // Both players lose 1 Pom
        Assert.Equal(2, state.PomCount);

        int p1Count = 0;
        int p2Count = 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            if (state.Poms[i].OwnerId == 1) p1Count++;
            if (state.Poms[i].OwnerId == 2) p2Count++;
        }

        Assert.Equal(1, p1Count);
        Assert.Equal(1, p2Count);
    }

    [Fact]
    public void TeamZ_OwnedTerritory_OnlyAbductsFromOwner()
    {
        var state = CreateState(currentRound: 5);
        var config = CreateConfig(blastOffRound: 5, factor: 0.5f);

        // Territory 1 (Owned by Player 1) has 4 Poms (2 from Player 1, 2 from Player 2)
        state.Poms[0] = new SimPom { PomId = 101, OwnerId = 1, X = 1, Y = 1, Type = PomType.PLANT };
        state.Poms[1] = new SimPom { PomId = 102, OwnerId = 1, X = 1, Y = 1, Type = PomType.PLANT };
        state.Poms[2] = new SimPom { PomId = 201, OwnerId = 2, X = 1, Y = 1, Type = PomType.PLANT };
        state.Poms[3] = new SimPom { PomId = 202, OwnerId = 2, X = 1, Y = 1, Type = PomType.PLANT };
        state.PomCount = 4;

        state.AdvancePhase(config, new Random());

        // Player 1 loses 1 Pom, Player 2 loses 0 Poms because they dont own the territory
        Assert.Equal(3, state.PomCount);

        int p1Count = 0;
        int p2Count = 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            if (state.Poms[i].OwnerId == 1) p1Count++;
            if (state.Poms[i].OwnerId == 2) p2Count++;
        }

        Assert.Equal(1, p1Count);
        Assert.Equal(2, p2Count);
    }

    [Fact]
    public void TeamZ_AbductsProportionallyByType()
    {
        var state = CreateState(currentRound: 5);
        var config = CreateConfig(blastOffRound: 5, factor: 0.5f);

        // Max territory (Neutral) with mixed Pom types from Player 1
        state.Poms[0] = new SimPom { PomId = 101, OwnerId = 1, X = 0, Y = 0, Type = PomType.FIRE };
        state.Poms[1] = new SimPom { PomId = 102, OwnerId = 1, X = 0, Y = 0, Type = PomType.FIRE };
        state.Poms[2] = new SimPom { PomId = 103, OwnerId = 1, X = 0, Y = 0, Type = PomType.WATER }; // Only 1 Water -> 0.5 cast to 0
        state.Poms[3] = new SimPom { PomId = 104, OwnerId = 1, X = 0, Y = 0, Type = PomType.PLANT };
        state.Poms[4] = new SimPom { PomId = 105, OwnerId = 1, X = 0, Y = 0, Type = PomType.PLANT };
        state.PomCount = 5;

        state.AdvancePhase(config, new Random());

        // 2 Fire * 0.5 = 1 removed
        // 1 Water * 0.5 = 0 removed
        // 2 Plant * 0.5 = 1 removed
        // Expected remaining: 1 Fire, 1 Water, 1 Plant
        Assert.Equal(3, state.PomCount);

        int fireCount = 0, waterCount = 0, plantCount = 0;
        for (int i = 0; i < state.PomCount; i++)
        {
            if (state.Poms[i].Type == PomType.FIRE) fireCount++;
            if (state.Poms[i].Type == PomType.WATER) waterCount++;
            if (state.Poms[i].Type == PomType.PLANT) plantCount++;
        }

        Assert.Equal(1, fireCount);
        Assert.Equal(1, waterCount);
        Assert.Equal(1, plantCount);
    }

    [Fact]
    public void TeamZ_EmptyBoard_ReturnsEarly()
    {
        var state = CreateState(currentRound: 5);
        var config = CreateConfig(blastOffRound: 5, factor: 0.5f);

        state.PomCount = 0; // No Poms on the board

        state.AdvancePhase(config, new Random());

        Assert.Equal(0, state.PomCount);
    }
}

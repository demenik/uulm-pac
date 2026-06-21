using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tests.State;

[Collection("StateTests")]
public class StateApplyTests
{
    private SimGameState CreateEmptyState() =>
        Helpers.CreateEmptyState(PhaseType.SUPPLY_PHASE, 6, 20, 20);

    [Fact]
    public void ApplyGameState_UpdatesPlayersPomsAndTerritories()
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var pomId = Guid.NewGuid();

        var state = CreateEmptyState();

        var gameState = new GameStateData
        {
            Players = new List<GameStatePlayer>
            {
                new GameStatePlayer { PlayerId = aiId, Berries = 10 },
                new GameStatePlayer { PlayerId = enemyId, Berries = 5 }
            },
            Poms = new List<Pom>
            {
                new Pom { PomId = pomId, OwnerId = aiId, X = 1, Y = 2, Type = PomType.WATER }
            },
            Territory = new List<Territory>
            {
                new Territory { OwnerId = enemyId, X = 3, Y = 4 }
            }
        };

        state.ApplyGameState(gameState, aiId);

        Assert.Equal(aiId, state.Player.PlayerId);
        Assert.Equal(10, state.Player.OwnedBerries);

        Assert.Equal(1, state.EnemyCount);
        Assert.Equal(enemyId, state.Enemies[0].PlayerId);
        Assert.Equal(5, state.Enemies[0].OwnedBerries);

        Assert.Equal(1, state.PomCount);
        Assert.Equal(pomId, state.Poms[0].PomId);
        Assert.Equal(aiId, state.Poms[0].OwnerId);
        Assert.Equal(1, state.Poms[0].X);

        Assert.Equal(1, state.TerritoryCount);
        Assert.Equal(enemyId, state.Territories[0].OwnerId);
        Assert.Equal(3, state.Territories[0].X);
    }

    [Theory]
    [InlineData(PhaseType.SUPPLY_PHASE, 1)]
    [InlineData(PhaseType.PLACEMENT_PHASE, 2)]
    [InlineData(PhaseType.MOVEMENT_PHASE, 3)]
    public void ApplyPhaseStart_ChangesCurrentPhaseAndRound(PhaseType phaseType, int round)
    {
        var state = CreateEmptyState();
        var data = new PhaseStartData { Phase = phaseType, ActionEnd = 0, PhaseEnd = 0, Round = round };

        state.ApplyPhaseStart(data);

        Assert.Equal(phaseType, state.CurrentPhase);
        Assert.Equal(round, state.CurrentRound);
    }

    [Fact]
    public void AdvancePhase_ResetsFlagsAndTolls()
    {
        var state = CreateEmptyState();
        state.Poms[0] = new SimPom { ActedThisPhase = true };
        state.Poms[1] = new SimPom { ActedThisPhase = true };
        state.PomCount = 2;

        state.PaidWaterRoutes0 = ulong.MaxValue;
        state.PaidWaterRoutes1 = ulong.MaxValue;

        state.AdvancePhase(MatchConfig.Default, new Random());

        Assert.False(state.Poms[0].ActedThisPhase);
        Assert.False(state.Poms[1].ActedThisPhase);
        Assert.Equal(0ul, state.PaidWaterRoutes0);
        Assert.Equal(0ul, state.PaidWaterRoutes1);
    }

    [Fact]
    public void ApplyMoveUpdate_UpdatesBerriesAndMovesPoms()
    {
        var aiId = Guid.NewGuid();
        var pomIdToMove = Guid.NewGuid();

        var state = CreateEmptyState();
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 0 };
        state.Poms[0] = new SimPom { PomId = pomIdToMove, OwnerId = aiId, X = 0, Y = 0 };
        state.PomCount = 1;

        var moveUpdate = new MoveUpdateData
        {
            BerriesAmount = new List<BerryInfo>
            {
                new BerryInfo { PlayerId = aiId, Total = 5, Spent = 1, Gained = 2 }
            },
            Poms = new List<Pom>
            {
                new Pom { PomId = pomIdToMove, OwnerId = aiId, X = 5, Y = 5, Type = PomType.WATER }
            }
        };

        state.ApplyMoveUpdate(moveUpdate, aiId);

        Assert.Equal(5, state.Player.OwnedBerries);
        Assert.Equal(1, state.Player.SpentBerries);

        Assert.Equal(1, state.PomCount);
        Assert.Equal(pomIdToMove, state.Poms[0].PomId);
        Assert.Equal(5, state.Poms[0].X);
        Assert.Equal(5, state.Poms[0].Y);
    }

    [Fact]
    public void ApplyFightUpdate_RemovesPomsNotListedInAttacks()
    {
        var aiId = Guid.NewGuid();
        var pomIdSurvivor = Guid.NewGuid();
        var pomIdCasualty = Guid.NewGuid();

        var state = CreateEmptyState();
        state.Poms[0] = new SimPom { PomId = pomIdSurvivor, OwnerId = aiId, X = 2, Y = 2 };
        state.Poms[1] = new SimPom { PomId = pomIdCasualty, OwnerId = aiId, X = 2, Y = 2 };
        state.PomCount = 2;

        var fightUpdate = new FightUpdateData
        {
            Attacks = new List<AttackEntry>
            {
                new AttackEntry
                {
                    X = 2, Y = 2,
                    Attacker = aiId, Target = aiId,
                    Poms = new List<Guid> { pomIdSurvivor }
                }
            }
        };

        state.ApplyFightUpdate(fightUpdate);

        Assert.Equal(1, state.PomCount);
        Assert.Equal(pomIdSurvivor, state.Poms[0].PomId);
    }

    [Fact]
    public void ApplyEndMessage_EliminatesPlayersAndRemovesPomsAndUpdatesTerritory()
    {
        var aiId = Guid.NewGuid();
        var enemyId = Guid.NewGuid();
        var pomId = Guid.NewGuid();

        var state = CreateEmptyState();
        state.Enemies[0] = new SimPlayer { PlayerId = enemyId };
        state.EnemyCount = 1;

        state.Poms[0] = new SimPom { PomId = pomId };
        state.PomCount = 1;

        state.Territories[0] = new SimTerritory { X = 1, Y = 1, OwnerId = enemyId };
        state.TerritoryCount = 1;

        var endMessage = new EndMessageData
        {
            EliminatedPlayers = new List<Guid> { enemyId },
            Poms = new List<Pom> { new Pom { PomId = pomId, OwnerId = aiId, Type = PomType.WATER } },
            Territory = new List<Territory> { new Territory { X = 1, Y = 1, OwnerId = aiId } }
        };

        state.ApplyEndMessage(endMessage);

        Assert.Equal(1, state.EnemyCount); // Player remains in array
        Assert.True(state.Enemies[0].IsDisqualified); // But is marked as disqualified
        Assert.Equal(0, state.PomCount); // Pom was removed
        Assert.Equal(1, state.TerritoryCount);
        Assert.Equal(aiId, state.Territories[0].OwnerId); // Territory owner changed to AI
    }

    [Fact]
    public void ApplyPlaceUpdate_UpdatesPlayerAndEnemyBerriesAndPoms()
    {
        // Arrange
        var aiPlayerId = Guid.NewGuid();
        var enemyPlayerId = Guid.NewGuid();

        var state = CreateEmptyState();
        state.Enemies[0] = new SimPlayer { PlayerId = enemyPlayerId, OwnedBerries = 10 };
        state.EnemyCount = 1;

        var newPomId = Guid.NewGuid();
        var placeUpdate = new PlaceUpdateData
        {
            BerriesAmount = new List<BerryInfo>
            {
                new BerryInfo { PlayerId = aiPlayerId, Total = 8, Spent = 2, Gained = 1 },
                new BerryInfo { PlayerId = enemyPlayerId, Total = 15, Spent = 5, Gained = 2 }
            },
            Poms = new List<Pom>
            {
                new Pom { PomId = newPomId, OwnerId = aiPlayerId, Type = PomType.WATER, X = 1, Y = 1, Fed = true }
            }
        };

        // Act
        state.ApplyPlaceUpdate(placeUpdate, aiPlayerId);

        // Assert AI Player resources
        Assert.Equal(aiPlayerId, state.Player.PlayerId);
        Assert.Equal(8, state.Player.OwnedBerries);
        Assert.Equal(2, state.Player.SpentBerries);
        Assert.Equal(1, state.Player.GainedBerries);

        // Assert Enemy resources
        Assert.Equal(1, state.EnemyCount);
        Assert.Equal(enemyPlayerId, state.Enemies[0].PlayerId);
        Assert.Equal(15, state.Enemies[0].OwnedBerries);
        Assert.Equal(5, state.Enemies[0].SpentBerries);
        Assert.Equal(2, state.Enemies[0].GainedBerries);

        // Assert newly placed Pom
        Assert.Equal(1, state.PomCount);
        Assert.Equal(newPomId, state.Poms[0].PomId);
        Assert.Equal(aiPlayerId, state.Poms[0].OwnerId);
        Assert.Equal(PomType.WATER, state.Poms[0].Type);
        Assert.Equal(1, state.Poms[0].X);
        Assert.Equal(1, state.Poms[0].Y);
    }
}

using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tests.State;

public class StateApplyTests
{
    private SimGameState CreateEmptyState() =>
        new SimGameState(new SimPlayer[6], new SimPom[20], new SimTerritory[20]);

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
    [InlineData(PhaseType.SUPPLY_PHASE)]
    [InlineData(PhaseType.PLACEMENT_PHASE)]
    [InlineData(PhaseType.MOVEMENT_PHASE)]
    public void ApplyPhaseStart_ChangesCurrentPhase(PhaseType phaseType)
    {
        var state = CreateEmptyState();
        var data = new PhaseStartData { Phase = phaseType, ActionEnd = 0, PhaseEnd = 0, Round = 1 };

        state.ApplyPhaseStart(data);

        Assert.Equal(phaseType, state.CurrentPhase);
    }

    [Fact]
    public void ApplyMoveUpdate_UpdatesBerriesAndMovesPomsAndRemovesLostPoms()
    {
        var aiId = Guid.NewGuid();
        var pomIdToMove = Guid.NewGuid();
        var pomIdToLose = Guid.NewGuid();

        var state = CreateEmptyState();
        state.Player = new SimPlayer { PlayerId = aiId, OwnedBerries = 0 };
        state.Poms[0] = new SimPom { PomId = pomIdToMove, OwnerId = aiId, X = 0, Y = 0 };
        state.Poms[1] = new SimPom { PomId = pomIdToLose, OwnerId = aiId, X = 1, Y = 1 };
        state.PomCount = 2;

        var moveUpdate = new MoveUpdateData
        {
            BerriesAmount = new List<BerryInfo>
            {
                new BerryInfo { PlayerId = aiId, Total = 5, Spent = 1, Gained = 2 }
            },
            Poms = new List<Pom>
            {
                new Pom { PomId = pomIdToMove, OwnerId = aiId, X = 5, Y = 5, Type = PomType.WATER }
            },
            LostPoms = new List<Pom>
            {
                new Pom { PomId = pomIdToLose, OwnerId = aiId, Type = PomType.WATER }
            }
        };

        state.ApplyMoveUpdate(moveUpdate, aiId);

        Assert.Equal(5, state.Player.OwnedBerries);
        Assert.Equal(1, state.Player.SpentBerries);

        Assert.Equal(1, state.PomCount); // One pom lost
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

        Assert.Equal(0, state.EnemyCount); // Enemy was eliminated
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

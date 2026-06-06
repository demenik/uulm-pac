using PomomonAI.Core;
using PomomonAI.Core.Game;
using PomomonShared.Models;

namespace PomomonAI.Tests.Core.Game;

[Collection("GameTests")]
public class GameManagerTests
{
    [Fact]
    public void CleanseForGamestart_ResetsAIPlayerStateInPlace()
    {
        // Arrange
        var state = new ClientState();
        var manager = new GameManager(state);

        state.AiPlayerState.OwnedBerries = 15;
        state.AiPlayerState.OwnedPoms[Guid.NewGuid()] = new Pom
        {
            PomId = Guid.NewGuid(),
            OwnerId = Guid.NewGuid(),
            Type = PomType.WATER,
            X = 1,
            Y = 1,
            Fed = true
        };

        var originalState = state.AiPlayerState;

        // Act
        manager.Reset();

        // Assert
        Assert.NotNull(state.AiPlayerState);
        Assert.Empty(state.AiPlayerState.OwnedPoms);
        Assert.Equal(0, state.AiPlayerState.OwnedBerries);
    }

    [Fact]
    public async Task HandleMessageAsync_SupplyUpdate_UpdatesOwnedBerriesCorrectly()
    {
        // Arrange
        var myPlayerId = Guid.NewGuid();
        var state = new ClientState { PlayerId = myPlayerId };
        var manager = new GameManager(state);
        manager.Reset();

        var supplyUpdate = new SupplyUpdateData
        {
            Poms = [],
            BerriesAmount =
            [
                new BerryInfo { PlayerId = Guid.NewGuid(), Spent = 2, Gained = 5, Total = 12 },
                new BerryInfo { PlayerId = myPlayerId, Spent = 1, Gained = 4, Total = 15 }
            ]
        };

        // Act
        await manager.HandleMessageAsync(MessageType.SUPPLY_UPDATE, supplyUpdate);

        // Assert
        Assert.Equal(15, state.AiPlayerState.OwnedBerries);
    }

    [Fact]
    public async Task HandleMessageAsync_SupplyUpdate_SynchronizesAllPoms()
    {
        // Arrange
        var myPlayerId = Guid.NewGuid();
        var state = new ClientState { PlayerId = myPlayerId };
        var manager = new GameManager(state);
        manager.Reset();

        var pomId1 = Guid.NewGuid();
        var pomId2 = Guid.NewGuid();

        state.AiPlayerState.OwnedPoms[pomId1] = new Pom { PomId = pomId1, OwnerId = myPlayerId, Type = PomType.WATER, X = 1, Y = 2, Fed = false };
        state.AiPlayerState.OwnedPoms[pomId2] = new Pom { PomId = pomId2, OwnerId = Guid.NewGuid(), Type = PomType.FIRE, X = 3, Y = 4, Fed = false };

        var supplyUpdate = new SupplyUpdateData
        {
            Poms =
            [
                new Pom { PomId = pomId1, OwnerId = myPlayerId, Type = PomType.WATER, X = 1, Y = 2, Fed = true },
                new Pom { PomId = pomId2, OwnerId = Guid.NewGuid(), Type = PomType.FIRE, X = 3, Y = 4, Fed = false }
            ],
            BerriesAmount =
            [
                new BerryInfo { PlayerId = myPlayerId, Spent = 0, Gained = 0, Total = 10 }
            ]
        };

        // Act
        await manager.HandleMessageAsync(MessageType.SUPPLY_UPDATE, supplyUpdate);

        // Assert
        Assert.Single(state.AiPlayerState.OwnedPoms);

        Assert.True(state.AiPlayerState.OwnedPoms.ContainsKey(pomId1));
        Assert.Equal(PomType.WATER, state.AiPlayerState.OwnedPoms[pomId1].Type);
        Assert.True(state.AiPlayerState.OwnedPoms[pomId1].Fed);
        Assert.Equal(1, state.AiPlayerState.OwnedPoms[pomId1].X);

        Assert.Single(state.Enemies);
        var enemyId = state.Enemies.Keys.First();
        Assert.True(state.Enemies[enemyId].OwnedPoms.ContainsKey(pomId2));
        Assert.Equal(PomType.FIRE, state.Enemies[enemyId].OwnedPoms[pomId2].Type);
        Assert.False(state.Enemies[enemyId].OwnedPoms[pomId2].Fed);
        Assert.Equal(3, state.Enemies[enemyId].OwnedPoms[pomId2].X);
    }
    [Fact]
    public void Reset_ClearsEnemiesAndAIPlayerState()
    {
        // Arrange
        var state = new ClientState();
        var manager = new GameManager(state);

        state.AiPlayerState.OwnedBerries = 10;
        state.Enemies[Guid.NewGuid()] = new EnemyState { PlayerId = Guid.NewGuid() };

        // Act
        manager.Reset();

        // Assert
        Assert.Equal(0, state.AiPlayerState.OwnedBerries);
        Assert.Empty(state.Enemies);
    }
}

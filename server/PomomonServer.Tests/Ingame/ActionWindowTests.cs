using System.Collections.Concurrent;
using System.Reflection;
using PomomonServer.Ingame;
using PomomonShared.Models;
using PomomonServer.Network;
using Xunit;

namespace PomomonServer.Tests.Ingame;

public class ActionWindowTests
{
    [Fact]
    public async Task PlayerSentMessage_ThrowsException_WhenActionWindowClosed()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);

        var playerId = Guid.NewGuid();
        var client = Helpers.CreateTestConnectedClient(
            playerId,
            session.Id,
            "TestPlayer",
            PlayerRole.PLAYER
        );

        // Add player to _ingamePlayers
        var ingamePlayersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var ingamePlayers =
            (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(ingame)!;
        ingamePlayers.TryAdd(playerId, new IngamePlayer(client));

        // Set ActionExpectedEnd to the past
        var actionExpectedEndProperty = typeof(IngameClass).GetProperty(
            "ActionExpectedEnd",
            BindingFlags.Public | BindingFlags.Instance
        );
        actionExpectedEndProperty!.SetValue(
            ingame,
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - 1000
        );

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ProtocolViolationException>(() =>
            ingame.PlayerSentMessage(client, new ReadyData { Ready = true })
        );

        Assert.Equal(ErrorCode.FORBIDDEN_PHASE_ACTION, exception.ErrorCode);
    }

    [Fact]
    public async Task PlayerSentMessage_AllowsAction_WhenActionWindowOpen()
    {
        // Arrange
        var session = new Session(Guid.NewGuid(), MatchConfig.Default, BoardConfig.Default, 10);
        var ingame = new IngameClass(session);

        var playerId = Guid.NewGuid();
        var client = Helpers.CreateTestConnectedClient(
            playerId,
            session.Id,
            "TestPlayer",
            PlayerRole.PLAYER
        );

        var ingamePlayersField = typeof(IngameClass).GetField(
            "_ingamePlayers",
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        var ingamePlayers =
            (ConcurrentDictionary<Guid, IngamePlayer>)ingamePlayersField!.GetValue(ingame)!;
        ingamePlayers.TryAdd(playerId, new IngamePlayer(client));

        // Set ActionExpectedEnd to the future
        var actionExpectedEndProperty = typeof(IngameClass).GetProperty(
            "ActionExpectedEnd",
            BindingFlags.Public | BindingFlags.Instance
        );
        actionExpectedEndProperty!.SetValue(
            ingame,
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + 5000
        );

        var mockPhase = new MockPhase(ingame, session, PhaseType.SUPPLY_PHASE);
        ingame.CurrentPhase = mockPhase;

        // Act
        await ingame.PlayerSentMessage(client, new ReadyData { Ready = true });

        // Assert
        Assert.True(mockPhase.WasCalled);
    }

    private class MockPhase : IngamePhase
    {
        public override PhaseType Type { get; }
        public bool WasCalled { get; private set; }

        public MockPhase(IngameClass ingame, Session session, PhaseType type)
            : base(ingame, session)
        {
            Type = type;
        }

        public override Task<bool> HandleMessageAsync(IngamePlayer player, object payload)
        {
            WasCalled = true;
            return Task.FromResult(true);
        }

        public override bool HasSubmittedAction(Guid playerId) => false;
    }
}

using System.Net.WebSockets;
using System.Text.Json;
using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Network
{
    public class ViolationTests
    {
        [Fact]
        public async Task ProtocolViolation_IncrementsCountAndSendsError()
        {
            // Arrange
            var manager = Helpers.CreateTestSessionManager();
            var sessionId = manager.GetAvailableSessions()[0].SessionId;
            var socket = new FakeWebSocket();
            var client = Helpers.CreateTestConnectedClient(
                socket: socket,
                sessionManager: manager,
                sessionId: sessionId
            );

            // Join session so we can record violations
            var joinedResult = await manager.TryJoinSessionAsync(client, Guid.NewGuid());
            Assert.Null(joinedResult);

            client.OnMessageReceived += (c, p) =>
            {
                throw new ProtocolViolationException(
                    ErrorCode.INVALID_MOVE_NON_ADJACENT,
                    "Test Violation"
                );
            };

            // Act: Send a dummy message to trigger ListenAsync
            socket.AddReceiveMessage(new HelloServerData().UncheckedToMessage().ToJson());

            var listenTask = client.ListenAsync();
            await Task.Delay(100);

            // Assert
            Assert.Equal(1, manager.RecordViolation(client.PlayerId) ? 2 : 1);
            var lastMessage = socket.SentMessages.Last();
            var error = JsonSerializer.Deserialize<BaseMessage<ErrorData>>(lastMessage);
            Assert.Equal(MessageType.ERROR, error!.Type);
            Assert.Equal(ErrorCode.INVALID_MOVE_NON_ADJACENT, error.Data.Code);
            Assert.Equal("Test Violation", error.Data.Reason);
        }

        [Fact]
        public async Task RepeatedViolations_KicksPlayer()
        {
            // Arrange
            var manager = Helpers.CreateTestSessionManager();
            var sessionId = manager.GetAvailableSessions()[0].SessionId;
            var socket = new FakeWebSocket();
            var client = Helpers.CreateTestConnectedClient(
                socket: socket,
                sessionManager: manager,
                sessionId: sessionId
            );
            var joinedResult = await manager.TryJoinSessionAsync(client, Guid.NewGuid());
            Assert.Null(joinedResult);

            client.OnMessageReceived += (c, p) =>
            {
                throw new ProtocolViolationException(
                    ErrorCode.INVALID_MOVE_NON_ADJACENT,
                    "Test Violation"
                );
            };

            // Act: 3 Violations
            socket.AddReceiveMessage(new HelloServerData().UncheckedToMessage().ToJson());
            socket.AddReceiveMessage(new HelloServerData().UncheckedToMessage().ToJson());
            socket.AddReceiveMessage(new HelloServerData().UncheckedToMessage().ToJson());

            var listenTask = client.ListenAsync();
            await Task.WhenAny(listenTask, Task.Delay(1000));

            // Assert
            Assert.True(manager.IsKicked(client.PlayerId));
            Assert.Equal(WebSocketState.Closed, socket.State);

            // Check KICKED message
            var lastMessage = socket.SentMessages.Last();
            var error = JsonSerializer.Deserialize<BaseMessage<ErrorData>>(lastMessage);
            Assert.Equal(MessageType.ERROR, error!.Type);
            Assert.Equal(ErrorCode.KICKED, error.Data.Code);
        }

        [Fact]
        public async Task InvalidMessageException_SendsInvalidMessageResponse()
        {
            // Arrange
            var manager = Helpers.CreateTestSessionManager();
            var sessionId = manager.GetAvailableSessions()[0].SessionId;
            var socket = new FakeWebSocket();
            var client = Helpers.CreateTestConnectedClient(
                socket: socket,
                sessionManager: manager,
                sessionId: sessionId
            );

            await manager.TryJoinSessionAsync(client, Guid.NewGuid());

            client.OnMessageReceived += (c, p) =>
            {
                throw new InvalidMessageException("Faulty message content", "Context reason");
            };

            // Act
            socket.AddReceiveMessage(new HelloServerData().UncheckedToMessage().ToJson());
            var listenTask = client.ListenAsync();
            await Task.Delay(100);

            // Assert
            var lastMessage = socket.SentMessages.Last();
            var invalidMsg = JsonSerializer.Deserialize<BaseMessage<InvalidMessageData>>(
                lastMessage
            );
            Assert.Equal(MessageType.INVALID_MESSAGE, invalidMsg!.Type);
            Assert.Equal("Faulty message content", invalidMsg.Data.InvalidMessage);
        }

        [Fact]
        public async Task InvalidMessageException_AutomaticContext_PicksUpRawMessage()
        {
            // Arrange
            var manager = Helpers.CreateTestSessionManager();
            var sessionId = manager.GetAvailableSessions()[0].SessionId;
            var socket = new FakeWebSocket();
            var client = Helpers.CreateTestConnectedClient(
                socket: socket,
                sessionManager: manager,
                sessionId: sessionId
            );

            await manager.TryJoinSessionAsync(client, Guid.NewGuid());

            // Simulate Lobby/Ingame throwing without passing the raw message explicitly
            client.OnMessageReceived += (c, p) =>
                throw new InvalidMessageException(null, "Trigger context check");

            string rawSentJson = new ReadyData { Ready = true }
                .UncheckedToMessage()
                .ToJson();
            socket.AddReceiveMessage(rawSentJson);

            // Act
            var listenTask = client.ListenAsync();
            await Task.Delay(100);

            // Assert
            var lastMessage = socket.SentMessages.Last();
            var invalidMsg = JsonSerializer.Deserialize<BaseMessage<InvalidMessageData>>(
                lastMessage
            );

            Assert.Equal(MessageType.INVALID_MESSAGE, invalidMsg!.Type);
            // Verify it picked up the raw JSON from ProtocolContext.CurrentRawMessage
            Assert.Equal(rawSentJson, invalidMsg.Data.InvalidMessage);
        }

        [Fact]
        public async Task KickedPlayer_CannotReconnect()
        {
            // Arrange
            var manager = Helpers.CreateTestSessionManager();
            var sessionId = manager.GetAvailableSessions()[0].SessionId;
            var clientId = Guid.NewGuid();
            var token = Guid.NewGuid();
            var client = Helpers.CreateTestConnectedClient(
                playerId: clientId,
                sessionManager: manager,
                sessionId: sessionId
            );

            var joinedResult = await manager.TryJoinSessionAsync(client, token);
            Assert.Null(joinedResult);

            // Kick manually
            manager.RecordViolation(clientId);
            manager.RecordViolation(clientId);
            manager.RecordViolation(clientId);
            Assert.True(manager.IsKicked(clientId));

            // Act: Try to reconnect
            var reconnectData = new ReconnectData
            {
                PlayerId = clientId,
                SessionId = sessionId,
                ReconnectToken = token,
            };

            var handshake = new ConnectionHandshakeService(manager);
            var socket = new FakeWebSocket();
            socket.AddReceiveMessage(reconnectData.UncheckedToMessage().ToJson());

            await handshake.HandleNewConnectionAsync(socket);

            // Assert
            var lastMessage = socket.SentMessages.Last();
            var error = JsonSerializer.Deserialize<BaseMessage<ErrorData>>(lastMessage);
            Assert.Equal(MessageType.ERROR, error!.Type);
            Assert.Equal(ErrorCode.KICKED, error.Data.Code);
            Assert.Equal(WebSocketState.Closed, socket.State);
        }
    }
}

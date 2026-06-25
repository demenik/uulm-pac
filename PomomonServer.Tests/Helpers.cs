using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using Microsoft.Extensions.Configuration;
using PomomonServer.Ingame;
using PomomonShared.Models;
using PomomonServer.Network;
using PomomonServer.Services;

namespace PomomonServer.Tests
{
    public static class Helpers
    {
        public static string ValidBoardJson => File.ReadAllText(
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../config/lobby1/board.json"))
        );

        /// <summary>
        /// Creates a fully initialized SessionManager with valid default configurations.
        /// </summary>
        public static SessionManager CreateTestSessionManager(IConfiguration? configuration = null)
        {
            if (configuration == null)
            {
                var dict = new Dictionary<string, string> { { "MAX_PROTOCOL_VIOLATIONS", "3" } };
                configuration = new ConfigurationBuilder().AddInMemoryCollection(dict!).Build();
            }

            var configService = new ConfigService();
            configService.LoadConfigPairFromJson(
                "lobby_test",
                ValidBoardJson,
                MatchConfig.Default.ToJson()
            );

            // Mock ChatService
            var chatLoggerMock = new Moq.Mock<Microsoft.Extensions.Logging.ILogger<ChatService>>();
            var httpClient = new HttpClient();
            var chatService = new ChatService(httpClient, configuration, chatLoggerMock.Object);

            return new SessionManager(configService, chatService, configuration);
        }

        /// <summary>
        /// Creates a ConnectedClient for testing purposes.
        /// </summary>
        public static ConnectedClient CreateTestConnectedClient(
            Guid? playerId = null,
            Guid? sessionId = null,
            string name = "TestPlayer",
            PlayerRole role = PlayerRole.PLAYER,
            WebSocket? socket = null,
            SessionManager? sessionManager = null
        )
        {
            return new ConnectedClient(
                playerId ?? Guid.NewGuid(),
                sessionId ?? Guid.NewGuid(),
                name,
                role,
                socket ?? new FakeWebSocket(),
                sessionManager ?? CreateTestSessionManager()
            );
        }
    }

    /// <summary>
    /// A generic wrapper for IngamePhase and its subclasses to allow testing protected members.
    /// </summary>
    /// <typeparam name="T">The type of the phase to test.</typeparam>
    public class PhaseTester<T>
        where T : IngamePhase
    {
        private readonly T _phase;

        /// <summary>
        /// Initializes a new instance of the <see cref="PhaseTester{T}"/> class.
        /// </summary>
        /// <param name="phase">The phase instance to wrap.</param>
        public PhaseTester(T phase)
        {
            _phase = phase;
        }

        /// <summary>
        /// Gets the wrapped phase instance.
        /// </summary>
        public T Phase => _phase;
    }

    /// <summary>
    /// A lightweight dummy WebSocket for unit testing.
    /// </summary>
    public class FakeWebSocket : WebSocket
    {
        private readonly List<string> _sentMessages = new();
        private readonly Queue<object> _receiveQueue = new();
        private WebSocketState _state = WebSocketState.Open;

        public IReadOnlyList<string> SentMessages => _sentMessages;

        public void ClearSentMessages() => _sentMessages.Clear();

        public void AddReceiveMessage(string message)
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            _receiveQueue.Enqueue(
                new ReceiveData
                {
                    Buffer = bytes,
                    Result = new WebSocketReceiveResult(
                        bytes.Length,
                        WebSocketMessageType.Text,
                        true
                    ),
                }
            );
        }

        public override WebSocketState State => _state;
        public override string? SubProtocol => null;
        public override string? CloseStatusDescription => null;
        public override WebSocketCloseStatus? CloseStatus => null;

        public override Task SendAsync(
            ArraySegment<byte> buffer,
            WebSocketMessageType messageType,
            bool endOfMessage,
            CancellationToken cancellationToken
        )
        {
            var message = Encoding.UTF8.GetString(buffer.Array!, buffer.Offset, buffer.Count);
            _sentMessages.Add(message);
            return Task.CompletedTask;
        }

        public override Task<WebSocketReceiveResult> ReceiveAsync(
            ArraySegment<byte> buffer,
            CancellationToken cancellationToken
        )
        {
            if (_receiveQueue.Count == 0)
            {
                return Task.FromResult(
                    new WebSocketReceiveResult(0, WebSocketMessageType.Close, true)
                );
            }

            var next = _receiveQueue.Dequeue();
            if (next is WebSocketException ex)
                throw ex;

            if (next is ReceiveData data)
            {
                int count = Math.Min(buffer.Count, data.Buffer.Length);
                Array.Copy(data.Buffer, 0, buffer.Array!, buffer.Offset, count);
                return Task.FromResult(
                    new WebSocketReceiveResult(
                        count,
                        data.Result.MessageType,
                        data.Result.EndOfMessage
                    )
                );
            }

            var result = (WebSocketReceiveResult)next;
            if (result.MessageType == WebSocketMessageType.Close)
                _state = WebSocketState.Closed;
            return Task.FromResult(result);
        }

        private class ReceiveData
        {
            public byte[] Buffer { get; set; } = null!;
            public WebSocketReceiveResult Result { get; set; } = null!;
        }

        public override Task CloseAsync(
            WebSocketCloseStatus closeStatus,
            string? statusDescription,
            CancellationToken cancellationToken
        )
        {
            _state = WebSocketState.Closed;
            return Task.CompletedTask;
        }

        public override Task CloseOutputAsync(
            WebSocketCloseStatus closeStatus,
            string? statusDescription,
            CancellationToken cancellationToken
        ) => Task.CompletedTask;

        public override void Abort() { }

        public override void Dispose() { }
    }
}

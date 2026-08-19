using System.Net.WebSockets;
using PomomonAI.Configuration;
using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Network;

/// <summary>
/// A service that establishes and manages the persistent WebSocket connection to the game server.
/// </summary>
public class ServerConnectionService
{
    private readonly AIConfig _config;
    private ClientWebSocket? _clientWebSocket;
    private bool _forceRetry;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServerConnectionService"/> class.
    /// </summary>
    /// <param name="config">The configuration of the client.</param>
    public ServerConnectionService(AIConfig config)
    {
        _config = config;
    }

    /// <summary>
    /// Executes the connection logic.
    /// </summary>
    /// <param name="onConnected">Callback invoked when the connection is established.</param>
    /// <param name="onMessageReceived">Callback invoked when a message is received.</param>
    /// <param name="stoppingToken">A token that signals when the service should be stopped.</param>
    public async Task RunAsync(
        Func<Task> onConnected,
        Func<MessageType, object, Task> onMessageReceived,
        CancellationToken stoppingToken
    )
    {
        _clientWebSocket = new ClientWebSocket();
        _forceRetry = false;

        var serverUri = new Uri(_config.ServerUrl);
        Log.Info(
            $"[Network] Initiating WebSocket connection to {serverUri} as '{_config.Name}'..."
        );

        try
        {
            await _clientWebSocket.ConnectAsync(serverUri, stoppingToken);
            Log.Info("[Network] Successfully connected to the server!");

            await onConnected();

            var buffer = new byte[1024 * 1024];
            while (_clientWebSocket.State == WebSocketState.Open && !stoppingToken.IsCancellationRequested && !_forceRetry)
            {
                using var ms = new MemoryStream();
                WebSocketReceiveResult result;

                do
                {
                    result = await _clientWebSocket.ReceiveAsync(new ArraySegment<byte>(buffer), stoppingToken);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await _clientWebSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", stoppingToken);
                        Log.Info("[Network] Server closed the connection.");
                        break;
                    }

                    ms.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    string json = System.Text.Encoding.UTF8.GetString(ms.ToArray());

                    try
                    {
                        var (type, payload) = json.ParseMessage();
                        Log.Debug($"[Network] Received message of type: {type}");

                        await onMessageReceived(type, payload);
                    }
                    catch (System.Text.Json.JsonException ex)
                    {
                        Log.Error($"[Network] Failed to parse message. Invalid JSON or unmapped type: {ex.Message}");
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"[Network] Unexpected error while processing message: {ex.Message}");
                    }
                }
            }
        }
        catch (TaskCanceledException)
        {
            Log.Info("[Network] Connection was terminated.");
        }
        catch (Exception ex)
        {
            Log.Error($"[Network] Error establishing connection: {ex.Message}");
        }
        finally
        {
            _clientWebSocket.Dispose();
            _clientWebSocket = null;
        }
    }

    /// <summary>
    /// Sends a message to the server asynchronously.
    /// </summary>
    /// <typeparam name="T">The type of the message payload.</typeparam>
    /// <param name="payload">The message data.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    public async Task SendMessageAsync<T>(T payload, CancellationToken cancellationToken = default)
    {
        if (_clientWebSocket?.State != WebSocketState.Open)
        {
            Log.Error("[Network] Cannot send message: WebSocket is not open.");
            return;
        }

        try
        {
            var message = payload.ToMessage();
            var json = message.ToJson();
            var bytes = System.Text.Encoding.UTF8.GetBytes(json);

            await _clientWebSocket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                cancellationToken
            );

            Log.Debug($"[Network] Sent message of type: {message.Type}");
        }
        catch (Exception ex)
        {
            Log.Error($"[Network] Error sending message: {ex.Message}");
        }
    }

    /// <summary>
    /// Forces the network service to disconnect the current WebSocket and enter the retry loop.
    /// </summary>
    public async Task ForceDisconnectAndRetryAsync()
    {
        if (_clientWebSocket != null && _clientWebSocket.State == WebSocketState.Open)
        {
            Log.Info("[Network] Forcefully disconnecting to trigger a retry...");
            _forceRetry = true;
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                await _clientWebSocket.CloseOutputAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "Client reconnecting",
                    cts.Token
                );
            }
            catch { }
        }
    }
}

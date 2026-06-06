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
    private readonly ClientWebSocket _clientWebSocket;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServerConnectionService"/> class.
    /// </summary>
    /// <param name="config">The configuration of the client.</param>
    public ServerConnectionService(AIConfig config)
    {
        _config = config;
        _clientWebSocket = new ClientWebSocket();
    }

    /// <summary>
    /// Executes the connection logic.
    /// </summary>
    /// <param name="stoppingToken">A token that signals when the service should be stopped.</param>
    public async Task RunAsync(CancellationToken stoppingToken)
    {
        var serverUri = new Uri(_config.ServerUrl);
        Log.Info(
            $"[Network] Initiating WebSocket connection to {serverUri} as '{_config.Name}'..."
        );

        try
        {
            await _clientWebSocket.ConnectAsync(serverUri, stoppingToken);
            Log.Info("[Network] Successfully connected to the server!");

            var buffer = new byte[1024 * 1024];
            while (_clientWebSocket.State == WebSocketState.Open && !stoppingToken.IsCancellationRequested)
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
                        return;
                    }

                    ms.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    string json = System.Text.Encoding.UTF8.GetString(ms.ToArray());

                    try
                    {
                        var (type, payload) = json.ParseMessage();
                        Log.Info($"[Network] Received message of type: {type}");

                        // TODO: Handle message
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
        if (_clientWebSocket.State != WebSocketState.Open)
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

            Log.Info($"[Network] Sent message of type: {message.Type}");
        }
        catch (Exception ex)
        {
            Log.Error($"[Network] Error sending message: {ex.Message}");
        }
    }
}

using System.Net.WebSockets;
using PomomonAI.Configuration;
using PomomonAI.Tools;

namespace PomomonAI.Network;

/// <summary>
/// A service that establishes and manages the persistent WebSocket connection to the game server.
/// </summary>
public class ServerConnectionService
{
    private readonly AIConfig _config;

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
    /// <param name="stoppingToken">A token that signals when the service should be stopped.</param>
    public async Task RunAsync(CancellationToken stoppingToken)
    {
        var serverUri = new Uri(_config.ServerUrl);
        Log.Info(
            $"[Network] Initiating WebSocket connection to {serverUri} as '{_config.Name}'..."
        );

        using var clientWebSocket = new ClientWebSocket();
        try
        {
            await clientWebSocket.ConnectAsync(serverUri, stoppingToken);
            Log.Info("[Network] Successfully connected to the server!");

            // TODO: Listen to incoming messages and act
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (TaskCanceledException)
        {
            Log.Info("[Network] Connection was terminated.");
        }
        catch (Exception ex)
        {
            Log.Error($"[Network] Error establishing connection: {ex.Message}");
        }
    }
}

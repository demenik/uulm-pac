using PomomonAI.Configuration;
using PomomonAI.Network;
using PomomonAI.Tools;

namespace PomomonAI.Core;

/// <summary>
/// A central service managing session selection logic.
/// </summary>
public partial class SessionManager
{
    private readonly AIConfig _config;
    private readonly ServerConnectionService _network;
    private readonly LobbyManager _lobbyManager;
    private readonly GameManager _gameManager;
    private readonly GameStatisticsTracker _statsTracker;

    /// <summary>
    /// Gets or sets the action to perform when a fatal error occurs and the application needs to exit.
    /// By default, this calls Environment.Exit.
    /// </summary>
    public Action<int> ExitHandler { get; set; } = Environment.Exit;

    /// <inheritdoc />
    public ClientState State { get; private set; } = new ClientState();

    /// <summary>
    /// Initializes a new instance of the <see cref="SessionManager"/> class.
    /// </summary>
    /// <param name="config">The AI configuration.</param>
    /// <param name="networkService">The server connection service.</param>
    /// <param name="statsTracker">The game statistics tracker.</param>
    public SessionManager(
        AIConfig config,
        ServerConnectionService networkService,
        GameStatisticsTracker statsTracker
    )
    {
        _config = config;
        _network = networkService;
        _statsTracker = statsTracker;
        _lobbyManager = new LobbyManager(_config, _network, State);
        _gameManager = new GameManager(State, _network, _config, _statsTracker);
    }

    /// <summary>
    /// Starts the AI state loop, handling reconnections autonomously.
    /// </summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await _network.RunAsync(OnConnectedAsync, OnMessageReceivedAsync, cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
            {
                Log.Info("[State] Waiting 5 seconds before attempting to reconnect...");
                try
                {
                    await Task.Delay(5000, cancellationToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }
    }
}

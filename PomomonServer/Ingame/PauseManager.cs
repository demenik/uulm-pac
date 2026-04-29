using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Manages the pause state of an active game match.
/// </summary>
public class PauseManager
{
    private readonly IngameClass _ingame;
    private readonly Session _session;

    /// <summary>
    /// Gets a value indicating whether the game is currently paused.
    /// </summary>
    public bool IsPaused { get; private set; }
    private int _remainingDurationMs;

    /// <summary>
    /// Initializes a new instance of the <see cref="PauseManager"/> class.
    /// </summary>
    /// <param name="ingame">The ingame orchestrator.</param>
    /// <param name="session">The current session.</param>
    public PauseManager(IngameClass ingame, Session session)
    {
        _ingame = ingame;
        _session = session;
    }

    /// <summary>
    /// Resets the pause state. Should be called when a new phase starts.
    /// </summary>
    public void Reset()
    {
        IsPaused = false;
        _remainingDurationMs = 0;
    }

    /// <summary>
    /// Processes a pause or resume request from a client.
    /// </summary>
    public async Task HandlePauseRequestAsync(ConnectedClient client, PauseRequestData pauseRequest)
    {
        // Only human players can pause/resume
        if (client.Role == PlayerRole.AI)
        {
            await client.SendErrorAsync(ErrorCode.AI_UNABLE_TO_PAUSE, null);
            return;
        }

        if (client.Role == PlayerRole.SPECTATOR)
        {
            await client.SendErrorAsync(ErrorCode.SPECTATORS_UNABLE_TO_PAUSE, null);
            return;
        }

        if (client.Role != PlayerRole.PLAYER)
            return;

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        if (pauseRequest.Pause && !IsPaused)
        {
            IsPaused = true;
            // Calculate how much time is left in the current phase
            _remainingDurationMs = (int)Math.Max(0, _ingame.PhaseExpectedEnd - now);
            _ingame.CancelPhaseTimer();

            await _session.BroadcastMessage(new PausedData
            {
                Paused = true,
                TimerStart = now
            });
        }
        else if (!pauseRequest.Pause && IsPaused)
        {
            IsPaused = false;
            // Resume the timer with the stored remaining duration
            _ingame.StartPhaseTimer(_remainingDurationMs);

            await _session.BroadcastMessage(new PausedData
            {
                Paused = false,
                TimerStart = now
            });
        }
    }
}

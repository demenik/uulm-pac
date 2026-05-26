using PomomonShared.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Manages the pause state of an active game match.
/// </summary>
public class PauseManager
{
    private static readonly ILogger<PauseManager>? _logger =
        PomomonServer.Tools.Log.ForContext<PauseManager>();

    private readonly IngameClass _ingame;
    private readonly Session _session;

    /// <summary>
    /// Gets a value indicating whether the game is currently paused.
    /// </summary>
    public bool IsPaused { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a pause has been requested for the next phase.
    /// </summary>
    public bool PauseRequested { get; private set; }

    /// <summary>
    /// Gets the Unix timestamp (in milliseconds) when the current pause started.
    /// </summary>
    public long PauseStartedAtMs { get; private set; }

    private PhaseType? _pendingPhase;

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
    /// Resets the pause state. Should be called when a new game starts.
    /// </summary>
    public void Reset()
    {
        IsPaused = false;
        PauseRequested = false;
        _pendingPhase = null;
        PauseStartedAtMs = 0;
    }

    /// <summary>
    /// Checks if a pause was requested and enters the paused state if so.
    /// This should be called during phase transitions.
    /// </summary>
    /// <param name="nextPhase">The phase that is about to start.</param>
    /// <returns>True if the game entered a paused state; otherwise, false.</returns>
    public async Task<bool> ExecutePauseIfRequestedAsync(PhaseType nextPhase)
    {
        if (PauseRequested)
        {
            _logger?.LogInformation(
                "Session {SessionId} is entering pause before phase {Phase}.",
                _session.Id,
                nextPhase
            );

            IsPaused = true;
            _pendingPhase = nextPhase;
            PauseStartedAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            await _session.BroadcastMessage(
                new PausedData { Paused = true, TimerStart = PauseStartedAtMs }
            );
            return true;
        }

        return false;
    }

    /// <summary>
    /// Processes a pause or resume request from a client.
    /// </summary>
    public async Task HandlePauseRequestAsync(ConnectedClient client, PauseRequestData pauseRequest)
    {
        // Only human players can pause/resume
        if (client.Role == PlayerRole.AI)
        {
            throw new ProtocolViolationException(ErrorCode.AI_UNABLE_TO_PAUSE);
        }

        if (client.Role == PlayerRole.SPECTATOR)
        {
            throw new ProtocolViolationException(ErrorCode.SPECTATORS_UNABLE_TO_PAUSE);
        }

        if (client.Role != PlayerRole.PLAYER)
            return;

        if (pauseRequest.Pause)
        {
            if (!IsPaused && !PauseRequested)
            {
                _logger?.LogInformation("Pause requested for Session {SessionId}.", _session.Id);

                PauseRequested = true;
            }
        }
        else if (IsPaused)
        {
            _logger?.LogInformation(
                "Session {SessionId} is resuming. Continuing with phase {Phase}.",
                _session.Id,
                _pendingPhase
            );

            IsPaused = false;
            PauseRequested = false;

            if (_pendingPhase.HasValue)
            {
                var phaseToStart = _pendingPhase.Value;
                _pendingPhase = null;

                await _session.BroadcastMessage(
                    new PausedData
                    {
                        Paused = false,
                        TimerStart = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    }
                );

                await _ingame.TransitionToPhase(phaseToStart);
            }
        }

        // NOTE: Send error if e.g. "pause": false and the game is not paused?
        // See https://discord.com/channels/1450090558377693212/1500791139022667797/1500791139022667797
    }
}

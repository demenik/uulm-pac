using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Base class for all ingame phases, providing shared logic for timers and communication.
/// </summary>
public abstract class IngamePhase
{
    /// <summary>
    /// Gets the <see cref="IngameClass"/> orchestrator for this session.
    /// </summary>
    protected readonly IngameClass Ingame;

    /// <summary>
    /// Gets the <see cref="Session"/> associated with this phase.
    /// </summary>
    protected readonly Session Session;

    /// <summary>
    /// Gets the <see cref="PhaseType"/> representing this phase.
    /// </summary>
    public abstract PhaseType Type { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="IngamePhase"/> class.
    /// </summary>
    /// <param name="ingame">The ingame orchestrator.</param>
    /// <param name="session">The current session.</param>
    protected IngamePhase(IngameClass ingame, Session session)
    {
        Ingame = ingame;
        Session = session;
    }

    /// <summary>
    /// Initializes the phase, calculates timers, and broadcasts PhaseStartData to all clients.
    /// </summary>
    public virtual async Task StartAsync(int round)
    {
        var durations = Session.MatchConfig.Durations;

        int actionDuration = Type switch
        {
            PhaseType.SUPPLY_PHASE => durations.Supply,
            PhaseType.PLACEMENT_PHASE => durations.Place,
            PhaseType.MOVEMENT_PHASE => durations.Move,
            PhaseType.FIGHT_PHASE => durations.Fighting,
            PhaseType.END_PHASE => durations.End,
            _ => 0,
        };

        int animationDuration = Type switch
        {
            PhaseType.SUPPLY_PHASE => durations.SupplyAnimation,
            PhaseType.PLACEMENT_PHASE => durations.PlaceAnimation,
            PhaseType.MOVEMENT_PHASE => durations.MoveAnimation,
            PhaseType.FIGHT_PHASE => durations.FightingAnimation,
            PhaseType.END_PHASE => durations.EndAnimation,
            _ => 0,
        };

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        long actionEnd = now + actionDuration;
        long phaseEnd = actionEnd + animationDuration;

        await Session.BroadcastMessage(
            new PhaseStartData
            {
                Phase = Type,
                Round = round,
                ActionEnd = actionEnd,
                PhaseEnd = phaseEnd,
            }
        );

        // Set up the internal timer for the action duration (to check for timeouts)
        Ingame.StartActionTimer(actionDuration);

        // Set up the internal timer for the total phase duration
        Ingame.StartPhaseTimer(actionDuration + animationDuration, phaseEnd);
    }

    /// <summary>
    /// Handles incoming messages. Returns true if the message was handled, false otherwise.
    /// </summary>
    public abstract Task<bool> HandleMessageAsync(IngamePlayer player, object payload);

    /// <summary>
    /// Checks if a specific player has submitted an action for this phase.
    /// </summary>
    /// <param name="playerId">The ID of the player to check.</param>
    /// <returns>True if an action was submitted; otherwise, false.</returns>
    public abstract bool HasSubmittedAction(Guid playerId);

    /// <summary>
    /// Executed when the phase's total duration expires.
    /// </summary>
    public virtual Task OnTimerExpiredAsync()
    {
        return Task.CompletedTask;
    }
}

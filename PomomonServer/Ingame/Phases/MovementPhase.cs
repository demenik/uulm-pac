using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame;

/// <summary>
/// Handles the movement phase logic, specifically validating that Poms only move between adjacent tiles.
/// </summary>
public class MovementPhase : IngamePhase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MovementPhase"/> class.
    /// </summary>
    /// <param name="ingame">The ingame orchestrator.</param>
    /// <param name="session">The current session.</param>
    public MovementPhase(IngameClass ingame, Session session) : base(ingame, session)
    {
    }

    /// <summary>
    /// Gets the type of this phase
    /// </summary>
    public override PhaseType Type => PhaseType.MOVEMENT_PHASE;

    /// <summary>
    /// Handles incoming messages during the movement phase.
    /// Validates that each requested move is topologically valid.
    /// </summary>
    /// <param name="player"></param>
    /// <param name="payload"></param>
    /// <returns>
    /// True if the message was handled (even if invalid), otherwise false.
    /// </returns>
    public override async Task<bool> HandleMessageAsync(IngamePlayer player, object payload)
    {
        // ignore messages that are not movement-related
        if (payload is not PomMovementData movementData)
            return false;

        // In the movement phase, a new message from a player replaces their previous move requests.
        ClearDeferredActions(player);

        // Validate each move sent by the client
        foreach (var move in movementData.Moves)
        {
            var from = (move.From.X, move.From.Y);
            var to = (move.To.X, move.To.Y);

            // Check if 'from' exists and if 'to' is a neighbor (direct or water route)
            if (!Session.BoardConfig.GraphEdges.TryGetValue(from, out var neighbors) || !neighbors.Contains(to))
            {
                await player.Client.SendErrorAsync(ErrorCode.INVALID_MOVE_NON_ADJACENT, null);
                // If any move is invalid, we clear all movements for this player for safety.
                ClearDeferredActions(player);
                return true;
            }

            // Store the action to be executed later
            AddDeferredAction(player, async () =>
            {
                // TODO: Actual game state update for moving a Pom
                await Task.CompletedTask;
            });
        }

        return true;
    }
}

using PomomonAI.State;
using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core.Game;

/// <summary>
/// A manager that handles the game state and logic after the match has started.
/// </summary>
public class GameManager
{
    private readonly ClientState _state;

    /// <summary> Optimized simulation state for DUCT/MCTS. Updated alongside ClientState. </summary>
    public SimGameState SimState;

    /// <summary>
    /// Gets a value indicating whether the game is currently paused.
    /// </summary>
    public bool IsPaused { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="GameManager"/> class.
    /// </summary>
    /// <param name="state">The client state.</param>
    public GameManager(ClientState state)
    {
        _state = state;
        SimState = new SimGameState(new SimPlayer[6], new SimPom[500]);
    }

    /// <summary>
    /// Handles incoming messages when the client is in the game state.
    /// </summary>
    /// <param name="type">The received message type.</param>
    /// <param name="payload">The message payload.</param>
    public Task HandleMessageAsync(MessageType type, object payload)
    {
        switch (type, payload)
        {
            case (MessageType.SUPPLY_UPDATE, SupplyUpdateData supplyUpdate):
                if (_state.PlayerId.HasValue)
                    SimState.ApplySupplyUpdate(supplyUpdate, _state.PlayerId.Value);
                break;
            case (MessageType.PAUSED, PausedData pausedData):
                IsPaused = pausedData.Paused;
                if (IsPaused)
                    Log.Info("[Game] Game paused.");
                else
                    Log.Info("[Game] Game resumed.");
                break;
            default:
                Log.Warning($"Unhandled message type: {type}");
                break;
        }

        // TODO: Handle PhaseStart and GameState and rest
        return Task.CompletedTask;
    }

    /// <summary>
    /// Resets the game manager state.
    /// </summary>
    public void Reset()
    {
        SimState = new SimGameState(new SimPlayer[6], new SimPom[500]);
        IsPaused = false;
    }
}

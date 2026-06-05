using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core.Game;

/// <summary>
/// A manager that handles the game state and logic after the match has started.
/// </summary>
public class GameManager
{
    private readonly ClientState _state;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameManager"/> class.
    /// </summary>
    /// <param name="state">The client state.</param>
    public GameManager(ClientState state)
    {
        _state = state;
    }

    /// <summary>
    /// Handles incoming messages when the client is in the game state.
    /// </summary>
    /// <param name="type">The received message type.</param>
    /// <param name="payload">The message payload.</param>
    public Task HandleMessageAsync(MessageType type, object payload)
    {
        if (type == MessageType.SUPPLY_UPDATE && payload is SupplyUpdateData supplyUpdate)
        {
            HandleSupplyUpdate(supplyUpdate); // Not asynchron, because there is no decision to be made and send
        }

        // TODO: Handle PhaseStart and GameState and rest
        return Task.CompletedTask;
    }

    private void HandleSupplyUpdate(SupplyUpdateData supplyUpdate)
    {
        _state.AiPlayerState.OwnedBerries =
            supplyUpdate.BerriesAmount.FirstOrDefault(p => p.PlayerId == _state.PlayerId)?.Total ?? 0;
        Log.Info($"[InGame] Supply update received. Owned berries: {_state.AiPlayerState.OwnedBerries}");

        foreach (var p in supplyUpdate.Poms)
        {
            _state.AiPlayerState.Poms.FirstOrDefault(kv => kv.Key == p.PomId).Value.Fed = p.Fed;
        }
    }

    /// <summary>
    /// Resets the game manager state.
    /// </summary>
    public void CleanseForGamestart()
    {
        _state.AiPlayerState = new AIPlayerState();
    }
}

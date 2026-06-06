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
        switch (type, payload)
        {
            case (MessageType.SUPPLY_UPDATE, SupplyUpdateData supplyUpdate):
                HandleSupplyUpdate(supplyUpdate);
                break;
            default:
                Log.Warning($"Unhandled message type: {type}");
                break;
        }

        // TODO: Handle PhaseStart and GameState and rest
        return Task.CompletedTask;
    }

    private void HandleSupplyUpdate(SupplyUpdateData supplyUpdate)
    {
        foreach (var bInfo in supplyUpdate.BerriesAmount)
        {
            if (bInfo.PlayerId == _state.PlayerId)
            {
                _state.AiPlayerState.OwnedBerries = bInfo.Total;
                _state.AiPlayerState.SpentBerries = bInfo.Spent;
                _state.AiPlayerState.GainedBerries = bInfo.Gained;
                Log.Info($"[InGame] Supply update received. Owned berries: {_state.AiPlayerState.OwnedBerries}");
                continue;
            }

            if (!_state.Enemies.TryGetValue(bInfo.PlayerId, out var enemyState))
            {
                enemyState = new EnemyState { PlayerId = bInfo.PlayerId };
                _state.Enemies.Add(bInfo.PlayerId, enemyState);
            }

            enemyState.OwnedBerries = bInfo.Total;
            enemyState.Spent = bInfo.Spent;
            enemyState.Gained = bInfo.Gained;
        }

        _state.AiPlayerState.OwnedPoms.Clear();
        foreach (var enemy in _state.Enemies.Values)
        {
            enemy.OwnedPoms.Clear();
        }

        foreach (var p in supplyUpdate.Poms)
        {
            if (p.OwnerId == _state.PlayerId)
            {
                _state.AiPlayerState.OwnedPoms[p.PomId] = p;
                continue;
            }

            if (!_state.Enemies.TryGetValue(p.OwnerId, out var enemyState))
            {
                enemyState = new EnemyState { PlayerId = p.OwnerId };
                _state.Enemies.Add(p.OwnerId, enemyState);
            }

            enemyState.OwnedPoms[p.PomId] = p;
        }
    }

    /// <summary>
    /// Resets the game manager state.
    /// </summary>
    public void Reset()
    {
        _state.AiPlayerState.Reset();
        _state.ResetEnemies();
    }
}

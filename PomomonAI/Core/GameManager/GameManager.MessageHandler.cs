using PomomonAI.Tools;
using PomomonShared.Models;

namespace PomomonAI.Core;

/// <summary>
/// A manager that handles the game state and logic after the match has started.
/// </summary>
public partial class GameManager
{
    /// <summary>
    /// Handles incoming messages when the client is in the game state.
    /// </summary>
    /// <param name="type">The received message type.</param>
    /// <param name="payload">The message payload.</param>
    public async Task HandleMessageAsync(MessageType type, object payload)
    {
        if (!_isInitialized)
            Initialize();

        switch (type, payload)
        {
            case (MessageType.PLAYER_INFO, PlayerInfoData playerInfo):
                SimState.ApplyPlayerInfo(playerInfo, Mapper);
                break;
            case (MessageType.GAMESTATE, GameStateData gameState):
                if (_state.PlayerId.HasValue)
                {
                    SimState.ApplyGameState(
                        gameState,
                        Mapper.GetOrAdd(_state.PlayerId.Value),
                        Mapper
                    );
                    Log.Debug(
                        SimState.GetValueExplanationTable(
                            _searchManager.ActiveWeights,
                            _state.MatchConfig
                        )
                    );
                }
                break;
            case (MessageType.PHASE_START, PhaseStartData phaseStart):
                _statsTracker.RecordPhaseStart(phaseStart);

                SimState.ApplyPhaseStart(phaseStart);
                if (phaseStart.Phase == PhaseType.PLACEMENT_PHASE ||
                    phaseStart.Phase == PhaseType.MOVEMENT_PHASE ||
                    phaseStart.Phase == PhaseType.FIGHT_PHASE)
                {
                    if (_state.PlayerId.HasValue)
                    {
                        List<MCTS.Action> actions = new();
                        if (_config.RandomMode)
                        {
                            Log.Info($"[Game] {phaseStart.Phase} started. Executing random moves...");
                            var simState = SimState; // copy struct
                            var rnd = new Random();
                            int maxActions = phaseStart.Phase == PhaseType.PLACEMENT_PHASE ? 1 : 3;

                            for (int i = 0; i < maxActions; i++)
                            {
                                bool hasAction = false;
                                MCTS.Action action = default;

                                switch (phaseStart.Phase)
                                {
                                    case PhaseType.PLACEMENT_PHASE:
                                        hasAction = simState.TryGetRandomPlacementAction(
                                            Mapper.GetOrAdd(_state.PlayerId.Value),
                                            _state.MatchConfig!,
                                            rnd,
                                            out action
                                        );
                                        break;
                                    case PhaseType.MOVEMENT_PHASE:
                                        hasAction = simState.TryGetRandomMovementAction(
                                            Mapper.GetOrAdd(_state.PlayerId.Value),
                                            _state.MatchConfig!,
                                            _state.BoardConfig!,
                                            rnd,
                                            out action
                                        );
                                        break;
                                    case PhaseType.FIGHT_PHASE:
                                        hasAction = simState.TryGetRandomFightAction(
                                            Mapper.GetOrAdd(_state.PlayerId.Value),
                                            rnd,
                                            out action
                                        );
                                        break;
                                }

                                if (hasAction)
                                {
                                    actions.Add(action);
                                    simState.ApplyAction(Mapper.GetOrAdd(_state.PlayerId.Value), ref action, _state.MatchConfig!, rnd);
                                }
                                else
                                    break; // No more valid random actions
                            }

                            await Task.Delay(300);
                        }
                        else
                        {
                            Log.Info($"[Game] {phaseStart.Phase} started. Executing MCTS search...");
                            int baseTimeLimitMs = _config.ComplexityFactor * 95;
                            long currentTimeMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                            long remainingTimeMs = phaseStart.ActionEnd - currentTimeMs;
                            int actualTimeLimitMs = (int)Math.Min(baseTimeLimitMs, Math.Max(0, remainingTimeMs - 500));
                            _searchManager.SetTimeLimitMs(actualTimeLimitMs);

                            // Dynamic Mode Switching
                            double scoreRatio = SimState.ComputeValue(_weights.Strict, _state.MatchConfig);
                            string selectedMode = "Balanced";
                            if (scoreRatio > 0.3)
                            {
                                _searchManager.ActiveWeights = _weights.Advantage;
                                selectedMode = "Advantage";
                            }
                            else if (scoreRatio < -0.15)
                            {
                                _searchManager.ActiveWeights = _weights.Comeback;
                                selectedMode = "Comeback";
                            }
                            else
                            {
                                _searchManager.ActiveWeights = _weights.Balanced;
                            }
                            Log.Info($"[Game] Mode selected: {selectedMode} (Score: {scoreRatio:F2})");

                            var (mctsActions, stats) = _searchManager.Search(
                                ref SimState,
                                Mapper.GetOrAdd(_state.PlayerId.Value),
                                _state.MatchConfig!,
                                _state.BoardConfig!
                            );
                            actions = mctsActions;
                            _gameStats.Add(stats);
                        }

                        var payloadData = MCTS.Action.AggregateToPayload(actions, phaseStart.Phase, in SimState, Mapper);

                        if (payloadData != null)
                        {
                            Log.Debug($"[Game] Sending action payload for {phaseStart.Phase}...");
                            await _network.SendMessageAsync(payloadData);
                        }
                    }
                }
                break;
            case (MessageType.SUPPLY_UPDATE, SupplyUpdateData supplyUpdate):
                _statsTracker.RecordSupplyUpdate(supplyUpdate, _state.PlayerId);

                if (_state.PlayerId.HasValue)
                    SimState.ApplySupplyUpdate(supplyUpdate, Mapper.GetOrAdd(_state.PlayerId.Value), Mapper);
                break;
            case (MessageType.PLACE_UPDATE, PlaceUpdateData placeUpdate):
                _statsTracker.RecordPlaceUpdate(placeUpdate, _state.PlayerId, SimState, Mapper);

                if (_state.PlayerId.HasValue)
                    SimState.ApplyPlaceUpdate(placeUpdate, Mapper.GetOrAdd(_state.PlayerId.Value), Mapper);
                break;
            case (MessageType.MOVE_UPDATE, MoveUpdateData moveUpdate):
                if (_state.PlayerId.HasValue)
                    SimState.ApplyMoveUpdate(moveUpdate, Mapper.GetOrAdd(_state.PlayerId.Value), Mapper);
                break;
            case (MessageType.FIGHT_UPDATE, FightUpdateData fightUpdate):
                _statsTracker.RecordFightUpdate(fightUpdate, _state.PlayerId, SimState, Mapper);

                SimState.ApplyFightUpdate(fightUpdate, Mapper);
                break;
            case (MessageType.END_MESSAGE, EndMessageData endMessage):
                _statsTracker.RecordEndMessage(endMessage, _state.PlayerId, SimState, Mapper);

                SimState.ApplyEndMessage(endMessage, Mapper);
                break;
            case (MessageType.PAUSED, PausedData pausedData):
                IsPaused = pausedData.Paused;
                if (IsPaused)
                    Log.Info("[Game] Game paused.");
                else
                    Log.Info("[Game] Game resumed.");
                break;
            case (MessageType.ERROR, ErrorData errorData):
                Log.Error($"[Game] Received server error: {errorData.Code} - {errorData.Reason}");
                break;
            default:
                Log.Warning($"Unhandled message type: {type}");
                break;
        }
    }
}

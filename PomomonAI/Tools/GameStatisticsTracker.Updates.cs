using PomomonAI.State;
using PomomonShared.Models;

namespace PomomonAI.Tools;

public partial class GameStatisticsTracker
{
    /// <summary>
    /// Records the start of a new phase.
    /// </summary>
    /// <param name="phaseStart">The phase start data.</param>
    public void RecordPhaseStart(PhaseStartData phaseStart) =>
        RoundsPlayed = Math.Max(RoundsPlayed, phaseStart.Round);

    /// <summary>
    /// Records a supply update.
    /// </summary>
    /// <param name="supplyUpdate">The supply update data.</param>
    /// <param name="playerId">The current player's ID.</param>
    public void RecordSupplyUpdate(SupplyUpdateData supplyUpdate, Guid? playerId)
    {
        if (playerId.HasValue)
        {
            var mySupply = supplyUpdate.BerriesAmount.FirstOrDefault(b =>
                b.PlayerId == playerId.Value
            );

            if (mySupply != null)
                GeneratedBerries += mySupply.Gained;
        }
    }

    /// <summary>
    /// Records a place update.
    /// </summary>
    /// <param name="placeUpdate">The place update data.</param>
    /// <param name="playerId">The current player's ID.</param>
    /// <param name="simState">The simulation game state.</param>
    /// <param name="mapper">The GUID mapper.</param>
    public void RecordPlaceUpdate(
        PlaceUpdateData placeUpdate,
        Guid? playerId,
        SimGameState simState,
        GuidMapper mapper
    )
    {
        if (playerId.HasValue)
        {
            short myId = mapper.GetOrAdd(playerId.Value);
            foreach (var p in placeUpdate.Poms)
            {
                if (mapper.GetOrAdd(p.OwnerId) == myId)
                {
                    bool exists = false;
                    short pId = mapper.GetOrAdd(p.PomId);
                    for (int i = 0; i < simState.PomCount; i++)
                    {
                        if (simState.Poms[i].PomId == pId)
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (!exists)
                    {
                        BoughtPoms++;

                        switch (p.Type)
                        {
                            case PomType.WATER:
                                BoughtWater++;
                                break;
                            case PomType.FIRE:
                                BoughtFire++;
                                break;
                            case PomType.PLANT:
                                BoughtPlant++;
                                break;
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Records a fight update.
    /// </summary>
    /// <param name="fightUpdate">The fight update data.</param>
    /// <param name="playerId">The current player's ID.</param>
    /// <param name="simState">The simulation game state.</param>
    /// <param name="mapper">The GUID mapper.</param>
    public void RecordFightUpdate(
        FightUpdateData fightUpdate,
        Guid? playerId,
        SimGameState simState,
        GuidMapper mapper
    )
    {
        if (playerId.HasValue)
        {
            short myId = mapper.GetOrAdd(playerId.Value);

            SimGameState stateCopy = new SimGameState(
                new SimPlayer[simState.EnemyCount],
                new SimPom[simState.PomCount],
                new SimTerritory[simState.TerritoryCount]
            );
            simState.DeepCloneTo(ref stateCopy);

            foreach (var attack in fightUpdate.Attacks)
            {
                bool amInvolved = (
                    mapper.GetOrAdd(attack.Attacker) == myId
                    || mapper.GetOrAdd(attack.Target) == myId
                );
                if (amInvolved)
                {
                    int myPomsBefore = 0;
                    int enemyPomsBefore = 0;
                    for (int i = 0; i < stateCopy.PomCount; i++)
                    {
                        if (stateCopy.Poms[i].X == attack.X && stateCopy.Poms[i].Y == attack.Y)
                        {
                            if (stateCopy.Poms[i].OwnerId == myId)
                                myPomsBefore++;
                            else if (
                                stateCopy.Poms[i].OwnerId == mapper.GetOrAdd(attack.Target)
                                || stateCopy.Poms[i].OwnerId == mapper.GetOrAdd(attack.Attacker)
                            )
                                enemyPomsBefore++;
                        }
                    }

                    int myPomsAfter = 0;
                    int enemyPomsAfter = 0;

                    for (int i = 0; i < stateCopy.PomCount; i++)
                    {
                        if (stateCopy.Poms[i].X == attack.X && stateCopy.Poms[i].Y == attack.Y)
                        {
                            if (attack.Poms.Contains(mapper.GetGuid(stateCopy.Poms[i].PomId)))
                            {
                                if (stateCopy.Poms[i].OwnerId == myId)
                                    myPomsAfter++;
                                else if (
                                    stateCopy.Poms[i].OwnerId == mapper.GetOrAdd(attack.Target)
                                    || stateCopy.Poms[i].OwnerId == mapper.GetOrAdd(attack.Attacker)
                                )
                                    enemyPomsAfter++;
                            }
                        }
                    }

                    LostPoms += (myPomsBefore - myPomsAfter);

                    if (myPomsBefore > 0 && enemyPomsBefore > 0)
                    {
                        if (myPomsAfter > 0 && enemyPomsAfter == 0)
                            FightsWon++;
                        else if (myPomsAfter == 0 && enemyPomsAfter > 0)
                            FightsLost++;
                    }
                }

                // Update stateCopy for subsequent attacks by removing dead Poms
                for (int i = stateCopy.PomCount - 1; i >= 0; i--)
                {
                    if (stateCopy.Poms[i].X == attack.X && stateCopy.Poms[i].Y == attack.Y)
                    {
                        if (!attack.Poms.Contains(mapper.GetGuid(stateCopy.Poms[i].PomId)))
                        {
                            stateCopy.Poms[i] = stateCopy.Poms[stateCopy.PomCount - 1];
                            stateCopy.PomCount--;
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Records an end message update.
    /// </summary>
    /// <param name="endMessage">The end message data.</param>
    /// <param name="playerId">The current player's ID.</param>
    /// <param name="simState">The simulation game state.</param>
    /// <param name="mapper">The GUID mapper.</param>
    public void RecordEndMessage(
        EndMessageData endMessage,
        Guid? playerId,
        SimGameState simState,
        GuidMapper mapper
    )
    {
        if (playerId.HasValue)
        {
            short myId = mapper.GetOrAdd(playerId.Value);
            foreach (var p in endMessage.Poms)
            {
                short pId = mapper.GetOrAdd(p.PomId);
                for (int i = 0; i < simState.PomCount; i++)
                {
                    if (simState.Poms[i].PomId == pId && simState.Poms[i].OwnerId == myId)
                    {
                        FledPoms++;
                        break;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Records match statistics gathered by the game manager.
    /// </summary>
    /// <param name="gameStats">The list of MCTS search stats.</param>
    /// <param name="usedWeights">The weights used by the AI.</param>
    /// <param name="matchConfig">The match configuration.</param>
    /// <param name="players">The list of players in the match.</param>
    /// <param name="playerId">The current player's ID.</param>
    public void RecordMatchStats(
        List<PomomonAI.MCTS.MctsSearchStats> gameStats,
        string usedWeights,
        MatchConfig? matchConfig,
        List<PlayerEntry>? players,
        Guid? playerId
    )
    {
        if (gameStats.Count > 0)
        {
            AvgCalcTimeMs = (float)gameStats.Average(s => s.TimeTakenMs);
            AvgMctsDepth = (float)gameStats.Average(s => s.MaxDepth);
            AvgMctsScore = (float)gameStats.Average(s => s.BestValue);
        }

        UsedWeights = usedWeights;
        if (matchConfig != null)
            MaxRounds = matchConfig.Match.MaxRounds;

        if (players != null)
        {
            TotalOpponents = Math.Max(0, players.Count - 1);
            AiOpponents = players.Count(p => p.Role == PlayerRole.AI && p.PlayerId != playerId);
        }
    }
}

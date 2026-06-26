using PomomonAI.MCTS;
using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies a simulated MCTS action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The MCTS action to execute.</param>
    /// <param name="config">The match configuration to query Pom costs.</param>
    /// <param name="random">The random number generator to use.</param>
    public void ApplyAction(short playerId, ref MCTS.Action action, MatchConfig config, Random random)
    {
        if (action.Type == ActionType.None)
        {
            if (Player.PlayerId == playerId)
                Player.PassedThisPhase = true;
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == playerId)
                    {
                        Enemies[i].PassedThisPhase = true;
                        break;
                    }
                }
            }
            return;
        }

        switch (action.Type)
        {
            case ActionType.Placement:
                ApplyPlacementAction(playerId, ref action, config);
                break;
            case ActionType.Movement:
                ApplyMovementAction(playerId, ref action, config);
                break;
            case ActionType.Fighting:
                ApplyFightingAction(playerId, ref action, config, random);
                break;
        }
    }

    /// <summary> Applies a simulated placement action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The MCTS action to execute.</param>
    /// <param name="config">The match configuration to query Pom costs.</param>
    public void ApplyPlacementAction(short playerId, ref MCTS.Action action, MatchConfig config)
    {
        if (action.Type != ActionType.Placement)
            return;

        int totalCost =
            (action.PlaceWaterCount * CostWater)
            + (action.PlacePlantCount * CostPlant)
            + (action.PlaceFireCount * CostFire);

        if (Player.PlayerId == playerId)
        {
            if (totalCost > Player.OwnedBerries)
                return;

            Player.OwnedBerries -= totalCost;
            Player.SpentBerries += totalCost;
        }
        else
        {
            for (int i = 0; i < EnemyCount; i++)
            {
                if (Enemies[i].PlayerId == playerId)
                {
                    if (totalCost > Enemies[i].OwnedBerries)
                        return;

                    Enemies[i].OwnedBerries -= totalCost;
                    Enemies[i].SpentBerries += totalCost;
                    break;
                }
            }
        }

        for (int i = 0; i < action.PlaceWaterCount && PomCount < Poms.Length; i++)
        {
            Poms[PomCount++] = new SimPom
            {
                PomId = (short)(1000 + PomCount),
                OwnerId = playerId,
                Type = PomType.WATER,
                X = action.PlaceX,
                Y = action.PlaceY,
                Fed = true,
            };
        }

        for (int i = 0; i < action.PlacePlantCount && PomCount < Poms.Length; i++)
        {
            Poms[PomCount++] = new SimPom
            {
                PomId = (short)(1000 + PomCount),
                OwnerId = playerId,
                Type = PomType.PLANT,
                X = action.PlaceX,
                Y = action.PlaceY,
                Fed = true,
            };
        }

        for (int i = 0; i < action.PlaceFireCount && PomCount < Poms.Length; i++)
        {
            Poms[PomCount++] = new SimPom
            {
                PomId = (short)(1000 + PomCount),
                OwnerId = playerId,
                Type = PomType.FIRE,
                X = action.PlaceX,
                Y = action.PlaceY,
                Fed = true,
            };
        }
    }

    /// <summary> Applies a simulated movement action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The MCTS action to execute.</param>
    /// <param name="config">The match configuration.</param>
    public void ApplyMovementAction(short playerId, ref MCTS.Action action, MatchConfig config)
    {
        if (action.Type != ActionType.Movement)
            return;

        if (action.MoveWaterRoute)
        {
            int routeId = -1;
            if (
                WaterRouteIdMap.TryGetValue(
                    ((action.MoveFromX, action.MoveFromY), (action.MoveToX, action.MoveToY)),
                    out int id
                )
            )
                routeId = id;

            if (routeId != -1 && !IsWaterRoutePaid(routeId))
            {
                int toll = WaterRouteToll;
                if (Player.PlayerId == playerId)
                {
                    if (toll > Player.OwnedBerries) return;
                    Player.OwnedBerries -= toll;
                    Player.SpentBerries += toll;
                }
                else
                {
                    bool found = false;
                    for (int i = 0; i < EnemyCount; i++)
                    {
                        if (Enemies[i].PlayerId == playerId)
                        {
                            if (toll > Enemies[i].OwnedBerries) return;
                            Enemies[i].OwnedBerries -= toll;
                            Enemies[i].SpentBerries += toll;
                            found = true;
                            break;
                        }
                    }
                    if (!found) return;
                }
                MarkWaterRoutePaid(routeId);
            }
        }

        int movedCount = 0;
        for (int i = 0; i < PomCount && movedCount < action.MoveCount; i++)
        {
            if (
                Poms[i].OwnerId == playerId
                && Poms[i].X == action.MoveFromX
                && Poms[i].Y == action.MoveFromY
                && Poms[i].Type == action.MovePomType
                && !Poms[i].ActedThisPhase
            )
            {
                Poms[i].X = action.MoveToX;
                Poms[i].Y = action.MoveToY;
                Poms[i].ActedThisPhase = true;
                movedCount++;
            }
        }
    }

    /// <summary> Applies a simulated fighting action to update this state. </summary>
    /// <param name="playerId">The ID of the player performing the action.</param>
    /// <param name="action">The MCTS action to execute.</param>
    /// <param name="config">The match configuration.</param>
    /// <param name="random">The random number generator to use.</param>
    public void ApplyFightingAction(
        short playerId,
        ref MCTS.Action action,
        MatchConfig config,
        Random random
    )
    {
        if (action.Type != ActionType.Fighting)
            return;

        SimCombatEvaluator.ResolveCombat(ref this, playerId, ref action, config, random);
    }
}

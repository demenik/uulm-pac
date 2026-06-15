using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies a GAMESTATE message. </summary>
    public void ApplyGameState(GameStateData gameState, Guid playerId)
    {
        EnemyCount = 0;
        PomCount = 0;
        TerritoryCount = 0;

        foreach (var p in gameState.Players)
        {
            if (p.PlayerId == playerId)
            {
                Player = new SimPlayer { PlayerId = p.PlayerId, OwnedBerries = p.Berries };
            }
            else
            {
                if (EnemyCount < Enemies.Length)
                {
                    Enemies[EnemyCount++] = new SimPlayer
                    {
                        PlayerId = p.PlayerId,
                        OwnedBerries = p.Berries,
                    };
                }
            }
        }

        foreach (var p in gameState.Poms)
        {
            if (PomCount < Poms.Length)
                Poms[PomCount++] = SimPom.FromPom(p);
        }

        foreach (var t in gameState.Territory)
        {
            if (TerritoryCount < Territories.Length)
                Territories[TerritoryCount++] = SimTerritory.FromTerritory(t);
        }
    }

    /// <summary> Applies a PHASE_START message. </summary>
    public void ApplyPhaseStart(PhaseStartData phaseStart)
    {
        CurrentPhase = phaseStart.Phase;
    }

    /// <summary> Applies a SUPPLY_UPDATE message to update this state. </summary>
    /// <param name="supply">The supply update data from the server.</param>
    /// <param name="playerId">The AI's own player ID to identify its berry info.</param>
    public void ApplySupplyUpdate(SupplyUpdateData supply, Guid playerId)
    {
        EnemyCount = 0;
        PomCount = 0;

        foreach (var b in supply.BerriesAmount)
        {
            if (b.PlayerId == playerId)
            {
                Player = new SimPlayer
                {
                    PlayerId = b.PlayerId,
                    OwnedBerries = b.Total,
                    SpentBerries = b.Spent,
                    GainedBerries = b.Gained,
                };
            }
            else
            {
                if (EnemyCount >= Enemies.Length)
                    continue;

                Enemies[EnemyCount++] = new SimPlayer
                {
                    PlayerId = b.PlayerId,
                    OwnedBerries = b.Total,
                    SpentBerries = b.Spent,
                    GainedBerries = b.Gained,
                };
            }
        }

        foreach (var p in supply.Poms)
        {
            if (PomCount >= Poms.Length)
                break;

            Poms[PomCount++] = SimPom.FromPom(p);
        }
    }

    /// <summary> Applies a PLACE_UPDATE message. </summary>
    public void ApplyPlaceUpdate(PlaceUpdateData placeUpdate, Guid playerId)
    {
        foreach (var b in placeUpdate.BerriesAmount)
        {
            if (b.PlayerId == playerId)
            {
                Player.PlayerId = b.PlayerId;
                Player.OwnedBerries = b.Total;
                Player.SpentBerries = b.Spent;
                Player.GainedBerries = b.Gained;
            }
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == b.PlayerId)
                    {
                        Enemies[i].OwnedBerries = b.Total;
                        Enemies[i].SpentBerries = b.Spent;
                        Enemies[i].GainedBerries = b.Gained;
                        break;
                    }
                }
            }
        }

        foreach (var p in placeUpdate.Poms)
        {
            if (PomCount < Poms.Length)
                Poms[PomCount++] = SimPom.FromPom(p);
        }
    }

    /// <summary> Applies a MOVE_UPDATE message. </summary>
    public void ApplyMoveUpdate(MoveUpdateData moveUpdate, Guid playerId)
    {
        foreach (var b in moveUpdate.BerriesAmount)
        {
            if (b.PlayerId == playerId)
            {
                Player.PlayerId = b.PlayerId;
                Player.OwnedBerries = b.Total;
                Player.SpentBerries = b.Spent;
                Player.GainedBerries = b.Gained;
            }
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == b.PlayerId)
                    {
                        Enemies[i].OwnedBerries = b.Total;
                        Enemies[i].SpentBerries = b.Spent;
                        Enemies[i].GainedBerries = b.Gained;
                        break;
                    }
                }
            }
        }

        // Apply moved poms
        foreach (var p in moveUpdate.Poms)
        {
            for (int i = 0; i < PomCount; i++)
            {
                if (Poms[i].PomId == p.PomId)
                {
                    Poms[i] = SimPom.FromPom(p);
                    break;
                }
            }
        }

        // Apply lost poms
        if (moveUpdate.LostPoms != null)
        {
            foreach (var lostPom in moveUpdate.LostPoms)
            {
                RemovePom(lostPom.PomId);
            }
        }
    }

    /// <summary> Applies a FIGHT_UPDATE message. </summary>
    public void ApplyFightUpdate(FightUpdateData fightUpdate)
    {
        foreach (var attack in fightUpdate.Attacks)
        {
            for (int i = PomCount - 1; i >= 0; i--)
            {
                if (Poms[i].X == attack.X && Poms[i].Y == attack.Y)
                {
                    if (Poms[i].OwnerId == attack.Attacker || Poms[i].OwnerId == attack.Target)
                    {
                        if (!attack.Poms.Contains(Poms[i].PomId))
                        {
                            RemovePomAt(i);
                        }
                    }
                }
            }
        }
    }

    /// <summary> Applies an END_MESSAGE. </summary>
    public void ApplyEndMessage(EndMessageData endMessage)
    {
        foreach (var p in endMessage.Poms)
        {
            RemovePom(p.PomId);
        }

        foreach (var t in endMessage.Territory)
        {
            bool found = false;
            for (int i = 0; i < TerritoryCount; i++)
            {
                if (Territories[i].X == t.X && Territories[i].Y == t.Y)
                {
                    Territories[i].OwnerId = t.OwnerId;
                    found = true;
                    break;
                }
            }
            if (!found && TerritoryCount < Territories.Length)
            {
                Territories[TerritoryCount++] = SimTerritory.FromTerritory(t);
            }
        }

        // Eliminate players
        foreach (var elim in endMessage.EliminatedPlayers)
        {
            for (int i = EnemyCount - 1; i >= 0; i--)
            {
                if (Enemies[i].PlayerId == elim)
                {
                    Enemies[i] = Enemies[--EnemyCount];
                    Enemies[EnemyCount] = default;
                }
            }
        }
    }

    private void RemovePom(Guid pomId)
    {
        for (int i = 0; i < PomCount; i++)
        {
            if (Poms[i].PomId == pomId)
            {
                RemovePomAt(i);
                break;
            }
        }
    }

    private void RemovePomAt(int index)
    {
        Poms[index] = Poms[--PomCount];
        Poms[PomCount] = default;
    }
}

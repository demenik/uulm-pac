using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies a GAMESTATE message. </summary>
    public void ApplyGameState(GameStateData gameState, Guid playerId)
    {
        foreach (var p in gameState.Players)
        {
            if (p.PlayerId == playerId)
            {
                Player.PlayerId = p.PlayerId;
                Player.OwnedBerries = p.Berries;
            }
            else
            {
                bool found = false;
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == p.PlayerId)
                    {
                        Enemies[i].OwnedBerries = p.Berries;
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    if (EnemyCount >= Enemies.Length)
                        Array.Resize(ref Enemies, Enemies.Length == 0 ? 4 : Enemies.Length * 2);

                    Enemies[EnemyCount++] = new SimPlayer
                    {
                        PlayerId = p.PlayerId,
                        OwnedBerries = p.Berries,
                        IsDisqualified = false
                    };
                }
            }
        }

        PomCount = 0;
        foreach (var p in gameState.Poms)
        {
            if (PomCount >= Poms.Length)
                Array.Resize(ref Poms, Poms.Length == 0 ? 100 : Poms.Length * 2);

            Poms[PomCount++] = SimPom.FromPom(p);
        }

        TerritoryCount = 0;
        foreach (var t in gameState.Territory)
        {
            if (TerritoryCount >= Territories.Length)
                Array.Resize(ref Territories, Territories.Length == 0 ? 100 : Territories.Length * 2);

            Territories[TerritoryCount++] = SimTerritory.FromTerritory(t);
        }
    }

    /// <summary> Applies a PLAYER_INFO message. </summary>
    public void ApplyPlayerInfo(PlayerInfoData playerInfo)
    {
        if (Player.PlayerId != Guid.Empty)
        {
            bool foundMe = false;
            foreach (var p in playerInfo.Players)
            {
                if (p.PlayerId == Player.PlayerId)
                {
                    foundMe = true;
                    break;
                }
            }
            if (!foundMe) Player.IsDisqualified = true;
        }

        for (int i = 0; i < EnemyCount; i++)
        {
            bool foundEnemy = false;
            foreach (var p in playerInfo.Players)
            {
                if (p.PlayerId == Enemies[i].PlayerId)
                {
                    foundEnemy = true;
                    break;
                }
            }
            if (!foundEnemy) Enemies[i].IsDisqualified = true;
        }
    }

    /// <summary> Applies a PHASE_START message. </summary>
    public void ApplyPhaseStart(PhaseStartData phaseStart)
    {
        CurrentRound = phaseStart.Round;
        CurrentPhase = phaseStart.Phase;
    }

    /// <summary> Applies a SUPPLY_UPDATE message to update this state. </summary>
    /// <param name="supply">The supply update data from the server.</param>
    /// <param name="playerId">The AI's own player ID to identify its berry info.</param>
    public void ApplySupplyUpdate(SupplyUpdateData supply, Guid playerId)
    {
        foreach (var b in supply.BerriesAmount)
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
                bool found = false;
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == b.PlayerId)
                    {
                        Enemies[i].OwnedBerries = b.Total;
                        Enemies[i].SpentBerries = b.Spent;
                        Enemies[i].GainedBerries = b.Gained;
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    if (EnemyCount >= Enemies.Length)
                        Array.Resize(ref Enemies, Enemies.Length == 0 ? 4 : Enemies.Length * 2);

                    Enemies[EnemyCount++] = new SimPlayer
                    {
                        PlayerId = b.PlayerId,
                        OwnedBerries = b.Total,
                        SpentBerries = b.Spent,
                        GainedBerries = b.Gained,
                        IsDisqualified = false
                    };
                }
            }
        }

        PomCount = 0;
        foreach (var p in supply.Poms)
        {
            if (PomCount >= Poms.Length)
                Array.Resize(ref Poms, Poms.Length == 0 ? 100 : Poms.Length * 2);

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
            if (PomCount >= Poms.Length)
                Array.Resize(ref Poms, Poms.Length == 0 ? 100 : Poms.Length * 2);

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
            if (!found)
            {
                if (TerritoryCount >= Territories.Length)
                    Array.Resize(ref Territories, Territories.Length == 0 ? 100 : Territories.Length * 2);

                Territories[TerritoryCount++] = SimTerritory.FromTerritory(t);
            }
        }

        // Mark players as disqualified instead of removing them
        foreach (var elim in endMessage.EliminatedPlayers)
        {
            if (Player.PlayerId == elim)
            {
                Player.IsDisqualified = true;
            }
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == elim)
                    {
                        Enemies[i].IsDisqualified = true;
                        break;
                    }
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

    /// <summary>
    /// Advances the game phase to the next logical phase in MCTS Rollout.
    /// Handles Supply and End phase mechanics automatically.
    /// <param name="config">The match configuration.</param>
    /// <param name="random">The random number generator to use.</param>
    /// </summary>
    public void AdvancePhase(MatchConfig config, Random random)
    {
        for (int i = 0; i < PomCount; i++)
            Poms[i].ActedThisPhase = false;

        PaidWaterRoutes0 = 0;
        PaidWaterRoutes1 = 0;

        switch (CurrentPhase)
        {
            case PhaseType.SUPPLY_PHASE:
                CurrentPhase = PhaseType.PLACEMENT_PHASE;
                break;
            case PhaseType.PLACEMENT_PHASE:
                CurrentPhase = PhaseType.MOVEMENT_PHASE;
                break;
            case PhaseType.MOVEMENT_PHASE:
                CurrentPhase = PhaseType.FIGHT_PHASE;
                break;
            case PhaseType.FIGHT_PHASE:
                CurrentPhase = PhaseType.END_PHASE;
                ApplyEndPhase(config, random);
                break;
            case PhaseType.END_PHASE:
                CurrentPhase = PhaseType.SUPPLY_PHASE;
                ApplySupplyPhase(config, random);
                break;
        }
    }

    private void ApplySupplyPhase(MatchConfig config, Random random)
    {
        // 1. Calculate Income
        Span<int> territories = stackalloc int[EnemyCount + 1];
        Span<int> farms = stackalloc int[EnemyCount + 1];
        territories.Clear();
        farms.Clear();

        for (int i = 0; i < TerritoryCount; i++)
        {
            if (Territories[i].OwnerId.HasValue)
            {
                Guid ownerId = Territories[i].OwnerId!.Value;
                int idx = -1;
                if (ownerId == Player.PlayerId) idx = 0;
                else
                {
                    for (int e = 0; e < EnemyCount; e++)
                    {
                        if (Enemies[e].PlayerId == ownerId)
                        {
                            idx = e + 1;
                            break;
                        }
                    }
                }

                if (idx != -1)
                {
                    territories[idx]++;
                    if (
                        TileTypeMap.TryGetValue(
                            (Territories[i].X, Territories[i].Y),
                            out var tileType
                        )
                        && tileType == TileType.BERRYFARM
                    )
                        farms[idx]++;
                }
            }
        }

        int incomeTile = config.Economy.Income.Tile;
        int incomeFarm = config.Economy.Income.FarmBonus;

        Player.OwnedBerries += territories[0] * incomeTile + farms[0] * incomeFarm;
        for (int i = 0; i < EnemyCount; i++)
        {
            Enemies[i].OwnedBerries += territories[i + 1] * incomeTile + farms[i + 1] * incomeFarm;
        }

        // 2. Reset hunger and shuffle Pom feeding order
        Span<int> pomIndices = stackalloc int[PomCount];
        for (int i = 0; i < PomCount; i++)
        {
            Poms[i].Fed = false;
            int swapIdx = random.Next(i + 1);
            pomIndices[i] = pomIndices[swapIdx];
            pomIndices[swapIdx] = i;
        }

        for (int j = 0; j < PomCount; j++)
        {
            int i = pomIndices[j];
            Guid ownerId = Poms[i].OwnerId;
            int idx = -1;
            if (ownerId == Player.PlayerId) idx = 0;
            else
            {
                for (int e = 0; e < EnemyCount; e++)
                {
                    if (Enemies[e].PlayerId == ownerId)
                    {
                        idx = e + 1;
                        break;
                    }
                }
            }

            if (idx == -1) continue;

            int hunger = config.Poms.TryGetValue(Poms[i].Type, out var stats) ? stats.Hunger : 2;
            if (
                TileTypeMap.TryGetValue((Poms[i].X, Poms[i].Y), out var pomTileType)
                && pomTileType == TileType.ARENA
            )
                hunger += config.Match.arenaExtraHunger;

            if (idx == 0)
            {
                if (Player.OwnedBerries >= hunger)
                {
                    Player.OwnedBerries -= hunger;
                    Poms[i].Fed = true;
                }
            }
            else
            {
                if (Enemies[idx - 1].OwnedBerries >= hunger)
                {
                    Enemies[idx - 1].OwnedBerries -= hunger;
                    Poms[i].Fed = true;
                }
            }
        }
    }

    private void ApplyEndPhase(MatchConfig config, Random random)
    {
        for (int i = PomCount - 1; i >= 0; i--)
        {
            if (!Poms[i].Fed && random.NextDouble() < config.Match.PomFleeChance)
                RemovePomAt(i);
        }
    }
}

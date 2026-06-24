using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies a GAMESTATE message. </summary>
    public void ApplyGameState(GameStateData gameState, short playerId, GuidMapper mapper)
    {
        EnemyCount = 0;
        foreach (var p in gameState.Players)
        {
            if (mapper.GetOrAdd(p.PlayerId) == playerId)
            {
                Player.PlayerId = playerId;
                Player.OwnedBerries = p.Berries;
            }
            else
            {
                bool found = false;
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == mapper.GetOrAdd(p.PlayerId))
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
                        PlayerId = mapper.GetOrAdd(p.PlayerId),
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

            Poms[PomCount++] = SimPom.FromPom(p, mapper);
        }

        TerritoryCount = 0;
        foreach (var t in gameState.Territory)
        {
            if (TerritoryIndexMap.TryGetValue((t.X, t.Y), out int idx))
            {
                Territories[idx] = SimTerritory.FromTerritory(t, mapper);
            }
            else
            {
                TerritoryIndexMap[(t.X, t.Y)] = TerritoryCount;
                if (TerritoryCount >= Territories.Length)
                    Array.Resize(ref Territories, Territories.Length == 0 ? 100 : Territories.Length * 2);
                Territories[TerritoryCount++] = SimTerritory.FromTerritory(t, mapper);
            }
        }
    }

    /// <summary> Applies a PLAYER_INFO message. </summary>
    public void ApplyPlayerInfo(PlayerInfoData playerInfo, GuidMapper mapper)
    {
        if (Player.PlayerId != -1)
        {
            bool foundMe = false;
            foreach (var p in playerInfo.Players)
            {
                if (mapper.GetOrAdd(p.PlayerId) == Player.PlayerId)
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
                if (mapper.GetOrAdd(p.PlayerId) == Enemies[i].PlayerId)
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
    /// <param name="mapper">The GuidMapper instance.</param>
    public void ApplySupplyUpdate(SupplyUpdateData supply, short playerId, GuidMapper mapper)
    {
        foreach (var b in supply.BerriesAmount)
        {
            if (mapper.GetOrAdd(b.PlayerId) == playerId)
            {
                Player.PlayerId = playerId;
                Player.OwnedBerries = b.Total;
                Player.SpentBerries = b.Spent;
                Player.GainedBerries = b.Gained;
            }
            else
            {
                bool found = false;
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == mapper.GetOrAdd(b.PlayerId))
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
                        PlayerId = mapper.GetOrAdd(b.PlayerId),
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

            Poms[PomCount++] = SimPom.FromPom(p, mapper);
        }
    }

    /// <summary> Applies a PLACE_UPDATE message. </summary>
    public void ApplyPlaceUpdate(PlaceUpdateData placeUpdate, short playerId, GuidMapper mapper)
    {
        foreach (var b in placeUpdate.BerriesAmount)
        {
            if (mapper.GetOrAdd(b.PlayerId) == playerId)
            {
                Player.PlayerId = playerId;
                Player.OwnedBerries = b.Total;
                Player.SpentBerries = b.Spent;
                Player.GainedBerries = b.Gained;
            }
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == mapper.GetOrAdd(b.PlayerId))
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

            Poms[PomCount++] = SimPom.FromPom(p, mapper);
        }
    }

    /// <summary> Applies a MOVE_UPDATE message. </summary>
    public void ApplyMoveUpdate(MoveUpdateData moveUpdate, short playerId, GuidMapper mapper)
    {
        foreach (var b in moveUpdate.BerriesAmount)
        {
            if (mapper.GetOrAdd(b.PlayerId) == playerId)
            {
                Player.PlayerId = playerId;
                Player.OwnedBerries = b.Total;
                Player.SpentBerries = b.Spent;
                Player.GainedBerries = b.Gained;
            }
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == mapper.GetOrAdd(b.PlayerId))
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
                if (Poms[i].PomId == mapper.GetOrAdd(p.PomId))
                {
                    Poms[i] = SimPom.FromPom(p, mapper);
                    break;
                }
            }
        }
    }

    /// <summary> Applies a FIGHT_UPDATE message. </summary>
    public void ApplyFightUpdate(FightUpdateData fightUpdate, GuidMapper mapper)
    {
        foreach (var attack in fightUpdate.Attacks)
        {
            for (int i = PomCount - 1; i >= 0; i--)
            {
                if (Poms[i].X == attack.X && Poms[i].Y == attack.Y)
                {
                    if (Poms[i].OwnerId == mapper.GetOrAdd(attack.Attacker) || Poms[i].OwnerId == mapper.GetOrAdd(attack.Target))
                    {
                        if (!attack.Poms.Contains(mapper.GetGuid(Poms[i].PomId)))
                        {
                            RemovePomAt(i);
                        }
                    }
                }
            }
        }
    }

    /// <summary> Applies an END_MESSAGE. </summary>
    public void ApplyEndMessage(EndMessageData endMessage, GuidMapper mapper)
    {
        foreach (var p in endMessage.Poms)
        {
            RemovePom(mapper.GetOrAdd(p.PomId));
        }

        foreach (var t in endMessage.Territory)
        {
            if (TerritoryIndexMap.TryGetValue((t.X, t.Y), out int idx))
            {
                Territories[idx].OwnerId = t.OwnerId.HasValue
                    ? mapper.GetOrAdd(t.OwnerId.Value)
                    : (short)-1;
            }
            else
            {
                TerritoryIndexMap[(t.X, t.Y)] = TerritoryCount;
                if (TerritoryCount >= Territories.Length)
                    Array.Resize(ref Territories, Territories.Length == 0 ? 100 : Territories.Length * 2);

                Territories[TerritoryCount++] = SimTerritory.FromTerritory(t, mapper);
            }
        }

        // Mark players as disqualified instead of removing them
        foreach (var elim in endMessage.EliminatedPlayers)
        {
            short mappedElim = mapper.GetOrAdd(elim);
            if (Player.PlayerId == mappedElim)
            {
                Player.IsDisqualified = true;
            }
            else
            {
                for (int i = 0; i < EnemyCount; i++)
                {
                    if (Enemies[i].PlayerId == mappedElim)
                    {
                        Enemies[i].IsDisqualified = true;
                        break;
                    }
                }
            }
        }
    }

    private void RemovePom(short pomId)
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

        Player.PassedThisPhase = false;
        for (int i = 0; i < EnemyCount; i++)
            Enemies[i].PassedThisPhase = false;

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
                CurrentRound++;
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
            if (Territories[i].OwnerId != -1)
            {
                short ownerId = Territories[i].OwnerId;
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
            short ownerId = Poms[i].OwnerId;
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

            int hunger = Poms[i].Type switch
            {
                PomType.WATER => HungerWater,
                PomType.PLANT => HungerPlant,
                PomType.FIRE => HungerFire,
                _ => HungerWater,
            };
            if (
                TileTypeMap.TryGetValue((Poms[i].X, Poms[i].Y), out var pomTileType)
                && pomTileType == TileType.ARENA
            )
                hunger += ArenaExtraHunger;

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

        // Capture territories
        for (int p = 0; p < PomCount; p++)
        {
            int px = Poms[p].X;
            int py = Poms[p].Y;
            short pOwner = Poms[p].OwnerId;

            bool contested = false;
            int pomCountOnTile = 0;

            for (int p2 = 0; p2 < PomCount; p2++)
            {
                if (Poms[p2].X == px && Poms[p2].Y == py)
                {
                    if (Poms[p2].OwnerId != pOwner)
                    {
                        contested = true;
                        break;
                    }
                    pomCountOnTile++;
                }
            }

            if (!contested)
            {
                TileType type = TileType.NORMAL;
                if (TileTypeMap.TryGetValue((px, py), out var tt)) type = tt;

                int requiredPoms = 1;
                if (
                    config.Match.PomsToCaptureTile != null
                    && config.Match.PomsToCaptureTile.TryGetValue(type, out var req)
                )
                    requiredPoms = req;

                if (pomCountOnTile >= requiredPoms)
                {
                    bool found = false;
                    for (int t = 0; t < TerritoryCount; t++)
                    {
                        if (Territories[t].X == px && Territories[t].Y == py)
                        {
                            Territories[t].OwnerId = pOwner;
                            found = true;
                            break;
                        }
                    }

                    if (!found && TerritoryCount < Territories.Length)
                    {
                        Territories[TerritoryCount++] = new SimTerritory
                        {
                            X = px,
                            Y = py,
                            OwnerId = pOwner,
                            TileType = type
                        };
                    }
                }
            }
        }
    }
}

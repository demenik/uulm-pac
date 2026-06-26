using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies a GAMESTATE message. </summary>
    public void ApplyGameState(GameStateData gameState, short playerId, GuidMapper mapper)
    {
        EnemyCount = 0;
        Array.Fill(EnemyIndexMap, (byte)255);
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
                int idx = GetEnemyIndex(mapper.GetOrAdd(p.PlayerId));
                if (idx != -1)
                {
                    Enemies[idx].OwnedBerries = p.Berries;
                    found = true;
                }

                if (!found)
                {
                    if (EnemyCount >= Enemies.Length)
                        Array.Resize(ref Enemies, Enemies.Length == 0 ? 4 : Enemies.Length * 2);

                    AddEnemy(
                        new SimPlayer
                        {
                            PlayerId = mapper.GetOrAdd(p.PlayerId),
                            OwnedBerries = p.Berries,
                            IsDisqualified = false,
                        }
                    );
                }
            }
        }

        PomCount = 0;
        Array.Fill(PomIndexMap, (short)-1);
        foreach (var p in gameState.Poms)
        {
            if (PomCount >= Poms.Length)
                Array.Resize(ref Poms, Poms.Length == 0 ? 100 : Poms.Length * 2);

            AddPom(SimPom.FromPom(p, mapper));
        }

        for (int i = 0; i < TerritoryCount; i++)
            Territories[i].OwnerId = -1;

        foreach (var t in gameState.Territory)
        {
            if (TerritoryIndexMap.TryGetValue((t.X, t.Y), out int idx))
                Territories[idx] = SimTerritory.FromTerritory(t, mapper);
        }
    }
}

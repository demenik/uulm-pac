using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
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
            if (!foundMe)
                Player.IsDisqualified = true;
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
            if (!foundEnemy)
                Enemies[i].IsDisqualified = true;
        }
    }
}

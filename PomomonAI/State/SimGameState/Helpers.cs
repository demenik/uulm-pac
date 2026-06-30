namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Gets the index of the enemy in the Enemies array, or -1 if not found. </summary>
    public readonly int GetEnemyIndex(short playerId)
    {
        if (playerId >= 0 && playerId < 16)
        {
            byte idx = EnemyIndexMap[playerId];
            if (idx != 255)
                return idx;
        }

        for (int i = 0; i < EnemyCount; i++)
            if (Enemies[i].PlayerId == playerId)
                return i;

        return -1;
    }

    /// <summary> Gets the index of the pom in the Poms array, or -1 if not found. </summary>
    public readonly int GetPomIndex(short pomId)
    {
        if (pomId >= 0 && pomId < 4096)
        {
            short idx = PomIndexMap[pomId];
            if (idx != -1)
                return idx;
        }

        for (int i = 0; i < PomCount; i++)
            if (Poms[i].PomId == pomId)
                return i;

        return -1;
    }

    /// <summary> Gets the contiguous index for a player (0 for main player, 1..EnemyCount for enemies). Returns -1 if not found. </summary>
    public readonly int GetPlayerIndex(short playerId)
    {
        if (Player.PlayerId == playerId)
            return 0;

        int idx = GetEnemyIndex(playerId);
        if (idx != -1)
            return idx + 1;

        return -1;
    }

    /// <summary> Gets a read-only copy of a player or enemy by ID. Returns default if not found. </summary>
    public readonly SimPlayer GetPlayer(short playerId)
    {
        if (Player.PlayerId == playerId)
            return Player;

        int idx = GetEnemyIndex(playerId);
        if (idx != -1)
            return Enemies[idx];

        return default;
    }

    /// <summary> Gets a read-only copy of a Pom by ID. Returns default if not found. </summary>
    public readonly SimPom GetPom(short pomId)
    {
        int idx = GetPomIndex(pomId);
        if (idx != -1)
            return Poms[idx];

        return default;
    }

    /// <summary> Adds a Pom to the state and updates the index map. </summary>
    public void AddPom(SimPom pom)
    {
        Poms[PomCount] = pom;
        if (pom.PomId >= 0 && pom.PomId < 4096)
            PomIndexMap[pom.PomId] = (short)PomCount;
        PomCount++;
    }

    /// <summary> Adds an Enemy to the state and updates the index map. </summary>
    public void AddEnemy(SimPlayer enemy)
    {
        Enemies[EnemyCount] = enemy;
        if (enemy.PlayerId >= 0 && enemy.PlayerId < 16)
            EnemyIndexMap[enemy.PlayerId] = (byte)EnemyCount;
        EnemyCount++;
    }

    /// <summary> Removes a Pom from the state by its ID. </summary>
    public void RemovePom(short pomId)
    {
        int idx = GetPomIndex(pomId);
        if (idx != -1)
            RemovePomAt(idx);
    }

    /// <summary> Removes a Pom from the state by its index in the array. </summary>
    public void RemovePomAt(int index)
    {
        short removedId = Poms[index].PomId;
        if (removedId >= 0 && removedId < 4096)
            PomIndexMap[removedId] = -1;

        Poms[index] = Poms[PomCount - 1];
        if (index < PomCount - 1)
        {
            short movedId = Poms[index].PomId;
            if (movedId >= 0 && movedId < 4096)
                PomIndexMap[movedId] = (short)index;
        }
        PomCount--;
    }

    /// <summary> Calculates the axial hex distance between two coordinates. </summary>
    public static int HexDistance((int X, int Y) a, (int X, int Y) b) =>
        (Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) + Math.Abs(a.X + a.Y - b.X - b.Y)) / 2;
}

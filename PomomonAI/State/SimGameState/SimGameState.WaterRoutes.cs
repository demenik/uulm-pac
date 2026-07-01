using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Global static water route connectivity matrix configured at session join. </summary>
    public static HashSet<((int X, int Y), (int X, int Y))> WaterRouteMap = new();

    /// <summary> Global static water route ID map configured at session join. </summary>
    public static Dictionary<((int X, int Y), (int X, int Y)), int> WaterRouteIdMap = new();

    /// <summary> Checks if the water route is already paid this phase. </summary>
    public readonly bool IsWaterRoutePaid(short playerId, int routeId)
    {
        if (Player.PlayerId == playerId)
        {
            if (routeId < 64)
                return (Player.PaidWaterRoutes0 & (1UL << routeId)) != 0;
            return (Player.PaidWaterRoutes1 & (1UL << (routeId - 64))) != 0;
        }
        else
        {
            int idx = GetEnemyIndex(playerId);
            if (idx != -1)
            {
                if (routeId < 64)
                    return (Enemies[idx].PaidWaterRoutes0 & (1UL << routeId)) != 0;
                return (Enemies[idx].PaidWaterRoutes1 & (1UL << (routeId - 64))) != 0;
            }
            return true;
        }
    }

    /// <summary> Marks a water route as paid. </summary>
    public void MarkWaterRoutePaid(short playerId, int routeId)
    {
        if (Player.PlayerId == playerId)
        {
            if (routeId < 64)
                Player.PaidWaterRoutes0 |= (1UL << routeId);
            else
                Player.PaidWaterRoutes1 |= (1UL << (routeId - 64));
        }
        else
        {
            int idx = GetEnemyIndex(playerId);
            if (idx != -1)
            {
                if (routeId < 64)
                    Enemies[idx].PaidWaterRoutes0 |= (1UL << routeId);
                else
                    Enemies[idx].PaidWaterRoutes1 |= (1UL << (routeId - 64));
            }
        }
    }

    /// <summary>
    /// Initializes the static water route connectivity matrix.
    /// </summary>
    public static void InitializeWaterRoutes(List<List<Coordinate>>? waterRoutes)
    {
        WaterRouteMap.Clear();
        WaterRouteIdMap.Clear();
        if (waterRoutes != null)
        {
            int currentId = 0;
            foreach (var route in waterRoutes)
            {
                if (route.Count < 2) continue;
                int startX = route[0].X;
                int startY = route[0].Y;
                int endX = route[^1].X;
                int endY = route[^1].Y;

                WaterRouteMap.Add(((startX, startY), (endX, endY)));
                WaterRouteMap.Add(((endX, endY), (startX, startY)));

                WaterRouteIdMap[((startX, startY), (endX, endY))] = currentId++;
                WaterRouteIdMap[((endX, endY), (startX, startY))] = currentId++;
            }
        }
    }

    /// <summary>
    /// Clears the static water route map. Use only for testing.
    /// </summary>
    public static void ClearWaterRoutes()
    {
        WaterRouteMap.Clear();
        WaterRouteIdMap.Clear();
    }
}

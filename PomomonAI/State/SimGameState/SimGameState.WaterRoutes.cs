using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Global static water route connectivity matrix configured at session join. </summary>
    public static HashSet<((int X, int Y), (int X, int Y))> WaterRouteMap = new();

    /// <summary> Global static water route ID map configured at session join. </summary>
    public static Dictionary<((int X, int Y), (int X, int Y)), int> WaterRouteIdMap = new();

    /// <summary> Checks if the water route is already paid this phase. </summary>
    public readonly bool IsWaterRoutePaid(int routeId)
    {
        if (routeId < 64)
            return (PaidWaterRoutes0 & (1UL << routeId)) != 0;
        else if (routeId < 128)
            return (PaidWaterRoutes1 & (1UL << (routeId - 64))) != 0;
        return true;
    }

    /// <summary> Marks a water route as paid. </summary>
    public void MarkWaterRoutePaid(int routeId)
    {
        if (routeId < 64)
            PaidWaterRoutes0 |= (1UL << routeId);
        else if (routeId < 128)
            PaidWaterRoutes1 |= (1UL << (routeId - 64));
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

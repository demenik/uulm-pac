namespace PomomonServer.Models;

public class BoardConfig
{
    public List<StartingArea> StartingAreas { get; set; } = new();
}

public class StartingArea
{
    public string Name { get; set; } = string.Empty;
}

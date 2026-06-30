using System.Text.Json;
using PomomonAI.Configuration;

namespace PomomonAI.Tests.Configuration;

public class HeuristicWeightsProfileTests : IDisposable
{
    private readonly string _testDir;

    public HeuristicWeightsProfileTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDir))
            Directory.Delete(_testDir, true);
    }

    [Fact]
    public void LoadFromFolder_WhenFolderDoesNotExist_ReturnsDefaultProfiles()
    {
        var profile = HeuristicWeightsProfiles.LoadFromFolder("non_existent_folder");
        Assert.NotNull(profile);
        Assert.Equal(HeuristicWeights.Default.Arenas, profile.Balanced.Arenas);
        Assert.Equal(HeuristicWeights.Default.Arenas, profile.Advantage.Arenas);
        Assert.Equal(HeuristicWeights.Default.Arenas, profile.Comeback.Arenas);
    }

    [Fact]
    public void LoadFromFolder_WhenFolderExistsButNoFiles_ReturnsDefaultProfiles()
    {
        var profile = HeuristicWeightsProfiles.LoadFromFolder(_testDir);
        Assert.NotNull(profile);
        Assert.Equal(HeuristicWeights.Default.Arenas, profile.Balanced.Arenas);
    }

    [Fact]
    public void LoadFromFolder_WhenFilesExist_LoadsSpecificWeights()
    {
        var balanced = new HeuristicWeights { Arenas = 100.0, Poms = 50.0 };
        var advantage = new HeuristicWeights { Arenas = 200.0, Poms = 10.0 };
        var comeback = new HeuristicWeights
        {
            Arenas = 50.0,
            Poms = 100.0,
            Starvation = -5.0,
        };

        File.WriteAllText(
            Path.Combine(_testDir, "balanced.json"),
            JsonSerializer.Serialize(balanced)
        );
        File.WriteAllText(
            Path.Combine(_testDir, "advantage.json"),
            JsonSerializer.Serialize(advantage)
        );
        File.WriteAllText(
            Path.Combine(_testDir, "comeback.json"),
            JsonSerializer.Serialize(comeback)
        );

        var profile = HeuristicWeightsProfiles.LoadFromFolder(_testDir);

        Assert.NotNull(profile);
        Assert.Equal(100.0, profile.Balanced.Arenas);
        Assert.Equal(50.0, profile.Balanced.Poms);

        Assert.Equal(200.0, profile.Advantage.Arenas);
        Assert.Equal(10.0, profile.Advantage.Poms);

        Assert.Equal(50.0, profile.Comeback.Arenas);
        Assert.Equal(100.0, profile.Comeback.Poms);
        Assert.Equal(-5.0, profile.Comeback.Starvation);
    }
}

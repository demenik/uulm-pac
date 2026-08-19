using PomomonAI.Tools;

namespace PomomonAI.Tests.Tools;

public class BenchmarkRunnerTests
{
    [Fact]
    public async Task RunAsync_AllScenarios_DoesNotThrow()
    {
        var originalDir = Directory.GetCurrentDirectory();
        var tempDir = Path.Combine(Path.GetTempPath(), "PomomonAI_BenchTests_" + Guid.NewGuid());
        Directory.CreateDirectory(tempDir);
        Directory.SetCurrentDirectory(tempDir);

        try
        {
            await BenchmarkRunner.RunAsync("all");
            await BenchmarkRunner.RunAsync("invalid_scenario").ContinueWith(t => { });
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDir);
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }
}

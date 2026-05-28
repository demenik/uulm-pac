#if NET10_0_OR_GREATER
using PomomonShared.Tools;

namespace PomomonShared.Tests.Tools;

public class SchemaGeneratorTests
{
    [Fact]
    public void GenerateAll_WithCustomDirectory_CreatesSchemaFiles()
    {
        // Arrange
        var testDirName = $"TestSchemas_{Guid.NewGuid()}";
        var targetDirectory = Path.Combine(Directory.GetCurrentDirectory(), testDirName);

        try
        {
            // Act
            SchemaGenerator.GenerateAll(targetDirectory);

            // Assert
            Assert.True(Directory.Exists(targetDirectory));

            var expectedFiles = new[]
            {
                "board.schema.json",
                "game.schema.json",
                "message.schema.json",
            };
            foreach (var file in expectedFiles)
            {
                var filePath = Path.Combine(targetDirectory, file);
                Assert.True(File.Exists(filePath), $"File {file} should have been generated.");

                var content = File.ReadAllText(filePath);
                Assert.False(
                    string.IsNullOrWhiteSpace(content),
                    $"File {file} should not be empty."
                );
            }
        }
        finally
        {
            // Cleanup
            if (Directory.Exists(targetDirectory))
            {
                Directory.Delete(targetDirectory, true);
            }
        }
    }
}
#endif

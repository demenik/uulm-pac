using System;
using System.IO;
using System.Linq;
using Xunit;
using PomomonServer.Services;
using PomomonServer.Models;

namespace PomomonServer.Tests.Services.Config
{
    public class ConfigServiceFullTests : IDisposable
    {
        private readonly string _tempPath;

        public ConfigServiceFullTests()
        {
            _tempPath = Path.Combine(Path.GetTempPath(), "PomomonTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempPath);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempPath))
            {
                Directory.Delete(_tempPath, true);
            }
        }

        [Fact]
        public void LoadConfigs_Success_LoadsValidLobbyFolders()
        {
            // Arrange
            CreateLobbyFolder("lobby1", BoardConfig.Default.ToJson(), MatchConfig.Default.ToJson());
            CreateLobbyFolder("lobby2", BoardConfig.Default.ToJson(), MatchConfig.Default.ToJson());
            
            var service = new ConfigService();

            // Act
            service.LoadConfigs(_tempPath);

            // Assert
            var pairs = service.GetAllConfigPairs();
            Assert.Equal(2, pairs.Count);
            Assert.Contains(pairs, p => p.LobbyName == "lobby1");
            Assert.Contains(pairs, p => p.LobbyName == "lobby2");
        }

        [Fact]
        public void LoadConfigs_Throws_IfDirectoryMissing()
        {
            var service = new ConfigService();
            Assert.Throws<DirectoryNotFoundException>(() => service.LoadConfigs(Path.Combine(_tempPath, "missing")));
        }

        [Fact]
        public void LoadConfigs_Throws_IfNoLobbyFoldersFound()
        {
            var service = new ConfigService();
            Assert.Throws<DirectoryNotFoundException>(() => service.LoadConfigs(_tempPath));
        }

        [Fact]
        public void LoadConfigs_Skips_InvalidFolders()
        {
            // Arrange
            CreateLobbyFolder("lobby1", BoardConfig.Default.ToJson(), MatchConfig.Default.ToJson());
            Directory.CreateDirectory(Path.Combine(_tempPath, "lobby_empty"));
            Directory.CreateDirectory(Path.Combine(_tempPath, "not_a_lobby"));
            
            var service = new ConfigService();

            // Act
            service.LoadConfigs(_tempPath);

            // Assert
            Assert.Single(service.GetAllConfigPairs());
        }

        [Fact]
        public void LoadConfigs_Throws_IfNoValidConfigsAtAll()
        {
            // Arrange
            Directory.CreateDirectory(Path.Combine(_tempPath, "lobby1")); // Missing files
            
            var service = new ConfigService();

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => service.LoadConfigs(_tempPath));
        }

        [Fact]
        public void GetRandomConfigPair_ReturnsPair_WhenLoaded()
        {
            // Arrange
            var service = new ConfigService();
            service.LoadConfigPairFromJson("test", BoardConfig.Default.ToJson(), MatchConfig.Default.ToJson());

            // Act
            var pair = service.GetRandomConfigPair();

            // Assert
            Assert.NotNull(pair);
            Assert.Equal("test", pair.LobbyName);
        }

        [Fact]
        public void GetRandomConfigPair_Throws_WhenEmpty()
        {
            var service = new ConfigService();
            Assert.Throws<InvalidOperationException>(() => service.GetRandomConfigPair());
        }

        [Fact]
        public void ClearConfigs_Works()
        {
            // Arrange
            var service = new ConfigService();
            service.LoadConfigPairFromJson("test", BoardConfig.Default.ToJson(), MatchConfig.Default.ToJson());
            Assert.Single(service.GetAllConfigPairs());

            // Act
            service.ClearConfigs();

            // Assert
            Assert.Empty(service.GetAllConfigPairs());
        }

        private void CreateLobbyFolder(string name, string boardJson, string matchJson)
        {
            var dir = Path.Combine(_tempPath, name);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "board.json"), boardJson);
            File.WriteAllText(Path.Combine(dir, "game.json"), matchJson);
        }
    }
}

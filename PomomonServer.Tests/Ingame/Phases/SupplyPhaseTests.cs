using Moq;
using PomomonServer.Ingame;
using PomomonServer.Ingame.States;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Tests.Ingame.Phases
{
    public class SupplyPhaseTests
    {
        private readonly Mock<Session> _mockSession;
        private readonly IngameClass _ingame;
        private readonly SupplyPhase _phase;
        private readonly Guid _sessionId = Guid.NewGuid();

        public SupplyPhaseTests()
        {
            var matchConfig = MatchConfig.Default;
            var boardConfig = new BoardConfig
            {
                Tiles = new List<Tile>(),
                WaterRoutes = new List<List<Coordinate>>(),
            };
            _mockSession = new Mock<Session>(_sessionId, matchConfig, boardConfig, 5);
            _ingame = new IngameClass(_mockSession.Object);
            _phase = new SupplyPhase(_ingame, _mockSession.Object);
        }

        private IngamePlayer CreateTestPlayer(Guid playerId, string name, int berries)
        {
            var client = Helpers.CreateTestConnectedClient(playerId, _sessionId, name);
            return new IngamePlayer(client) { Berries = berries };
        }

        [Fact]
        public void FeedPlayerPoms_CorrectlyDeductsBerriesAndSetsFedStatus()
        {
            // Arrange
            var playerId = Guid.NewGuid();
            var player = CreateTestPlayer(playerId, "Player1", 10);

            // Set up a territory with Poms
            var pomId = Guid.NewGuid();
            var pom = new Pom
            {
                PomId = pomId,
                OwnerId = playerId,
                Type = PomType.FIRE,
                X = 0,
                Y = 0,
            };
            _ingame.Board.AddPom(pom);

            // Poms are Fed=true by default when added, ResetHunger will set it to false
            // But we are testing FeedPlayerPoms directly, so we manually set it to false
            pom.Fed = false;

            var tileTypes = new Dictionary<(int X, int Y), TileType>();

            // Act
            var method = typeof(SupplyPhase).GetMethod(
                "FeedPlayerPoms",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
            method!.Invoke(_phase, new object[] { player, tileTypes });

            // Assert
            // Fire Pom hunger is 3 in Default MatchConfig
            Assert.Equal(7, player.Berries);
            Assert.True(pom.Fed);
        }

        [Fact]
        public void FeedPlayerPoms_StopsWhenBerriesDepleted()
        {
            // Arrange
            var playerId = Guid.NewGuid();
            var player = CreateTestPlayer(playerId, "Player1", 5); // Not enough for 2 Fire Poms (3 each)

            var p1 = new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = playerId,
                Type = PomType.FIRE,
                X = 0,
                Y = 0,
            };
            var p2 = new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = playerId,
                Type = PomType.FIRE,
                X = 0,
                Y = 0,
            };
            _ingame.Board.AddPom(p1);
            _ingame.Board.AddPom(p2);
            p1.Fed = false;
            p2.Fed = false;

            var tileTypes = new Dictionary<(int X, int Y), TileType>();

            // Act
            var method = typeof(SupplyPhase).GetMethod(
                "FeedPlayerPoms",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
            method!.Invoke(_phase, new object[] { player, tileTypes });

            // Assert
            Assert.Equal(2, player.Berries); // 5 - 3 = 2
            Assert.Equal(1, _ingame.Poms.Count(p => p.Fed));
            Assert.Equal(1, _ingame.Poms.Count(p => !p.Fed));
        }

        [Fact]
        public void FeedPlayerPoms_AppliesArenaExtraHunger()
        {
            // Arrange
            var playerId = Guid.NewGuid();
            var player = CreateTestPlayer(playerId, "Player1", 10);

            var pom = new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = playerId,
                Type = PomType.FIRE,
                X = 1,
                Y = 1,
            };
            _ingame.Board.AddPom(pom);
            pom.Fed = false;

            var tileTypes = new Dictionary<(int X, int Y), TileType> { { (1, 1), TileType.ARENA } };

            // Act
            var method = typeof(SupplyPhase).GetMethod(
                "FeedPlayerPoms",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
            method!.Invoke(_phase, new object[] { player, tileTypes });

            // Assert
            // Fire (3) + Arena Penalty (1) = 4
            Assert.Equal(6, player.Berries);
            Assert.True(pom.Fed);
        }

        [Fact]
        public void ResetHunger_ClearsFedStatusForAllPoms()
        {
            // Arrange
            var pom = new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = Guid.NewGuid(),
                Type = PomType.WATER,
                X = 0,
                Y = 0,
            };
            _ingame.Board.AddPom(pom);
            pom.Fed = true;

            // Act
            var method = typeof(SupplyPhase).GetMethod(
                "ResetHunger",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
            method!.Invoke(_phase, null);

            // Assert
            Assert.False(pom.Fed);
        }

        [Fact]
        public void AddPom_SetsIsNewThisRoundToTrue_AndFedToFalse()
        {
            var pom = new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = Guid.NewGuid(),
                Type = PomType.WATER,
                X = 0,
                Y = 0,
            };

            // Act
            _ingame.Board.AddPom(pom);

            // Assert
            Assert.False(pom.Fed);
            Assert.True(pom.IsNewThisRound);
        }

        [Fact]
        public void CalculateIncome_BasedOnTiles()
        {
            // Arrange
            var playerId = Guid.NewGuid();
            var player = CreateTestPlayer(playerId, "Player1", 0);

            var playerId2 = Guid.NewGuid();
            var player2 = CreateTestPlayer(playerId2, "Player2", 0);

            var tileTypes = new Dictionary<(int X, int Y), TileType>
            {
                { (0, 0), TileType.NORMAL },
                { (1, 0), TileType.BERRYFARM },
                { (0, 1), TileType.ARENA },
                { (1, 1), TileType.BERRYFARM },
            };

            _ingame.Board.Territories[(0, 0)] = new TerritoryState { OwnerPlayerId = playerId };
            _ingame.Board.Territories[(1, 0)] = new TerritoryState { OwnerPlayerId = playerId };
            _ingame.Board.Territories[(0, 1)] = new TerritoryState { OwnerPlayerId = playerId };
            _ingame.Board.Territories[(1, 1)] = new TerritoryState { OwnerPlayerId = playerId2 };

            // Act
            var method = typeof(SupplyPhase).GetMethod(
                "CalculateIncome",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
            );
            var playerIncome = (int)method!.Invoke(_phase, [player, tileTypes])!;
            int player2Income = (int)method!.Invoke(_phase, [player2, tileTypes])!;

            // Assert
            Assert.Equal(9, playerIncome);

            Assert.Equal(5, player2Income);
        }
    }
}

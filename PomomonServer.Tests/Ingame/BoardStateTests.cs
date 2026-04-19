using Xunit;
using PomomonServer.Ingame;
using PomomonServer.Models;
using PomomonServer.Network;
using Moq;
using System.Net.WebSockets;

namespace PomomonServer.Tests.Ingame
{
    public class BoardStateTests
    {
        private readonly Mock<Session> _mockSession;
        private readonly IngameClass _ingame;

        public BoardStateTests()
        {
            var matchConfig = MatchConfig.Default;
            var boardConfig = BoardConfig.Default;
            _mockSession = new Mock<Session>(Guid.NewGuid(), matchConfig, boardConfig, 5);
            _ingame = new IngameClass(_mockSession.Object);
        }

        [Fact]
        public void Initialize_BuildsDictionaryFromPomList()
        {
            // Arrange
            var player1 = Guid.NewGuid();
            var player2 = Guid.NewGuid();
            _ingame.Poms.Add(new Pom { PomId = Guid.NewGuid(), OwnerId = player1, X = 1, Y = 1, Type = PomType.FIRE });
            _ingame.Poms.Add(new Pom { PomId = Guid.NewGuid(), OwnerId = player1, X = 1, Y = 1, Type = PomType.FIRE });
            _ingame.Poms.Add(new Pom { PomId = Guid.NewGuid(), OwnerId = player2, X = 1, Y = 1, Type = PomType.FIRE });
            _ingame.Poms.Add(new Pom { PomId = Guid.NewGuid(), OwnerId = player2, X = 2, Y = 2, Type = PomType.FIRE });

            // Act
            var boardState = new BoardState(_ingame);

            // Assert
            Assert.Equal(2, boardState.GetTeamSize(1, 1, player1));
            Assert.Equal(1, boardState.GetTeamSize(1, 1, player2));
            Assert.Equal(1, boardState.GetTeamSize(2, 2, player2));
            Assert.Equal(0, boardState.GetTeamSize(2, 2, player1));
        }

        [Fact]
        public void AddPom_IncrementsTeamSizeCorrectly()
        {
            // Arrange
            var boardState = new BoardState(_ingame);
            var player1 = Guid.NewGuid();
            var pom = new Pom { PomId = Guid.NewGuid(), OwnerId = player1, X = 5, Y = 5, Type = PomType.WATER };

            // Act
            boardState.AddPom(pom);

            // Assert
            Assert.Equal(1, boardState.GetTeamSize(5, 5, player1));
            Assert.Equal(1, boardState.GetTeamByType(5, 5, player1, PomType.WATER));
        }

        [Fact]
        public void RemovePom_DecrementsAndCleansUp()
        {
            // Arrange
            var player1 = Guid.NewGuid();
            var pom = new Pom { PomId = Guid.NewGuid(), OwnerId = player1, X = 3, Y = 3, Type = PomType.PLANT };
            _ingame.Poms.Add(pom);
            var boardState = new BoardState(_ingame);

            // Act & Assert (Part 1: Initial)
            Assert.Equal(1, boardState.GetTeamSize(3, 3, player1));

            // Act (Part 2: Remove)
            boardState.RemovePom(pom);

            // Assert (Part 2: Result)
            Assert.Equal(0, boardState.GetTeamSize(3, 3, player1));

            // Reflection to check if dictionary entry is actually removed (Memory Management)
            var field = typeof(BoardState).GetField("_territories", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var territories = (System.Collections.IDictionary?)field?.GetValue(boardState);
            Assert.NotNull(territories);
            Assert.Empty(territories);
        }

        [Fact]
        public void MovePom_TransfersCountBetweenCoordinates()
        {
            // Arrange
            var player1 = Guid.NewGuid();
            var pom = new Pom { PomId = Guid.NewGuid(), OwnerId = player1, X = 1, Y = 1, Type = PomType.FIRE };
            _ingame.Poms.Add(pom);
            var boardState = new BoardState(_ingame);

            // Act
            boardState.MovePom(pom, 1, 1, 2, 2);

            // Assert
            Assert.Equal(0, boardState.GetTeamSize(1, 1, player1));
            Assert.Equal(1, boardState.GetTeamSize(2, 2, player1));
            Assert.Equal(1, boardState.GetTeamByType(2, 2, player1, PomType.FIRE));
        }

        [Fact]
        public void GetTeamByType_ReturnsCorrectValues()
        {
            // Arrange
            var boardState = new BoardState(_ingame);
            var player1 = Guid.NewGuid();
            boardState.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = player1, X = 1, Y = 1, Type = PomType.FIRE });
            boardState.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = player1, X = 1, Y = 1, Type = PomType.FIRE });
            boardState.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = player1, X = 1, Y = 1, Type = PomType.WATER });

            // Act & Assert
            Assert.Equal(2, boardState.GetTeamByType(1, 1, player1, PomType.FIRE));
            Assert.Equal(1, boardState.GetTeamByType(1, 1, player1, PomType.WATER));
            Assert.Equal(0, boardState.GetTeamByType(1, 1, player1, PomType.PLANT));
            Assert.Equal(3, boardState.GetTeamSize(1, 1, player1));
        }

        [Fact]
        public void GetTeamSize_ReturnsZeroForUnknownPlayerOrTerritory()
        {
            // Arrange
            var boardState = new BoardState(_ingame);

            // Act & Assert
            Assert.Equal(0, boardState.GetTeamSize(99, 99, Guid.NewGuid()));
        }
    }
}

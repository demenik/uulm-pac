using PomomonServer.Ingame.States;
using PomomonServer.Models;

namespace PomomonServer.Tests.Ingame.States
{
    public class BoardStateTests
    {
        public BoardStateTests() { }

        [Fact]
        public void Constructor_BuildsDictionaryFromInitialPoms()
        {
            // Arrange
            var player1 = Guid.NewGuid();
            var player2 = Guid.NewGuid();
            var poms = new List<Pom>
            {
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                },
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                },
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player2,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                },
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player2,
                    X = 2,
                    Y = 2,
                    Type = PomType.FIRE,
                },
            };

            // Act
            var boardState = new BoardState(poms);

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
            var boardState = new BoardState();
            var player1 = Guid.NewGuid();
            var pom = new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = player1,
                X = 5,
                Y = 5,
                Type = PomType.WATER,
            };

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
            var boardState = new BoardState();
            var player1 = Guid.NewGuid();
            var pom = new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = player1,
                X = 3,
                Y = 3,
                Type = PomType.PLANT,
            };
            boardState.AddPom(pom);

            // Act & Assert (Part 1: Initial)
            Assert.Equal(1, boardState.GetTeamSize(3, 3, player1));

            // Act (Part 2: Remove)
            boardState.RemovePom(pom);

            // Assert (Part 2: Result)
            Assert.Equal(0, boardState.GetTeamSize(3, 3, player1));

            // Check if dictionary entry is actually removed (Memory Management)
            Assert.Empty(boardState.Territories);
        }

        [Fact]
        public void MovePom_TransfersCountBetweenCoordinates()
        {
            // Arrange
            var boardState = new BoardState();
            var player1 = Guid.NewGuid();
            var pom = new Pom
            {
                PomId = Guid.NewGuid(),
                OwnerId = player1,
                X = 1,
                Y = 1,
                Type = PomType.FIRE,
            };
            boardState.AddPom(pom);

            // Act
            boardState.MovePom(pom, 1, 1, 2, 2);

            // Assert
            Assert.Equal(0, boardState.GetTeamSize(1, 1, player1));
            Assert.Equal(1, boardState.GetTeamSize(2, 2, player1));
            Assert.Equal(1, boardState.GetTeamByType(2, 2, player1, PomType.FIRE));
            Assert.Equal(2, pom.X);
            Assert.Equal(2, pom.Y);
        }

        [Fact]
        public void GetTeamByType_ReturnsCorrectValues()
        {
            // Arrange
            var boardState = new BoardState();
            var player1 = Guid.NewGuid();
            boardState.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );
            boardState.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1,
                    X = 1,
                    Y = 1,
                    Type = PomType.FIRE,
                }
            );
            boardState.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1,
                    X = 1,
                    Y = 1,
                    Type = PomType.WATER,
                }
            );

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
            var boardState = new BoardState();

            // Act & Assert
            Assert.Equal(0, boardState.GetTeamSize(99, 99, Guid.NewGuid()));
        }

        [Fact]
        public void GetTotalPomCount_ReturnsSumOfAllTeams()
        {
            // Arrange
            var boardState = new BoardState();
            var player1 = Guid.NewGuid();
            var player2 = Guid.NewGuid();

            boardState.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = player1, X = 1, Y = 1, Type = PomType.FIRE });
            boardState.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = player1, X = 2, Y = 2, Type = PomType.WATER });
            boardState.AddPom(new Pom { PomId = Guid.NewGuid(), OwnerId = player2, X = 1, Y = 1, Type = PomType.PLANT });

            // Act & Assert
            Assert.Equal(2, boardState.GetTotalPomCount(player1));
            Assert.Equal(1, boardState.GetTotalPomCount(player2));
            Assert.Equal(0, boardState.GetTotalPomCount(Guid.NewGuid()));
        }
    }
}

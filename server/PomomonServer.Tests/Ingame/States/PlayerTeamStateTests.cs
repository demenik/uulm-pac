using PomomonServer.Ingame.States;
using PomomonShared.Models;

namespace PomomonServer.Tests.Ingame.States
{
    public class PlayerTeamStateTests
    {
        [Fact]
        public void AddPom_IncrementsTypeCountAndTotal()
        {
            // Arrange
            var state = new PlayerTeamState();
            var player1 = Guid.NewGuid();

            // Act
            state.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1,
                    X = 0,
                    Y = 0,
                    Type = PomType.FIRE,
                }
            );
            state.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1,
                    X = 0,
                    Y = 0,
                    Type = PomType.FIRE,
                }
            );
            state.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = player1,
                    X = 0,
                    Y = 0,
                    Type = PomType.WATER,
                }
            );

            // Assert
            Assert.Equal(2, state.GetCountByType(PomType.FIRE));
            Assert.Equal(1, state.GetCountByType(PomType.WATER));
            Assert.Equal(3, state.TotalCount);
        }

        [Fact]
        public void RemovePom_DecrementsCountAndRemovesTypeAtZero()
        {
            // Arrange
            var state = new PlayerTeamState();
            var pomId = Guid.NewGuid();
            state.AddPom(
                new Pom
                {
                    PomId = pomId,
                    OwnerId = Guid.NewGuid(),
                    X = 0,
                    Y = 0,
                    Type = PomType.PLANT,
                }
            );

            // Act
            bool removed = state.RemovePom(pomId);

            // Assert
            Assert.True(removed);
            Assert.Equal(0, state.GetCountByType(PomType.PLANT));
            Assert.Empty(state.Poms);
            Assert.Equal(0, state.TotalCount);
        }

        [Fact]
        public void RemovePom_ReturnsFalseIfPomDoesNotExist()
        {
            // Arrange
            var state = new PlayerTeamState();

            // Act
            bool removed = state.RemovePom(Guid.NewGuid());

            // Assert
            Assert.False(removed);
        }

        [Fact]
        public void TotalCount_CalculatesCorrectSum()
        {
            // Arrange
            var state = new PlayerTeamState();
            var ownerId = Guid.NewGuid();
            state.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = ownerId,
                    X = 0,
                    Y = 0,
                    Type = PomType.FIRE,
                }
            );
            state.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = ownerId,
                    X = 0,
                    Y = 0,
                    Type = PomType.WATER,
                }
            );
            state.AddPom(
                new Pom
                {
                    PomId = Guid.NewGuid(),
                    OwnerId = ownerId,
                    X = 0,
                    Y = 0,
                    Type = PomType.PLANT,
                }
            );

            // Assert
            Assert.Equal(3, state.TotalCount);
        }
    }
}

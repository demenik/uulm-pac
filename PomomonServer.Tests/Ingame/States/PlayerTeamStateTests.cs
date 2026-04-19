using Xunit;
using PomomonServer.Ingame;
using PomomonServer.Models;

namespace PomomonServer.Tests.Ingame
{
    public class PlayerTeamStateTests
    {
        [Fact]
        public void AddPom_IncrementsTypeCountAndTotal()
        {
            // Arrange
            var state = new PlayerTeamState();

            // Act
            state.AddPom(PomType.FIRE);
            state.AddPom(PomType.FIRE);
            state.AddPom(PomType.WATER);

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
            state.AddPom(PomType.PLANT);

            // Act
            bool removed = state.RemovePom(PomType.PLANT);

            // Assert
            Assert.True(removed);
            Assert.Equal(0, state.GetCountByType(PomType.PLANT));
            Assert.Empty(state.TypeCounts);
            Assert.Equal(0, state.TotalCount);
        }

        [Fact]
        public void RemovePom_ReturnsFalseIfTypeDoesNotExist()
        {
            // Arrange
            var state = new PlayerTeamState();

            // Act
            bool removed = state.RemovePom(PomType.FIRE);

            // Assert
            Assert.False(removed);
        }

        [Fact]
        public void TotalCount_CalculatesCorrectSum()
        {
            // Arrange
            var state = new PlayerTeamState();
            state.AddPom(PomType.FIRE);
            state.AddPom(PomType.WATER);
            state.AddPom(PomType.PLANT);

            // Assert
            Assert.Equal(3, state.TotalCount);
        }
    }
}

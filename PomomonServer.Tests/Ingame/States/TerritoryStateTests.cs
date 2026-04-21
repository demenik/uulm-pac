using Xunit;
using PomomonServer.Ingame.States;

namespace PomomonServer.Tests.Ingame.States
{
    public class TerritoryStateTests
    {
        [Fact]
        public void GetOrCreateTeam_CreatesNewIfMissing()
        {
            // Arrange
            var territory = new TerritoryState();
            var playerId = Guid.NewGuid();

            // Act
            var team = territory.GetOrCreateTeam(playerId);

            // Assert
            Assert.NotNull(team);
            Assert.Single(territory.Teams);
            Assert.Same(team, territory.Teams[playerId]);
        }

        [Fact]
        public void GetOrCreateTeam_ReturnsExistingIfPresent()
        {
            // Arrange
            var territory = new TerritoryState();
            var playerId = Guid.NewGuid();
            var firstTeam = territory.GetOrCreateTeam(playerId);

            // Act
            var secondTeam = territory.GetOrCreateTeam(playerId);

            // Assert
            Assert.Same(firstTeam, secondTeam);
            Assert.Single(territory.Teams);
        }

        [Fact]
        public void RemoveTeam_RemovesEntryCorrectly()
        {
            // Arrange
            var territory = new TerritoryState();
            var playerId = Guid.NewGuid();
            territory.GetOrCreateTeam(playerId);

            // Act
            territory.RemoveTeam(playerId);

            // Assert
            Assert.Empty(territory.Teams);
        }

        [Fact]
        public void SupportsMultiplePlayers()
        {
            // Arrange
            var territory = new TerritoryState();
            var p1 = Guid.NewGuid();
            var p2 = Guid.NewGuid();

            // Act
            territory.GetOrCreateTeam(p1);
            territory.GetOrCreateTeam(p2);

            // Assert
            Assert.Equal(2, territory.Teams.Count);
        }
    }
}

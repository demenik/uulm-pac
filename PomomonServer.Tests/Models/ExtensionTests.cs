using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using PomomonServer.Models;

namespace PomomonServer.Tests.Models
{
    public class ExtensionTests
    {
        [Fact]
        public void ErrorCodeExtensions_DefaultReason_ShouldReturnReasonsForAllCodes()
        {
            // Arrange
            var errorCodes = Enum.GetValues<ErrorCode>();

            // Act & Assert
            foreach (var code in errorCodes)
            {
                var reason = code.DefaultReason();
                Assert.False(string.IsNullOrWhiteSpace(reason), $"Reason for {code} should not be empty.");
                Assert.NotEqual("An unknown error occurred.", reason);
            }
        }

        [Fact]
        public void ErrorCodeExtensions_DefaultReason_ShouldReturnUnknownForInvalidCode()
        {
            // Arrange
            var invalidCode = (ErrorCode)9999;

            // Act
            var reason = invalidCode.DefaultReason();

            // Assert
            Assert.Equal("An unknown error occurred.", reason);
        }

        [Theory]
        [InlineData(TerrainType.SAVANNA, PomType.FIRE, 1.25f)] // Assuming Unique is 1.25f in test config
        [InlineData(TerrainType.SAVANNA, PomType.WATER, 1.0f)]
        [InlineData(TerrainType.GLACIER, PomType.WATER, 1.25f)]
        [InlineData(TerrainType.GLACIER, PomType.PLANT, 1.0f)]
        [InlineData(TerrainType.FOREST, PomType.PLANT, 1.25f)]
        [InlineData(TerrainType.FOREST, PomType.FIRE, 1.0f)]
        [InlineData(TerrainType.CANYON, PomType.FIRE, 1.1f)] // Assuming Shared is 1.1f
        [InlineData(TerrainType.CANYON, PomType.WATER, 1.1f)]
        [InlineData(TerrainType.CANYON, PomType.PLANT, 1.0f)]
        [InlineData(TerrainType.VOLCANICSOIL, PomType.FIRE, 1.1f)]
        [InlineData(TerrainType.VOLCANICSOIL, PomType.PLANT, 1.1f)]
        [InlineData(TerrainType.VOLCANICSOIL, PomType.WATER, 1.0f)]
        [InlineData(TerrainType.SWAMP, PomType.WATER, 1.1f)]
        [InlineData(TerrainType.SWAMP, PomType.PLANT, 1.1f)]
        [InlineData(TerrainType.SWAMP, PomType.FIRE, 1.0f)]
        public void MatchConfigExtensions_GetTerrainModifier_ShouldReturnCorrectModifiers(TerrainType terrain, PomType pomType, float expectedModifier)
        {
            // Arrange
            var config = MatchConfig.Default;
            config.Battles.CalculationConstants.Terrain = new TerrainModifiers
            {
                Unique = 1.25f,
                Shared = 1.1f
            };

            // Act
            var actualModifier = config.GetTerrainModifier(terrain, pomType);

            // Assert
            Assert.Equal(expectedModifier, actualModifier);
        }
    }
}

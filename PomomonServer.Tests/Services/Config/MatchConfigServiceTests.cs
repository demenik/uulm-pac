using System.Text.Json;
using PomomonServer.Services;

namespace PomomonServer.Tests
{
    public class MatchConfigValidatorTests
    {
        private string GetValidConfigJson()
        {
            return @"
            {
            	""match"": {
            		""maxRounds"": 30,
                    ""maxStrikes"": 3,
            		""pomsToCaptureTile"": {
            	        ""NORMAL"": 5,
            		    ""BERRYFARM"": 7,
            		    ""ARENA"": 7
            	    },
            	    ""pomFleeChance"": 0.25,
            		""maxPoms"": {
            			""NORMAL"": 6,
            			""BERRYFARM"": 8,
            			""ARENA"": 8
            		},
            		""arenaExtraHunger"": 2
            	},
            	""durations"": {
            		""lobby"": 30000,
            		""supply"": 60000,
                    ""supplyAnimation"": 20000,
            		""place"": 90000,
                    ""placeAnimation"": 30000,
            		""move"": 60000,
                    ""moveAnimation"": 20000,
            		""fighting"": 60000,
                    ""fightingAnimation"": 20000,
            		""end"": 60000,
                    ""endAnimation"": 20000
            	},
            	""economy"": {
            		""start"": {
            		    ""berries"": 50,
            		    ""poms"": {
            			    ""WATER"": 2,
            			    ""PLANT"": 2,
            			    ""FIRE"": 2
            		    }
            		},
            		""income"": {
            		    ""tile"": 10,
            			""farmBonus"": 5
            		},
            		""cost"": {
            			""waterRoutes"": 5
            		}
            	},
            	""poms"": {
            		""WATER"": {
            			""cost"": 2,
            			""hunger"": 1,
            			""energy"": 4,
            			""strength"": 5
            		},
            		""PLANT"": {
            			""cost"": 3,
            			""hunger"": 2,
            			""energy"": 5,
            			""strength"": 6
            		},
            		""FIRE"": {
            			""cost"": 4,
            			""hunger"": 3,
            			""energy"": 6,
            			""strength"": 7
            		}
            	},
            	""battles"": {
            		""calculationConstants"": {
            			""efficiency"": {
            				""advantage"": 1.25,
            				""disadvantage"": 0.85
            			},
            			""terrain"": {
            				""unique"": 1.3,
            				""shared"": 1.15
            			},
            			""defenderBonus"": 1.1,
            			""dominanceFactor"": 0.7,
            			""winnerFactor"": 0.6,
            			""loserFactor"": 0.75,
            			""battleIntensity"": 0.9
            		}
            	}
            }";
        }

        // ==========================================
        // 1. VALID CONFIG
        // ==========================================

        [Fact]
        public void ParseAndValidate_ValidConfig_LoadsSuccessfully()
        {
            // Arrange
            string validJson = GetValidConfigJson();

            // Act
            var exception = Record.Exception(() =>
                MatchConfigValidator.ParseAndValidate(validJson)
            );

            // Assert
            Assert.Null(exception);

            var config = MatchConfigValidator.ParseAndValidate(validJson);
            Assert.NotNull(config);

            Assert.Equal(30, config.Match.MaxRounds);
            Assert.Equal(30000, config.Durations.Lobby);
        }

        // ==========================================
        // 2. BASE CONFIG & STRUCTURAL TESTS
        // ==========================================

        [Fact]
        public void ParseAndValidate_EmptyJson_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<JsonException>(() => MatchConfigValidator.ParseAndValidate(""));
        }

        [Fact]
        public void ParseAndValidate_MissingSection_ThrowsJsonException()
        {
            // Arrange - Create a valid JSON but remove the entirely "battles" section
            string jsonMissingSection = GetValidConfigJson()
                .Replace(@"""battles"": {", @"""missing_battles"": {");

            // Act & Assert
            var ex = Assert.Throws<JsonException>(() =>
                MatchConfigValidator.ParseAndValidate(jsonMissingSection)
            );
            Assert.Contains("missing required properties including: 'battles'", ex.Message);
        }

        // ==========================================
        // 3. MATCH SETTINGS VALIDATION TESTS
        // ==========================================

        [Theory]
        [InlineData(@"""maxRounds"": 30", @"""maxRounds"": 0")]
        [InlineData(@"""maxRounds"": 30", @"""maxRounds"": -5")]
        public void ParseAndValidate_InvalidMaxRounds_ThrowsInvalidDataException(
            string original,
            string replacement
        )
        {
            string invalidJson = GetValidConfigJson().Replace(original, replacement);
            var ex = Assert.Throws<InvalidDataException>(() =>
                MatchConfigValidator.ParseAndValidate(invalidJson)
            );
            Assert.Contains("MaxRounds needs to be greater than 0", ex.Message);
        }

        [Theory]
        [InlineData(@"""pomFleeChance"": 0.25", @"""pomFleeChance"": -0.1")]
        [InlineData(@"""pomFleeChance"": 0.25", @"""pomFleeChance"": 1.5")]
        public void ParseAndValidate_InvalidFleeChance_ThrowsInvalidDataException(
            string original,
            string replacement
        )
        {
            string invalidJson = GetValidConfigJson().Replace(original, replacement);
            var ex = Assert.Throws<InvalidDataException>(() =>
                MatchConfigValidator.ParseAndValidate(invalidJson)
            );
            Assert.Contains("PomFleeChance must be between 0 and 1", ex.Message);
        }

        [Fact]
        public void ParseAndValidate_InvalidPomsToCaptureTile_ThrowsInvalidDataException()
        {
            string invalidJson = GetValidConfigJson().Replace(@"""NORMAL"": 5", @"""NORMAL"": 0");
            var ex = Assert.Throws<InvalidDataException>(() =>
                MatchConfigValidator.ParseAndValidate(invalidJson)
            );
            Assert.Contains("PomsToCaptureTile", ex.Message);
        }

        // ==========================================
        // 4. DURATIONS VALIDATION TESTS
        // ==========================================

        [Fact]
        public void ParseAndValidate_PhaseDurationZeroOrLess_ThrowsInvalidDataException()
        {
            string invalidJson = GetValidConfigJson()
                .Replace(@"""supply"": 60000", @"""supply"": 0");
            var ex = Assert.Throws<InvalidDataException>(() =>
                MatchConfigValidator.ParseAndValidate(invalidJson)
            );
            Assert.Contains("Duration for 'supply' must be > 0", ex.Message);
        }

        [Fact]
        public void ParseAndValidate_AnimationDurationZeroOrLess_ThrowsInvalidDataException()
        {
            string invalidJson = GetValidConfigJson()
                .Replace(@"""placeAnimation"": 30000", @"""placeAnimation"": -100");
            var ex = Assert.Throws<InvalidDataException>(() =>
                MatchConfigValidator.ParseAndValidate(invalidJson)
            );
            Assert.Contains("Animation for 'place' must be > 0", ex.Message);
        }

        [Fact]
        public void ParseAndValidate_AnimationLongerThanPhase_ThrowsInvalidDataException()
        {
            // Arrange - Phase is 60000, Animation is set to 70000 (which is invalid)
            string invalidJson = GetValidConfigJson()
                .Replace(@"""fightingAnimation"": 20000", @"""fightingAnimation"": 70000");
            var ex = Assert.Throws<InvalidDataException>(() =>
                MatchConfigValidator.ParseAndValidate(invalidJson)
            );
            Assert.Contains(
                "Animation for 'fighting' must be smaller than phase duration",
                ex.Message
            );
        }

        // ==========================================
        // 5. POMS VALIDATION TESTS
        // ==========================================

        [Theory]
        [InlineData(@"""cost"": 2", @"""cost"": 0", "Cost")]
        [InlineData(@"""hunger"": 1", @"""hunger"": -1", "Hunger")]
        [InlineData(@"""energy"": 4", @"""energy"": 0", "Energy")]
        [InlineData(@"""strength"": 5", @"""strength"": -5", "Strength")]
        public void ParseAndValidate_InvalidPomStats_ThrowsInvalidDataException(
            string original,
            string replacement,
            string expectedKeyword
        )
        {
            string invalidJson = GetValidConfigJson().Replace(original, replacement);
            var ex = Assert.Throws<InvalidDataException>(() =>
                MatchConfigValidator.ParseAndValidate(invalidJson)
            );
            Assert.Contains(expectedKeyword, ex.Message);
        }

        // ==========================================
        // 6. ECONOMY VALIDATION TESTS
        // ==========================================

        [Fact]
        public void ParseAndValidate_InvalidWaterRoutesCost_ThrowsInvalidDataException()
        {
            string invalidJson = GetValidConfigJson()
                .Replace(@"""waterRoutes"": 5", @"""waterRoutes"": -1");
            var ex = Assert.Throws<InvalidDataException>(() =>
                MatchConfigValidator.ParseAndValidate(invalidJson)
            );
            Assert.Contains("WaterRoutes cost must be >= 0", ex.Message);
        }

        [Theory]
        [InlineData(@"""berries"": 50", @"""berries"": -1", "Starting berries")]
        [InlineData(@"""WATER"": 2,", @"", "Starting Poms")]
        [InlineData(@"""WATER"": 2,", @"""WATER"": -1,", "Starting Poms")]
        [InlineData(@"""tile"": 10", @"""tile"": -1", "Income per tile")]
        [InlineData(@"""farmBonus"": 5", @"""farmBonus"": -1", "Income farm bonus")]
        public void ParseAndValidate_InvalidEconomySettings_ThrowsInvalidDataException(
            string original,
            string replacement,
            string expectedKeyword
        )
        {
            string invalidJson = GetValidConfigJson().Replace(original, replacement);
            var ex = Assert.Throws<InvalidDataException>(() =>
                MatchConfigValidator.ParseAndValidate(invalidJson)
            );
            Assert.Contains(expectedKeyword, ex.Message);
        }

        // ==========================================
        // 7. BATTLES VALIDATION TESTS
        // ==========================================

        [Theory]
        [InlineData(@"""advantage"": 1.25", @"""advantage"": 0.9", "advantage")]
        [InlineData(@"""disadvantage"": 0.85", @"""disadvantage"": 1.1", "disadvantage")]
        [InlineData(@"""unique"": 1.3", @"""unique"": 1.1", "Unique terrain")]
        [InlineData(@"""shared"": 1.15", @"""shared"": 0.9", "Shared terrain")]
        public void ParseAndValidate_InvalidBattleConstants_ThrowsInvalidDataException(
            string original,
            string replacement,
            string expectedKeyword
        )
        {
            string invalidJson = GetValidConfigJson().Replace(original, replacement);
            var ex = Assert.Throws<InvalidDataException>(() =>
                MatchConfigValidator.ParseAndValidate(invalidJson)
            );
            Assert.Contains(expectedKeyword, ex.Message);
        }
    }
}

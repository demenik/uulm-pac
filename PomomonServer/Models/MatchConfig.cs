using System.Text.Json.Serialization;

namespace PomomonServer.Models
{
    /// <summary>
    /// Represents the root configuration object for a game match.
    /// </summary>
    public class MatchConfig
    {
        /// <summary>
        /// Provides a fully initialized, valid default configuration.
        /// Generates a new instance upon every call to ensure thread-safety.
        /// </summary>
        [JsonIgnore]
        public static MatchConfig Default =>
            new MatchConfig
            {
                Match = new MatchSettings
                {
                    MaxRounds = 10,
                    MaxStrikes = 3,
                    PomFleeChance = 0.2f,
                    arenaExtraHunger = 1,
                    PomsToCaptureTile = new Dictionary<TileType, int>
                    {
                        { TileType.NORMAL, 3 },
                        { TileType.BERRYFARM, 5 },
                        { TileType.ARENA, 8 },
                    },
                    MaxPoms = new Dictionary<TileType, int>
                    {
                        { TileType.NORMAL, 10 },
                        { TileType.BERRYFARM, 15 },
                        { TileType.ARENA, 20 },
                    },
                },
                Durations = new DurationsSettings
                {
                    Lobby = 60000,
                    Supply = 30000,
                    SupplyAnimation = 5000,
                    Place = 45000,
                    PlaceAnimation = 5000,
                    Move = 45000,
                    MoveAnimation = 10000,
                    Fighting = 30000,
                    FightingAnimation = 10000,
                    End = 15000,
                    EndAnimation = 5000,
                },
                Economy = new EconomySettings
                {
                    Start = new StartEconomy
                    {
                        Berries = 10,
                        Poms = new Dictionary<PomType, int>
                        {
                            { PomType.FIRE, 2 },
                            { PomType.WATER, 2 },
                            { PomType.PLANT, 2 },
                        },
                    },
                    Income = new IncomeSettings { Tile = 2, FarmBonus = 3 },
                    Cost = new EconomyCost { WaterRoutes = 2 },
                },
                Poms = new Dictionary<PomType, PomStats>
                {
                    {
                        PomType.FIRE,
                        new PomStats
                        {
                            Cost = 4,
                            Hunger = 3,
                            Energy = 6,
                            Strength = 7,
                        }
                    },
                    {
                        PomType.WATER,
                        new PomStats
                        {
                            Cost = 2,
                            Hunger = 1,
                            Energy = 4,
                            Strength = 5,
                        }
                    },
                    {
                        PomType.PLANT,
                        new PomStats
                        {
                            Cost = 3,
                            Hunger = 2,
                            Energy = 5,
                            Strength = 6,
                        }
                    },
                },
                Battles = new BattlesSettings
                {
                    CalculationConstants = new CalculationConstants
                    {
                        Efficiency = new EfficiencyModifiers
                        {
                            Advantage = 1.5f,
                            Disadvantage = 0.5f,
                        },
                        Terrain = new TerrainModifiers { Unique = 1.25f, Shared = 1.1f },
                        DefenderBonus = 1.1f,
                        DominanceFactor = 1.2f,
                        WinnerFactor = 0.8f,
                        LoserFactor = 0.2f,
                        BattleIntensity = 1.0f,
                    },
                },
            };

        /// <summary>
        /// Gets or sets the core match mechanics and rules.
        /// </summary>
        [JsonPropertyName("match")]
        public required MatchSettings Match { get; set; }

        /// <summary>
        /// Gets or sets the durations for various game phases in milliseconds.
        /// </summary>
        [JsonPropertyName("durations")]
        public required DurationsSettings Durations { get; set; }

        /// <summary>
        /// Gets or sets the economic settings, including start resources and income.
        /// </summary>
        [JsonPropertyName("economy")]
        public required EconomySettings Economy { get; set; }

        /// <summary>
        /// Gets or sets the statistics for each available Pom type.
        /// </summary>
        [JsonPropertyName("poms")]
        public required Dictionary<PomType, PomStats> Poms { get; set; }

        /// <summary>
        /// Gets or sets the calculation constants and modifiers for battles.
        /// </summary>
        [JsonPropertyName("battles")]
        public required BattlesSettings Battles { get; set; }
    }

    /// <summary>
    /// Contains core rule settings for a match.
    /// </summary>
    public class MatchSettings
    {
        /// <summary>
        /// Gets or sets the maximum number of rounds per match.
        /// </summary>
        [JsonPropertyName("maxRounds")]
        public int MaxRounds { get; set; }

        /// <summary>
        /// Gets or sets the maximum number of late messages before a player is kicked.
        /// </summary>
        [JsonPropertyName("maxStrikes")]
        public int MaxStrikes { get; set; }

        /// <summary>
        /// Gets or sets the required amount of Poms to capture specific tile types.
        /// </summary>
        [JsonPropertyName("pomsToCaptureTile")]
        public required Dictionary<TileType, int> PomsToCaptureTile { get; set; }

        /// <summary>
        /// Gets or sets the probability of a Pom fleeing if it is not fed.
        /// </summary>
        [JsonPropertyName("pomFleeChance")]
        public float PomFleeChance { get; set; }

        /// <summary>
        /// Gets or sets the maximum allowed Poms on specific tile types.
        /// </summary>
        [JsonPropertyName("maxPoms")]
        public required Dictionary<TileType, int> MaxPoms { get; set; }

        /// <summary>
        /// Gets or sets the additional hunger cost for Poms located on an arena tile.
        /// </summary>
        [JsonPropertyName("arenaExtraHunger")]
        public int arenaExtraHunger { get; set; }
    }

    /// <summary>
    /// Defines the time durations (in milliseconds) for the different phases of a round.
    /// </summary>
    public class DurationsSettings
    {
        /// <summary>
        /// Gets or sets the duration of the lobby phase.
        /// </summary>
        [JsonPropertyName("lobby")]
        public int Lobby { get; set; }

        /// <summary>
        /// Gets or sets the total duration of the supply phase.
        /// </summary>
        [JsonPropertyName("supply")]
        public int Supply { get; set; }

        /// <summary>
        /// Gets or sets the animation duration during the supply phase.
        /// </summary>
        [JsonPropertyName("supplyAnimation")]
        public int SupplyAnimation { get; set; }

        /// <summary>
        /// Gets or sets the total duration of the placement phase.
        /// </summary>
        [JsonPropertyName("place")]
        public int Place { get; set; }

        /// <summary>
        /// Gets or sets the animation duration during the placement phase.
        /// </summary>
        [JsonPropertyName("placeAnimation")]
        public int PlaceAnimation { get; set; }

        /// <summary>
        /// Gets or sets the total duration of the movement phase.
        /// </summary>
        [JsonPropertyName("move")]
        public int Move { get; set; }

        /// <summary>
        /// Gets or sets the animation duration during the movement phase.
        /// </summary>
        [JsonPropertyName("moveAnimation")]
        public int MoveAnimation { get; set; }

        /// <summary>
        /// Gets or sets the total duration of the fighting phase.
        /// </summary>
        [JsonPropertyName("fighting")]
        public int Fighting { get; set; }

        /// <summary>
        /// Gets or sets the animation duration during the fighting phase.
        /// </summary>
        [JsonPropertyName("fightingAnimation")]
        public int FightingAnimation { get; set; }

        /// <summary>
        /// Gets or sets the total duration of the end phase.
        /// </summary>
        [JsonPropertyName("end")]
        public int End { get; set; }

        /// <summary>
        /// Gets or sets the animation duration during the end phase.
        /// </summary>
        [JsonPropertyName("endAnimation")]
        public int EndAnimation { get; set; }
    }

    /// <summary>
    /// Groups all economy-related settings including start values, income, and specific action costs.
    /// </summary>
    public class EconomySettings
    {
        /// <summary>
        /// Gets or sets the starting resources given to each player.
        /// </summary>
        [JsonPropertyName("start")]
        public required StartEconomy Start { get; set; }

        /// <summary>
        /// Gets or sets the rules for resource generation per round.
        /// </summary>
        [JsonPropertyName("income")]
        public required IncomeSettings Income { get; set; }

        /// <summary>
        /// Gets or sets the cost definitions for specific economic actions.
        /// </summary>
        [JsonPropertyName("cost")]
        public required EconomyCost Cost { get; set; }
    }

    /// <summary>
    /// Represents the starting economic resources of a player.
    /// </summary>
    public class StartEconomy
    {
        /// <summary>
        /// Gets or sets the initial amount of berries.
        /// </summary>
        [JsonPropertyName("berries")]
        public int Berries { get; set; }

        /// <summary>
        /// Gets or sets the initial quantity of Poms a player receives, mapped by their type.
        /// </summary>
        [JsonPropertyName("poms")]
        public required Dictionary<PomType, int> Poms { get; set; }
    }

    /// <summary>
    /// Defines the parameters for passive berry income generation.
    /// </summary>
    public class IncomeSettings
    {
        /// <summary>
        /// Gets or sets the base amount of berries generated per controlled tile.
        /// </summary>
        [JsonPropertyName("tile")]
        public int Tile { get; set; }

        /// <summary>
        /// Gets or sets the bonus amount of berries generated from controlled berry farms.
        /// </summary>
        [JsonPropertyName("farmBonus")]
        public int FarmBonus { get; set; }
    }

    /// <summary>
    /// Defines fixed costs for taking certain actions on the board.
    /// </summary>
    public class EconomyCost
    {
        /// <summary>
        /// Gets or sets the toll cost to traverse water routes.
        /// </summary>
        [JsonPropertyName("waterRoutes")]
        public int WaterRoutes { get; set; }
    }

    /// <summary>
    /// Represents the base statistics and attributes of a specific Pom type.
    /// </summary>
    public class PomStats
    {
        /// <summary>
        /// Gets or sets the purchasing cost of the Pom.
        /// </summary>
        [JsonPropertyName("cost")]
        public int Cost { get; set; }

        /// <summary>
        /// Gets or sets the required amount of berries to feed the Pom.
        /// </summary>
        [JsonPropertyName("hunger")]
        public int Hunger { get; set; }

        /// <summary>
        /// Gets or sets the movement or action energy points of the Pom.
        /// </summary>
        [JsonPropertyName("energy")]
        public int Energy { get; set; }

        /// <summary>
        /// Gets or sets the base combat strength of the Pom.
        /// </summary>
        [JsonPropertyName("strength")]
        public int Strength { get; set; }
    }

    /// <summary>
    /// Wrapper for all battle and combat resolution settings.
    /// </summary>
    public class BattlesSettings
    {
        /// <summary>
        /// Gets or sets the specific modifiers and constants used in battle resolution math.
        /// </summary>
        [JsonPropertyName("calculationConstants")]
        public required CalculationConstants CalculationConstants { get; set; }
    }

    /// <summary>
    /// Contains the various factors and multipliers applied during battle calculations.
    /// </summary>
    public class CalculationConstants
    {
        /// <summary>
        /// Gets or sets the efficiency multipliers based on Pom type advantages.
        /// </summary>
        [JsonPropertyName("efficiency")]
        public required EfficiencyModifiers Efficiency { get; set; }

        /// <summary>
        /// Gets or sets the multipliers based on terrain types.
        /// </summary>
        [JsonPropertyName("terrain")]
        public required TerrainModifiers Terrain { get; set; }

        /// <summary>
        /// Gets or sets the combat bonus applied to the defending player.
        /// </summary>
        [JsonPropertyName("defenderBonus")]
        public float DefenderBonus { get; set; }

        /// <summary>
        /// Gets or sets the dominance factor scaling in battles.
        /// </summary>
        [JsonPropertyName("dominanceFactor")]
        public float DominanceFactor { get; set; }

        /// <summary>
        /// Gets or sets the factor applied to the winning side's surviving units.
        /// </summary>
        [JsonPropertyName("winnerFactor")]
        public float WinnerFactor { get; set; }

        /// <summary>
        /// Gets or sets the factor applied to the losing side's surviving units.
        /// </summary>
        [JsonPropertyName("loserFactor")]
        public float LoserFactor { get; set; }

        /// <summary>
        /// Gets or sets the overall intensity scaling of battles.
        /// </summary>
        [JsonPropertyName("battleIntensity")]
        public float BattleIntensity { get; set; }
    }

    /// <summary>
    /// Represents combat efficiency multipliers based on elemental type matchups.
    /// </summary>
    public class EfficiencyModifiers
    {
        /// <summary>
        /// Gets or sets the damage multiplier when a Pom has a type advantage.
        /// </summary>
        [JsonPropertyName("advantage")]
        public float Advantage { get; set; }

        /// <summary>
        /// Gets or sets the damage multiplier when a Pom has a type disadvantage.
        /// </summary>
        [JsonPropertyName("disadvantage")]
        public float Disadvantage { get; set; }
    }

    /// <summary>
    /// Represents combat modifiers granted by different terrain setups.
    /// </summary>
    public class TerrainModifiers
    {
        /// <summary>
        /// Gets or sets the terrain modifier applied when a specific Pom type matches its preferred unique terrain.
        /// </summary>
        [JsonPropertyName("unique")]
        public float Unique { get; set; }

        /// <summary>
        /// Gets or sets the shared terrain modifier applied across general terrain advantages.
        /// </summary>
        [JsonPropertyName("shared")]
        public float Shared { get; set; }
    }
}

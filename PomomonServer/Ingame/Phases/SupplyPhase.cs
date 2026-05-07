using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame
{
    /// <summary>
    /// Implements the supply phase logic, where players receive income and feed their Poms.
    /// </summary>
    public class SupplyPhase : IngamePhase
    {
        private readonly Random _random = new();

        /// <inheritdoc />
        public override PhaseType Type => PhaseType.SUPPLY_PHASE;

        /// <summary>
        /// Initializes a new instance of the <see cref="SupplyPhase"/> class.
        /// </summary>
        /// <param name="ingame">The ingame orchestrator.</param>
        /// <param name="session">The current session.</param>
        public SupplyPhase(IngameClass ingame, Session session)
            : base(ingame, session) { }

        /// <inheritdoc />
        public override async Task StartAsync(int round)
        {
            ResetHunger();

            var berryInfos = new List<BerryInfo>();
            var tileTypes = Session.BoardConfig.Tiles.ToDictionary(t => (t.X, t.Y), t => t.Type);

            foreach (var player in Ingame.Participants)
            {
                var info = ProcessSupply(player, tileTypes);
                berryInfos.Add(info);
            }

            await base.StartAsync(round);

            await Session.BroadcastMessage(
                new SupplyUpdateData { Poms = Ingame.Poms, BerriesAmount = berryInfos }
            );
        }

        /// <inheritdoc />
        public override Task<bool> HandleMessageAsync(IngamePlayer player, object payload)
        {
            // This phase does not allow any messages from the client.
            return Task.FromResult(false);
        }

        /// <inheritdoc />
        public override bool HasSubmittedAction(Guid playerId) => true;

        /// <summary>
        /// Sets the fed status of all Poms to false.
        /// </summary>
        private void ResetHunger()
        {
            foreach (var pom in Ingame.Poms)
            {
                pom.Fed = false;
            }
        }

        /// <summary>
        /// Handles income and feeding for a single player.
        /// </summary>
        private BerryInfo ProcessSupply(IngamePlayer player, Dictionary<(int X, int Y), TileType> tileTypes)
        {
            int gained = CalculateIncome(player, tileTypes);
            player.AddBerries(gained);

            int berriesBeforeFeeding = player.Berries;
            FeedPlayerPoms(player, tileTypes);
            int spent = berriesBeforeFeeding - player.Berries;

            return new BerryInfo
            {
                PlayerId = player.Client.PlayerId,
                Gained = gained,
                Spent = spent,
                Total = player.Berries,
            };
        }

        /// <summary>
        /// Calculates berry income based on owned territories and farm bonuses.
        /// </summary>
        private int CalculateIncome(IngamePlayer player, Dictionary<(int X, int Y), TileType> tileTypes)
        {
            var incomeConfig = Session.MatchConfig.Economy.Income;
            var playerTerritories = Ingame
                .Board.Territories.Where(kvp => kvp.Value.OwnerPlayerId == player.Client.PlayerId)
                .ToList();

            int totalIncome = 0;

            foreach (var kvp in playerTerritories)
            {
                totalIncome += incomeConfig.Tile;

                if (tileTypes.TryGetValue(kvp.Key, out var type) && type == TileType.BERRYFARM)
                {
                    totalIncome += incomeConfig.FarmBonus;
                }
            }

            return totalIncome;
        }

        /// <summary>
        /// Automatically feeds the player's Poms.
        /// </summary>
        private void FeedPlayerPoms(
            IngamePlayer player,
            Dictionary<(int X, int Y), TileType> tileTypes
        )
        {
            var matchConfig = Session.MatchConfig;
            var playerTerritories = Ingame
                .Board.Territories.Where(kvp => kvp.Value.Teams.ContainsKey(player.Client.PlayerId))
                .ToList();

            if (playerTerritories.Count == 0) return;

            // Shuffle territories to ensure random processing order each round.
            var shuffledTerritories = playerTerritories.OrderBy(_ => _random.Next()).ToList();

            bool fedAnyInIter = true;
            while (fedAnyInIter && player.Berries > 0)
            {
                fedAnyInIter = false;
                foreach (var kvp in shuffledTerritories)
                {
                    var team = kvp.Value.Teams[player.Client.PlayerId];
                    var unfedPoms = team.Poms.Values.Where(p => !p.Fed).ToList();

                    if (unfedPoms.Any())
                    {
                        var pomToFeed = unfedPoms[_random.Next(unfedPoms.Count)];

                        int cost = matchConfig.Poms[pomToFeed.Type].Hunger;
                        if (tileTypes.TryGetValue(kvp.Key, out var type) && type == TileType.ARENA)
                        {
                            cost += matchConfig.Match.arenaExtraHunger;
                        }

                        if (player.SpendBerries(cost, true))
                        {
                            pomToFeed.Fed = true;
                            fedAnyInIter = true;
                        }
                    }
                }
            }
        }
    }
}

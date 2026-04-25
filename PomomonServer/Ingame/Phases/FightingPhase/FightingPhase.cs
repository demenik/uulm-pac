using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame
{
    /// <summary>
    /// Implements the combat phase logic, handling the collection and sorting of attack requests.
    /// </summary>
    public class FightingPhase : IngamePhase
    {
        private readonly Dictionary<
            (int X, int Y),
            List<(IngamePlayer Attacker, FightRequestEntry Request)>
        > _collectedAttacksByTerritory = new();
        private readonly Random _random = new();

        /// <inheritdoc />
        public override PhaseType Type => PhaseType.FIGHT_PHASE;

        /// <summary>
        /// Initializes a new instance of the <see cref="FightingPhase"/> class.
        /// </summary>
        /// <param name="ingame">The ingame orchestrator.</param>
        /// <param name="session">The current session.</param>
        public FightingPhase(IngameClass ingame, Session session)
            : base(ingame, session) { }

        /// <inheritdoc />
        public override Task<bool> HandleMessageAsync(IngamePlayer player, object payload)
        {
            if (payload is PomFightData fightData)
            {
                // In the fighting phase, a new message from a player replaces their previous fight requests.
                ClearDeferredActions(player);

                var territoriesInMessage = new HashSet<(int X, int Y)>();

                foreach (var request in fightData.Attacks)
                {
                    var territoryKey = (request.X, request.Y);

                    // Check if target and attacker are the same
                    if (request.Target == player.Client.PlayerId)
                    {
                        ClearDeferredActions(player);
                        throw new ProtocolViolationException(
                            ErrorCode.POM_FIGHT_INVALID_TILE,
                            "You cannot attack yourself."
                        );
                    }

                    // Check if player already declared an attack on this territory in this phase
                    bool alreadyAttacking =
                        _collectedAttacksByTerritory.TryGetValue(
                            territoryKey,
                            out var attacksInTerritory
                        )
                        && attacksInTerritory.Any(a =>
                            a.Attacker.Client.PlayerId == player.Client.PlayerId
                        );

                    if (alreadyAttacking)
                    {
                        ClearDeferredActions(player);
                        throw new ProtocolViolationException(
                            ErrorCode.ALREADY_ATTACKING_PLAYER_ON_TERRITORY,
                            "You cannot declare multiple attacks on the same territory in one message."
                        );
                    }

                    // Rule-check: Player must have Poms on that territory to attack
                    int teamSize = Ingame.Board.GetTeamSize(
                        request.X,
                        request.Y,
                        player.Client.PlayerId
                    );

                    if (teamSize == 0)
                    {
                        ClearDeferredActions(player);
                        throw new ProtocolViolationException(ErrorCode.POM_FIGHT_NO_TROOPS);
                    }

                    //Rule-Check: Target player must have Poms on that territory
                    int targetTeamSize = Ingame.Board.GetTeamSize(
                        request.X,
                        request.Y,
                        request.Target
                    );

                    if (targetTeamSize == 0)
                    {
                        ClearDeferredActions(player);
                        throw new ProtocolViolationException(
                            ErrorCode.TARGET_HAS_NO_POM_ON_TERRITORY
                        );
                    }

                    if (!_collectedAttacksByTerritory.ContainsKey(territoryKey))
                    {
                        _collectedAttacksByTerritory[territoryKey] = new();
                    }
                    _collectedAttacksByTerritory[territoryKey].Add((player, request));
                }
                return Task.FromResult(true);
            }

            return Task.FromResult(false);
        }

        /// <inheritdoc />
        public override async Task OnTimerExpiredAsync()
        {
            var attackEntries = CreateSortedAttackList();

            // Prepare for parallel execution per territory
            // To fulfill the requirement of territory independence, we process each territory group separately.
            var tasks = _collectedAttacksByTerritory.Select(async territoryGroup =>
            {
                var (coords, attacks) = territoryGroup;
                await ResolveTerritoryCombatAsync(coords.X, coords.Y, attacks);
            });

            await Task.WhenAll(tasks);

            // Broadcast the results after all territories have been processed
            await Session.BroadcastMessage(new FightUpdateData { Attacks = attackEntries });
        }

        /// <summary>
        /// Resolves all combat encounters within a single territory.
        /// This ensures that combat in one territory does not affect others.
        /// </summary>
        private Task ResolveTerritoryCombatAsync(
            int x,
            int y,
            List<(IngamePlayer Attacker, FightRequestEntry Request)> attacks
        )
        {
            // TODO: Implement actual combat resolution logic.

            return Task.CompletedTask;
        }

        /// <summary>
        /// Groups, sorts and flattens the collected attacks into a sequential list.
        /// </summary>
        /// <returns>A list of <see cref="AttackEntry"/> objects representing the combat sequence.</returns>
        private List<AttackEntry> CreateSortedAttackList()
        {
            var resultList = new List<AttackEntry>();

            foreach (var territoryGroup in _collectedAttacksByTerritory)
            {
                var (coords, attacks) = territoryGroup;

                // 2. Prepare for sorting by determining team sizes
                var sortedAttacks = attacks
                    .Select(a =>
                    {
                        int teamSize = Ingame.Board.GetTeamSize(
                            coords.X,
                            coords.Y,
                            a.Attacker.Client.PlayerId
                        );

                        return new
                        {
                            a.Attacker,
                            a.Request,
                            TeamSize = teamSize,
                            RandomSortKey = _random.Next(),
                        };
                    })
                    // 3. Sort: TeamSize (ascending), then Randomly
                    .OrderBy(a => a.TeamSize)
                    .ThenBy(a => a.RandomSortKey)
                    .ToList();

                // 4. Flatten into the result list
                foreach (var attack in sortedAttacks)
                {
                    resultList.Add(
                        new AttackEntry
                        {
                            Attacker = attack.Attacker.Client.PlayerId,
                            Target = attack.Request.Target,
                            X = coords.X,
                            Y = coords.Y,

                            Poms = new List<Guid>(), // TODO: Populated during combat resolution
                        }
                    );
                }
            }

            return resultList;
        }
    }
}

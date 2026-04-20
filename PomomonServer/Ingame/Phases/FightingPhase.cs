using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame
{
    /// <summary>
    /// Implements the combat phase logic, handling the collection and sorting of attack requests.
    /// </summary>
    public class FightingPhase : IngamePhase
    {
        private readonly List<(
            IngamePlayer Attacker,
            FightRequestEntry Request
        )> _collectedAttacks = new();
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
                foreach (var request in fightData.Attacks)
                {
                    // Check if target and attacker are the same
                    if (request.Target == player.Client.PlayerId)
                    {
                        _ = player.Client.SendAsync(
                            new InvalidMessageData { InvalidMessage = request.ToJson() }
                        );
                        continue;
                    }

                    // Check if player already declared an attack on this territory in this phase
                    bool alreadyAttacking = _collectedAttacks.Any(a =>
                        a.Attacker.Client.PlayerId == player.Client.PlayerId
                        && a.Request.X == request.X
                        && a.Request.Y == request.Y
                    );

                    if (alreadyAttacking)
                    {
                        _ = player.Client.SendErrorAsync(
                            ErrorCode.ALREADY_ATTACKING_PLAYER_ON_TERRITORY,
                            null
                        );
                        continue;
                    }

                    // Rule-check: Player must have Poms on that territory to attack
                    int teamSize = Ingame.Board.GetTeamSize(
                        request.X,
                        request.Y,
                        player.Client.PlayerId
                    );

                    if (teamSize == 0)
                    {
                        _ = player.Client.SendErrorAsync(ErrorCode.POM_FIGHT_NO_TROOPS, null);
                        continue;
                    }

                    //Rule-Check: Target player must have Poms on that territory
                    int targetTeamSize = Ingame.Board.GetTeamSize(
                        request.X,
                        request.Y,
                        request.Target
                    );

                    if (targetTeamSize == 0)
                    {
                        _ = player.Client.SendErrorAsync(
                            ErrorCode.TARGET_HAS_NO_POM_ON_TERRITORY,
                            null
                        );
                        continue;
                    }

                    _collectedAttacks.Add((player, request));
                }
                return Task.FromResult(true);
            }

            return Task.FromResult(false);
        }

        /// <inheritdoc />
        public override async Task OnTimerExpiredAsync()
        {
            // TODO: Fights need to be evaluated before sending the broadcast.
        }

        /// <summary>
        /// Groups, sorts and flattens the collected attacks into a sequential list.
        /// </summary>
        /// <returns>A list of <see cref="AttackEntry"/> objects representing the combat sequence.</returns>
        private List<AttackEntry> CreateSortedAttackList()
        {
            // 1. Group by Territory (X, Y)
            var groupedByTerritory = _collectedAttacks.GroupBy(a => (a.Request.X, a.Request.Y));

            var resultList = new List<AttackEntry>();

            foreach (var group in groupedByTerritory)
            {
                // 2. Prepare for sorting by determining team sizes
                var attacksInTerritory = group
                    .Select(a =>
                    {
                        int teamSize = Ingame.Board.GetTeamSize(
                            a.Request.X,
                            a.Request.Y,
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
                foreach (var attack in attacksInTerritory)
                {
                    resultList.Add(
                        new AttackEntry
                        {
                            Attacker = attack.Attacker.Client.PlayerId,
                            Target = attack.Request.Target,
                            X = attack.Request.X,
                            Y = attack.Request.Y,

                            Poms = new List<Guid>(),
                        }
                    );
                }
            }

            return resultList;
        }
    }
}

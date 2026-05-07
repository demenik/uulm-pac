using System.Collections.Concurrent;
using PomomonServer.Ingame.Phases;
using PomomonServer.Models;
using PomomonServer.Network;

namespace PomomonServer.Ingame
{
    /// <summary>
    /// Implements the combat phase logic, handling the collection and sorting of attack requests.
    /// </summary>
    public class FightingPhase : IngamePhase
    {
        private readonly ConcurrentDictionary<IngamePlayer, List<FightRequestEntry>> _pendingAttacks = new();
        private readonly Random _random = new();

        /// <inheritdoc />
        public override PhaseType Type => PhaseType.FIGHT_PHASE;

        /// <inheritdoc />
        public override bool HasSubmittedAction(Guid playerId) =>
            _pendingAttacks.Keys.Any(p => p.Client.PlayerId == playerId);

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
                var territoriesInMessage = new HashSet<(int X, int Y)>();

                foreach (var request in fightData.Attacks)
                {
                    if (!Session.BoardConfig.TileMap.TryGetValue((request.X, request.Y), out var tile))
                    {
                        throw new ProtocolViolationException(ErrorCode.POM_FIGHT_INVALID_TILE);
                    }

                    // Check if target and attacker are the same
                    if (request.Target == player.Client.PlayerId)
                    {
                        throw new ProtocolViolationException(
                            ErrorCode.POM_FIGHT_INVALID_TILE,
                            "You cannot attack yourself."
                        );
                    }

                    // Check for duplicates in this message
                    if (!territoriesInMessage.Add((request.X, request.Y)))
                    {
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
                        throw new ProtocolViolationException(
                            ErrorCode.TARGET_HAS_NO_POM_ON_TERRITORY
                        );
                    }
                }

                // Add or replace pending attacks for this player
                _pendingAttacks[player] = fightData.Attacks;

                return Task.FromResult(true);
            }

            return Task.FromResult(false);
        }

        /// <inheritdoc />
        public override async Task OnTimerExpiredAsync()
        {
            var sortedAttacks = CreateSortedAttackList();
            var broadcastAttackOutcomes = new FightUpdateData()
            {
                Attacks = []
            };

            foreach (var attack in sortedAttacks)
            {
                var attacker = Ingame.Participants.FirstOrDefault(p => p.Client.PlayerId == attack.Attacker);  // Had to get the eliminated Player like this, which is O(n), cause there was no other way
                var target = Ingame.Participants.FirstOrDefault(p => p.Client.PlayerId == attack.Target);

                if (attacker == null || target == null) continue;
                if (attacker.IsEliminated || target.IsEliminated) continue;


                var territory = Ingame.Board.GetOrCreateTerritory(attack.X, attack.Y);
                var defenderTeam = territory.GetOrCreateTeam(attack.Target);
                var attackerTeam = territory.GetOrCreateTeam(attack.Attacker);

                if (attackerTeam.TotalCount == 0 || defenderTeam.TotalCount == 0) continue; //safety check

                var terrain = Session.BoardConfig.TileMap[(attack.X, attack.Y)].Terrain;

                var defenderTypeDistribution = CombatEvaluator.CalculateTypeDistribution(defenderTeam);
                var attackerTypeDistribution = CombatEvaluator.CalculateTypeDistribution(attackerTeam);

                var rawAttackerPower = CombatEvaluator.CalculateRawAttackPower(attackerTeam, defenderTypeDistribution, terrain, Session.MatchConfig);
                var rawDefenderPower = CombatEvaluator.CalculateRawAttackPower(defenderTeam, attackerTypeDistribution, terrain, Session.MatchConfig);

                var combatOutcome = CombatEvaluator.EvaluateCombatOutcome(rawAttackerPower, rawDefenderPower, Session.MatchConfig);

                var winner = combatOutcome.IsAttackerWinner ? attackerTeam : defenderTeam;
                var loser = combatOutcome.IsAttackerWinner ? defenderTeam : attackerTeam;

                var lostPomsWinner = CombatEvaluator.DistributeLosses(winner, combatOutcome.EPVWinner, Session.MatchConfig);
                var lostPomsLoser = CombatEvaluator.DistributeLosses(loser, combatOutcome.EPVLoser, Session.MatchConfig);

                if (combatOutcome.IsAttackerWinner)
                {
                    attacker.TrackWonFight();
                    attacker.TrackLostPoms(lostPomsWinner.Count);
                    target.TrackLostFight();
                    target.TrackLostPoms(lostPomsLoser.Count);
                }
                else
                {
                    attacker.TrackLostFight();
                    attacker.TrackLostPoms(lostPomsLoser.Count);
                    target.TrackWonFight();
                    target.TrackLostPoms(lostPomsWinner.Count);
                }


                if (Ingame.Board.GetPomCount(attack.Attacker) == 0) attacker.IsEliminated = true;

                if (Ingame.Board.GetPomCount(attack.Target) == 0) target.IsEliminated = true;

                var survivors = attackerTeam.Poms.Keys.Concat(defenderTeam.Poms.Keys).ToList();

                broadcastAttackOutcomes.Attacks.Add(
                    new AttackEntry
                    {
                        Attacker = attack.Attacker,
                        Target = attack.Target,
                        X = attack.X,
                        Y = attack.Y,
                        Poms = survivors
                    }
                );
            }

            await Session.BroadcastMessage(
                broadcastAttackOutcomes
            );

            _pendingAttacks.Clear();
        }

        /// <summary>
        /// Groups, sorts and flattens the collected attacks into a sequential list.
        /// </summary>
        /// <returns>A list of <see cref="AttackEntry"/> objects representing the combat sequence.</returns>
        private List<AttackEntry> CreateSortedAttackList()
        {
            // 1. Convert dictionary back to a flat list of (Attacker, Request)
            var allAttacks = _pendingAttacks.SelectMany(kvp =>
            {
                return kvp.Value.Select(req => (Attacker: kvp.Key, Request: req));
            }).ToList();

            // 2. Group by Territory (X, Y)
            var groupedByTerritory = allAttacks.GroupBy(a => (a.Request.X, a.Request.Y));

            var resultList = new List<AttackEntry>();

            foreach (var group in groupedByTerritory)
            {
                // 2. Prepare for sorting by determining team sizes
                var attacksInTerritory = group
                    .OrderBy(a => Ingame.Board.GetTeamSize(a.Request.X, a.Request.Y, a.Attacker.Client.PlayerId)) // 3. Sort: TeamSize (ascending), then Randomly
                    .ThenBy(_ => _random.Next())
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

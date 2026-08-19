using PomomonShared.Models;

namespace PomomonAI.State;

/// <summary>
/// High-performance, zero-allocation combat evaluator for AI search.
/// </summary>
public static class SimCombatEvaluator
{
    private static bool _isCached = false;
    private static readonly float[,] EffectivenessModifier = new float[3, 3];
    private static readonly float[,] TerrainModifier = new float[3, 6];
    private static readonly float[] BaseStrength = new float[3];
    private static readonly float[] Energy = new float[3];

    // Config constants
    private static float _defenderBonus;
    private static float _dominanceFactor;
    private static float _battleIntensity;
    private static float _winnerFactor;
    private static float _loserFactor;

    private static readonly object _initLock = new object();

    private static readonly PomType[][] TypePermutations = new PomType[][]
    {
        new[] { PomType.WATER, PomType.PLANT, PomType.FIRE },
        new[] { PomType.WATER, PomType.FIRE, PomType.PLANT },
        new[] { PomType.PLANT, PomType.WATER, PomType.FIRE },
        new[] { PomType.PLANT, PomType.FIRE, PomType.WATER },
        new[] { PomType.FIRE, PomType.WATER, PomType.PLANT },
        new[] { PomType.FIRE, PomType.PLANT, PomType.WATER }
    };

    /// <summary>
    /// Initializes the statically cached combat parameters using the provided match config.
    /// Needs to be called at least once before combat resolution.
    /// </summary>
    /// <param name="config">The match configuration.</param>
    public static void InitializeCache(MatchConfig config)
    {
        if (_isCached)
            return;

        lock (_initLock)
        {
            if (_isCached)
                return;

            var eff = config.Battles.CalculationConstants.Efficiency;

            for (int a = 0; a < 3; a++)
            {
                for (int d = 0; d < 3; d++)
                {
                    var att = (PomType)a;
                    var def = (PomType)d;
                    var effectiveness = att.GetEffectivenessAgainst(def);
                    EffectivenessModifier[a, d] = effectiveness switch
                    {
                        EffectivenessType.ADVANTAGE => eff.Advantage,
                        EffectivenessType.DISADVANTAGE => eff.Disadvantage,
                        _ => 1.0f,
                    };
                }
            }

            foreach (PomType type in Enum.GetValues<PomType>())
            {
                int t = (int)type;
                BaseStrength[t] = config.Poms[type].Strength;
                Energy[t] = config.Poms[type].Energy;

                foreach (TerrainType terr in Enum.GetValues<TerrainType>())
                {
                    TerrainModifier[t, (int)terr] = config.GetTerrainModifier(terr, type);
                }
            }

            var calc = config.Battles.CalculationConstants;
            _defenderBonus = calc.DefenderBonus;
            _dominanceFactor = calc.DominanceFactor;
            _battleIntensity = calc.BattleIntensity;
            _winnerFactor = calc.WinnerFactor;
            _loserFactor = calc.LoserFactor;

            _isCached = true;
        }
    }

    /// <summary> Clears the statically cached combat parameters. </summary>
    public static void ClearCache() => _isCached = false;

    /// <summary>
    /// Evaluates and resolves combat locally on the SimGameState.
    /// Zero-allocation, fast method using statically cached calculation values.
    /// </summary>
    /// <param name="state">The mutable game state reference.</param>
    /// <param name="attackerId">The attacker's player ID.</param>
    /// <param name="action">The combat action reference.</param>
    /// <param name="config">The match configuration.</param>
    /// <param name="random">Random number generator.</param>
    public static void ResolveCombat(
        ref SimGameState state,
        short attackerId,
        ref MCTS.Action action,
        MatchConfig config,
        Random random
    )
    {
        InitializeCache(config);

        short defenderId = action.FightTargetId;
        int x = action.FightX;
        int y = action.FightY;

        // Count attacker and defender poms at (x,y)
        int attWater = 0,
            attPlant = 0,
            attFire = 0;
        int defWater = 0,
            defPlant = 0,
            defFire = 0;
        int defCount = 0;

        for (int i = 0; i < state.PomCount; i++)
        {
            ref var pom = ref state.Poms[i];
            if (pom.X == x && pom.Y == y)
            {
                if (pom.OwnerId == attackerId)
                {
                    pom.ActedThisPhase = true;
                    if (pom.Type == PomType.WATER)
                        attWater++;
                    else if (pom.Type == PomType.PLANT)
                        attPlant++;
                    else if (pom.Type == PomType.FIRE)
                        attFire++;
                }
                else if (pom.OwnerId == defenderId)
                {
                    defCount++;
                    if (pom.Type == PomType.WATER)
                        defWater++;
                    else if (pom.Type == PomType.PLANT)
                        defPlant++;
                    else if (pom.Type == PomType.FIRE)
                        defFire++;
                }
            }
        }

        int attCount = attWater + attPlant + attFire;
        if (attCount == 0 || defCount == 0)
        {
            return; // No combat possible
        }

        // Calculate Type Distributions
        float invDefCount = 1.0f / defCount;
        float qDefWater = defWater * invDefCount;
        float qDefPlant = defPlant * invDefCount;
        float qDefFire = defFire * invDefCount;

        // Type Advantage Modifiers (M_{X,t})
        float mAttWater =
            EffectivenessModifier[0, 0] * qDefWater
            + EffectivenessModifier[0, 1] * qDefPlant
            + EffectivenessModifier[0, 2] * qDefFire;
        float mAttPlant =
            EffectivenessModifier[1, 0] * qDefWater
            + EffectivenessModifier[1, 1] * qDefPlant
            + EffectivenessModifier[1, 2] * qDefFire;
        float mAttFire =
            EffectivenessModifier[2, 0] * qDefWater
            + EffectivenessModifier[2, 1] * qDefPlant
            + EffectivenessModifier[2, 2] * qDefFire;

        TerrainType terrain = TerrainType.SAVANNA;
        if (SimGameState.TerrainTypeMap.TryGetValue((x, y), out var terrType))
            terrain = terrType;
        int terr = (int)terrain;

        // Modified Combat Strengths
        float ksAttWater = attWater * BaseStrength[0] * TerrainModifier[0, terr];
        float ksAttPlant = attPlant * BaseStrength[1] * TerrainModifier[1, terr];
        float ksAttFire = attFire * BaseStrength[2] * TerrainModifier[2, terr];

        // Attacker Raw Power
        float pAttacker = ksAttWater * mAttWater + ksAttPlant * mAttPlant + ksAttFire * mAttFire;

        // Now Defender (Defender's attacker distribution)
        float invAttCount = 1.0f / attCount;
        float qAttWater = attWater * invAttCount;
        float qAttPlant = attPlant * invAttCount;
        float qAttFire = attFire * invAttCount;

        float mDefWater =
            EffectivenessModifier[0, 0] * qAttWater
            + EffectivenessModifier[0, 1] * qAttPlant
            + EffectivenessModifier[0, 2] * qAttFire;
        float mDefPlant =
            EffectivenessModifier[1, 0] * qAttWater
            + EffectivenessModifier[1, 1] * qAttPlant
            + EffectivenessModifier[1, 2] * qAttFire;
        float mDefFire =
            EffectivenessModifier[2, 0] * qAttWater
            + EffectivenessModifier[2, 1] * qAttPlant
            + EffectivenessModifier[2, 2] * qAttFire;

        float ksDefWater = defWater * BaseStrength[0] * TerrainModifier[0, terr];
        float ksDefPlant = defPlant * BaseStrength[1] * TerrainModifier[1, terr];
        float ksDefFire = defFire * BaseStrength[2] * TerrainModifier[2, terr];

        float pDefenderRaw = ksDefWater * mDefWater + ksDefPlant * mDefPlant + ksDefFire * mDefFire;
        float pDefender = pDefenderRaw * _defenderBonus;

        // Evaluate outcome
        bool isAttackerWinner = pAttacker > pDefender;
        float winnerPower = isAttackerWinner ? pAttacker : pDefender;
        float loserPower = isAttackerWinner ? pDefender : pAttacker;

        float dr = loserPower > 0 ? winnerPower / loserPower : float.PositiveInfinity;
        float pRed = CalculateReductionFactor(dr, _dominanceFactor);

        float epvWinner = (loserPower * pRed) * _battleIntensity * _winnerFactor;
        float epvLoser = winnerPower * _battleIntensity * _loserFactor;

        float attLoss = isAttackerWinner ? epvWinner : epvLoser;
        float defLoss = isAttackerWinner ? epvLoser : epvWinner;

        // Apply losses to state (zero-allocation)
        DistributeLosses(ref state, attackerId, x, y, attLoss, random);
        DistributeLosses(ref state, defenderId, x, y, defLoss, random);
    }

    private static float CalculateReductionFactor(float dr, float df)
    {
        if (float.IsInfinity(dr))
            return 0f;
        if (dr <= 1.0f)
            return 1.0f;
        return 1.0f / (1.0f + df * (dr - 1.0f));
    }

    private static void DistributeLosses(
        ref SimGameState state,
        short ownerId,
        int x,
        int y,
        float epvLoss,
        Random random
    )
    {
        if (epvLoss <= 0)
            return;

        PomType[] types = TypePermutations[random.Next(6)];

        bool pomsLeft = true;
        while (epvLoss > 0 && pomsLeft)
        {
            pomsLeft = false;
            bool deletedAny = false;
            foreach (var t in types)
            {
                for (int i = 0; i < state.PomCount; i++)
                {
                    ref var pom = ref state.Poms[i];
                    if (pom.OwnerId == ownerId && pom.X == x && pom.Y == y && pom.Type == t)
                    {
                        float pomEP = Energy[(int)t];
                        epvLoss -= pomEP;

                        state.Poms[i] = state.Poms[--state.PomCount];

                        deletedAny = true;
                        pomsLeft = true;
                        break;
                    }
                }
                if (epvLoss <= 0)
                    break;
            }
            if (!deletedAny)
                break;
        }
    }
}

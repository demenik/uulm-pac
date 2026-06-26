using PomomonShared.Models;

namespace PomomonAI.State;

public partial struct SimGameState
{
    /// <summary> Applies a PHASE_START message. </summary>
    public void ApplyPhaseStart(PhaseStartData phaseStart)
    {
        CurrentRound = phaseStart.Round;
        CurrentPhase = phaseStart.Phase;
    }
}

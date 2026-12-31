using Common.UI;

using SgrMystia.Multiplayer;
using SgrMystia.UI;

namespace SgrMystia;

public static partial class GameFlow
{
    internal static void ResetForTransition()
    {
        ResetGameplay();
    }

    internal static bool CanKeepGameplay(Scene source, Scene target, DayDestination destination,
        bool enteringTrial, bool returningFromTrial)
    {
        bool cooperative = destination != DayDestination.None;
        bool finalTrial = destination is DayDestination.FinalTrial or DayDestination.FinalTrialAgain;
        return target switch
        {
            Scene.WorkScene => (source == Scene.IzakayaPrepScene && destination == DayDestination.Business)
                || (source == Scene.DayScene && finalTrial && enteringTrial),
            Scene.IzakayaPrepScene => source == Scene.DayScene && destination == DayDestination.Business,
            Scene.ResultScene => !cooperative || source == Scene.WorkScene,
            Scene.DayScene => !cooperative || source == Scene.ResultScene
                || (source == Scene.WorkScene && finalTrial && returningFromTrial),
            _ => !cooperative,
        };
    }
}

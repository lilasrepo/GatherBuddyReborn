// porting-note(api13): names and members upstream takes from a newer Dalamud / FFXIVClientStructs.
global using IStatus = global::Dalamud.Game.ClientState.Statuses.Status;
global using AtkValueType = FFXIVClientStructs.FFXIV.Component.GUI.ValueType;

using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace GatherBuddy;

internal static unsafe class TcApi13Compat
{
    private static delegate* unmanaged<Achievement*, void> _requestCompletedAchievements;

    extension(ref Achievement achievement)
    {
        // CS 6966 doesn't declare it; same function, FFXIVClientStructs' own signature.
        public void RequestCompletedAchievements()
        {
            if (_requestCompletedAchievements == null)
            {
                _requestCompletedAchievements = (delegate* unmanaged<Achievement*, void>)Dalamud.SigScanner.ScanText(
                    "E8 ?? ?? ?? ?? 8B C3 48 8B 5C 24 ?? 48 8B 74 24 ?? 48 83 C4 20 5F C3 83 F8 02");
            }

            fixed (Achievement* ptr = &achievement)
            {
                _requestCompletedAchievements(ptr);
            }
        }
    }
}

using Zenith.Core;
using Zenith.Stuff;

namespace Zenith.Mods.Settings;

public static class UsageStatistics
{
    [MenuButton("Usage Statistics", ButtonType.Press, Category = "Settings", Order = 1985, RememberState = false, Notify = false, Description = "Review session reporting or stop/remove it. Default on without a saved choice; previous opt-outs are preserved. No player, room or hardware identifiers.")]
    public static void Open() => UsageTelemetry.Open();
}

using Zenith.Libraries;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;

namespace Zenith.Mods.Test;

public static class PointerExample
{
    private static bool LastSelect;

    [MenuButton("Pointer Test", ButtonType.Toggle, Category = "Main", Order = 13, Controls = "(RG)(RT) / (RMB)(LMB)", Description = "Hold grip or RMB to aim. Trigger or left click shows the object's name.", Notify = false)]
    public static void PointerTest()
    {
        bool select = GunLib.SelectPressed;
        if (GunLib.UpdateGun(GunLib.AimHand, GunLib.AimPressed, select, out _) && !LastSelect)
            NotifiLib.SendNotificationALL(GunLib.LastHit.collider.gameObject.name, 2000);
        LastSelect = select;
    }

    [MenuDisable("Pointer Test")]
    public static void DisablePointer()
    {
        LastSelect = false;
        GunLib.Cleanup();
    }
}

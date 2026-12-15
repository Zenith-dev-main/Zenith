using UnityEngine;
using UnityEngine.InputSystem;
using Zenith.Stuff;

namespace Zenith.Mods.Utility;

public class PCButtonClick
{
    [MenuButton("PC Button Click", ButtonType.Toggle, Category = "Utility", Order = -1, Notify = false,
        Description = "Lets you click buttons on desktop.")]
    public static void Mod() // this is shit I will make it better
    {
        GorillaTriggerColliderHandIndicator handIndicator = GorillaTagger.Instance.rightHandTriggerCollider
            .GetComponent<
                GorillaTriggerColliderHandIndicator>();

        TransformFollow transformFollow = handIndicator != null
            ? handIndicator.GetComponent<TransformFollow>()
            : null;

        if (!Mouse.current.leftButton.isPressed)
        {
            if (transformFollow != null)
                transformFollow.enabled = true;
            return;
        }

        LayerMask acceptedLayers = 1 << 18;
        

        if (!Physics.Raycast(GameObject.Find("Player Objects/Third Person Camera/Shoulder Camera").GetComponent<Camera>().ScreenPointToRay(Mouse.current.position.ReadValue()), out RaycastHit hit,
                20f, acceptedLayers))
        {
            if (transformFollow != null)
                transformFollow.enabled = true;
            return;
        }

        if (transformFollow != null)
            transformFollow.enabled = false;

        handIndicator.transform.position = hit.point;
    }
}
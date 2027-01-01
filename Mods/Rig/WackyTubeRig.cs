using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static Zenith.Helpers.RigHelper;

namespace Zenith.Mods.Rig
{
    internal class WackyTubeRig
    {
        private static bool tOn;
        private static bool tHeld;
        private static Vector3 tPos;
        private static float tYaw;
        private static float t;
        internal static void Enable()
        {
            bool grip = ControllerInputPoller.instance.leftGrab;
            VRRig rig = GorillaTagger.Instance.offlineVRRig;
            if (grip && !tHeld)
            {
                tOn = !tOn;
                if (tOn)
                {
                    tPos = rig.transform.position;
                    tYaw = rig.transform.eulerAngles.y;
                    t = 0f;
                }
                OfflineVRRigIsEnabled(!tOn);
            }
            tHeld = grip;
            if (!tOn) return;
            t += Time.deltaTime;
            Quaternion rot = Quaternion.Euler(Mathf.Sin(t * 2.2f) * 25f, tYaw, Mathf.Sin(t * 3f) * 40f);
            Vector3 up = rot * Vector3.up;
            Vector3 side = rot * Vector3.right;
            Vector3 fwd = rot * Vector3.forward;
            Vector3 p = tPos + Vector3.up * Mathf.Abs(Mathf.Sin(t * 4f)) * 0.4f;

            rig.transform.position = p;
            rig.transform.rotation = rot;
            rig.head.rigTarget.transform.rotation = rot * Quaternion.Euler(Mathf.Sin(t * 9f) * 25f, 0f, Mathf.Sin(t * 6f) * 35f);

            rig.leftHand.rigTarget.transform.position = p - side * 0.6f + up * (0.3f + Mathf.Sin(t * 11f) * 0.6f) + fwd * Mathf.Cos(t * 7f) * 0.4f;
            rig.rightHand.rigTarget.transform.position = p + side * 0.6f + up * (0.3f + Mathf.Sin(t * 13f) * 0.6f) + fwd * Mathf.Cos(t * 8f) * 0.4f;
            rig.leftHand.rigTarget.transform.rotation = rot * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 15f) * 90f);
            rig.rightHand.rigTarget.transform.rotation = rot * Quaternion.Euler(0f, 0f, Mathf.Cos(t * 15f) * 90f);
        }
    }
}

using Photon.Pun;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Zenith.Core;

namespace Zenith.Beta.Mods;

public class Beta_GliderMods
{
    public static void TransformGlider(Func<int, int, Pose> lI)
    {
        var Il = Main.GetAllType<GliderHoldable>(false);
        for (int i = 0; i < Il.Length; i++)
        {
            var ll = Il[i];
            if (((NetworkView)ll).GetView.Owner == PhotonNetwork.LocalPlayer)
            {
                var II = lI(i, Il.Length);
                ll.transform.SetPositionAndRotation(II.position, II.rotation);
            }
            else
            {
                ((NetworkHoldableObject)ll).OnHover(null, null);
            }
        }
    }
    public static void TransformGlider(Vector3 l, Quaternion I) => TransformGlider((_, __) => new Pose(l, I));
}

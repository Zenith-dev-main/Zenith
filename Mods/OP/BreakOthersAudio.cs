using Photon.Pun;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Zenith.Mods.OP
{
    internal class BreakOthersAudio
    {
        private static float lastsend;

        private static PhotonView pv = GorillaTagger.Instance.myVRRig.GetView;

        internal static void BreakAudio()
        {
            if (PhotonNetwork.InRoom && Time.time >= lastsend + 0.015f)
            {
                lastsend = Time.time;
                pv.RPC("RPC_PlayHandTap", RpcTarget.Others, 111, true, 6560f);
            }
        }
    }
}

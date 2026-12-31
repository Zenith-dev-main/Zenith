using GorillaTagScripts;
using Photon.Pun;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Zenith.Libraries.Notifications;

namespace Zenith.Beta.Beta_Mods
{
    internal class Beta_MBManager
    {
        internal static bool isLocal = false;
        internal static void SpawnPiece(int id, Vector3 pos, Quaternion rot)
        {
            if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)return;
            GameObject findbt = GameObject.Find("Environment Objects/MonkeBlocksRoomPersistent/BuilderTable");
            GameObject bn = GameObject.Find("Environment Objects/MonkeBlocksRoomPersistent/BuilderNetworking");
            if (findbt == null || bn == null) return;
            BuilderTable bt = findbt.GetComponent<BuilderTable>();
            BuilderTableNetworking netw = bn.GetComponent<BuilderTableNetworking>();
            RpcTarget rpct = isLocal ? RpcTarget.MasterClient : RpcTarget.All;
            netw.photonView.RPC("PieceCreatedByShelfRPC", rpct, new object[] { id, bt.CreatePieceId(), BitPackUtils.PackWorldPosForNetwork(pos), BitPackUtils.PackQuaternionForNetwork(rot), 0, (byte)4, 1, PhotonNetwork.LocalPlayer });
        }
    }
}
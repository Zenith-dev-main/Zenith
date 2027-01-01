using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using Photon.Voice.PUN;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Libraries.Notifications;
using static OVRColocationSession;

namespace Zenith.Mods.OP
{
    internal class DeafenServerr
    {
        // encrypted btw, ill de-crpyt once actually officially released out
        internal static void DeafenServ()
        {
            if (PhotonNetwork.InRoom) return;
            for (int Оχ̣1O̖АіО = 0;
            Оχ̣1O̖АіО < 7;
            Оχ̣1O̖АіО++)
            {
                PhotonVoiceNetwork.Instance.Client.OpRaiseEvent(202, new object[]{
            (byte)0,(byte)1,new object[]{
                new Dictionary<byte,object>{
                    {
                        1,255
                    }
                    ,{
                        2,48000
                    }
                    ,{
                        3,2
                    }
                    ,{
                        4,20000
                    }
                    ,{
                        5,30000
                    }
                    ,{
                        10,null
                    }
                    ,{
                        11,(byte)0
                    }
                    ,{
                        12,(byte)Photon.Voice.Codec.AudioOpus
                    }
                }
            }
        }
                , new RaiseEventOptions
                {
                    Receivers = ReceiverGroup.Others
                }
                , new SendOptions
                {
                    Reliability = false,
                    Channel = 0
                }
                );
            }
        }
        private static VRRig? Рјα̈оо;
        internal static void DeafenGun()
        {
            bool еτу̑ѕν̋ = GunLib.AimPressed, trigger = GunLib.SelectPressed;
            if (GunLib.UpdateRigGun(GunLib.AimHand, еτу̑ѕν̋, trigger, ref Рјα̈оо) && Рјα̈оо != null)
            {
                for (int Оχ̣1O̖АіО = 0;
                Оχ̣1O̖АіО < 10;
                Оχ̣1O̖АіО++)
                {
                    PhotonVoiceNetwork.Instance.Client.OpRaiseEvent(202, new object[]{
                (byte)0,(byte)1,new object[]{
                    new Dictionary<byte,object>{
                        {
                            1,255
                        }
                        ,{
                            2,48000
                        }
                        ,{
                            3,2
                        }
                        ,{
                            4,20000
                        }
                        ,{
                            5,30000
                        }
                        ,{
                            10,null
                        }
                        ,{
                            11,(byte)0
                        }
                        ,{
                            12,(byte)Photon.Voice.Codec.AudioOpus
                        }
                    }
                }
            }
                    , new RaiseEventOptions
                    {
                        TargetActors = new int[]{
                    Рјα̈оо.Creator.ActorNumber
                        }
                        ,
                    }
                    , new SendOptions
                    {
                        Reliability = false,
                        Channel = 0
                    }
                    );
                }
            }
        }
    }
}

using Photon.Pun;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Zenith.Beta.Mods;
using Zenith.Core;
using Zenith.Core.Managers;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;
using static Zenith.Beta.Mods.Beta_GliderMods;

namespace Zenith.Others;

// This is where buttons mostly made by "indiecorpse" are, so all these mods are most likely made by "indiecorpse"
// Most of them look AI'ish, but they aren't, they are just nice and polished to look easier for people to understand, and to look neat.
internal class Buttons
{
    #region OP

    [MenuButton("Technical Anti-Ban", ButtonType.Toggle, Category = "OP", Order = 24, runOption = RunOption.Once)]
    public static void Enable_TechAntiBan()
    {
        if (PhotonNetwork.InRoom)
        { Beta_AntiBan.AntiBan(); } 
        else
        { 
            NotifiLib.SendNotificationALL("Please join a room to use 'Technical Anti-Ban'", 5500);
            ButtonManager.SetEnabled("Technical Anti-Ban", false);
        }
    }

    [MenuDisable("Technical Anti-Ban")]
    public static void Disable_TechAntiBan() => PhotonNetwork.Disconnect(); //it makes u leave so anti ban fails, idk a work around thats ez tbh...

    #endregion
    #region Fun

    private static readonly List<Vector3> snakeTrail = new List<Vector3>();
    private static Transform Head => GorillaTagger.Instance.headCollider.transform;

    private static void ResetGliders()
    {
        foreach (GliderHoldable glider in Main.GetAllType<GliderHoldable>(false))
        {
            if (((NetworkView)glider).GetView.Owner == PhotonNetwork.LocalPlayer)
                glider.Respawn();
        }
    }

    [MenuButton("Glider Laser Eyes", ButtonType.Toggle, Category = "Fun", Order = 32, Description = "Fires streams of gliders from your eyes.")]
    public static void GliderLaserEyes()
    {
        TransformGlider((index, count) =>
        {
            float side = index % 2 == 0 ? -0.3f : 0.3f;
            float distance = (Time.time * 15f + index * 20f / count) % 20f;
            Vector3 position = Head.position + Head.right * side + Head.forward * (0.5f + distance);
            return new Pose(position, Head.rotation);
        });
    }
    [MenuDisable("Glider Laser Eyes")]
    public static void DisableGliderLaserEyes() => ResetGliders();

    [MenuButton("Glider Wings", ButtonType.Toggle, Category = "Fun", Order = 33, Description = "Gives you a pair of flapping glider wings.")]
    public static void GliderWings()
    {
        TransformGlider((index, count) =>
        {
            int layer = index / 2 + 1;
            float side = index % 2 == 0 ? -1f : 1f;
            float flap = Mathf.Sin(Time.time * 5f) * layer * 0.2f;
            Quaternion facing = Quaternion.Euler(0f, Head.eulerAngles.y, 0f);
            Vector3 offset = new Vector3(side * layer * 0.6f, flap - 0.2f, -0.5f);
            return new Pose(Head.position + facing * offset, facing);
        });
    }
    [MenuDisable("Glider Wings")]
    public static void DisableGliderWings() => ResetGliders();

    [MenuButton("Glider Tornado", ButtonType.Toggle, Category = "Fun", Order = 34, Description = "Surrounds you with a spinning funnel of gliders.")]
    public static void GliderTornado()
    {
        TransformGlider((index, count) =>
        {
            float height = (Time.time + index * 4f / count) % 4f;
            Quaternion spin = Quaternion.Euler(0f, Time.time * 200f + index * 137f, 0f);
            Vector3 position = Head.position + Vector3.up * (height - 1f) + spin * Vector3.forward * (0.5f + height * 0.5f);
            return new Pose(position, spin * Quaternion.Euler(0f, 90f, 0f));
        });
    }

    [MenuDisable("Glider Tornado")]
    public static void DisableGliderTornado() => ResetGliders();

    [MenuButton("Glider Snake", ButtonType.Toggle, Category = "Fun", Order = 35, Description = "Gliders follow your right hand like a snake.", Controls = "Move your right hand")]
    public static void GliderSnake()
    {
        TransformGlider((index, count) =>
        {
            Vector3 hand = GorillaTagger.Instance.rightHandTransform.position;
            if (index == 0 || snakeTrail.Count == 0)
            {
                snakeTrail.Insert(0, hand);
                if (snakeTrail.Count > count * 10)
                    snakeTrail.RemoveAt(snakeTrail.Count - 1);
            }
            int point = Mathf.Min(index * 10, snakeTrail.Count - 1);
            Vector3 position = snakeTrail[point];
            Vector3 direction = point + 1 < snakeTrail.Count ? position - snakeTrail[point + 1] : Vector3.zero;
            Quaternion rotation = direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction) : Head.rotation;
            return new Pose(position, rotation);
        });
    }
    [MenuDisable("Glider Snake")]
    public static void DisableGliderSnake()
    {
        snakeTrail.Clear();
        ResetGliders();
    }

    [MenuButton("Glider Rain", ButtonType.Toggle, Category = "Fun", Order = 36, Description = "Makes gliders rain down around you.")]
    public static void GliderRain()
    {
        TransformGlider((index, count) =>
        {
            float height = 6f - (Time.time * 4f + index * 1.7f) % 8f;
            Quaternion angle = Quaternion.Euler(0f, index * 137f, 0f);
            Vector3 position = Head.position + angle * Vector3.forward * (1f + index % 5) + Vector3.up * height;
            return new Pose(position, Quaternion.Euler(60f, index * 137f, 0f));
        });
    }

    [MenuDisable("Glider Rain")]
    public static void DisableGliderRain() => ResetGliders();

    #endregion
}

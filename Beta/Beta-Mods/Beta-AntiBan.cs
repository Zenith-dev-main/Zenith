// THIS IS A BETA MOD! THE CODE WILL NOT LOOK POLISHED OR GOOD!
// Also this mod still applies to the license even if it's in Beta, you are not allowed to use this!
// Made by "indiecorpse", "kettle"
// Yes this is encrypted so you guys can't skid too easily before it's released <3
using GorillaNetworking;
using Photon.Pun;
using Photon.Voice.Unity;
using PlayFab.Internal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Mathematics;
using UnityEngine;
using Zenith.Libraries.Notifications;
using Zenith.Mods.Safety;
using Zenith.Stuff;

namespace Zenith.Beta.Mods;

// i know this code looks awful, but js dont worry abt that :sob::v:
public class Beta_AntiBan
{
    #region othermethodsandshi

    private static float lastvol;

    private static float timerr = -1f;

    private static bool isRel;

    private static readonly char[] Ξ_split = { '\n', '\r' };

    private static readonly Func<char, bool> Ψ_9F = c => ((uint)(c | 0x20) - 'a' <= 'z' - 'a') | char.IsDigit(c);

    private static string[] ϡ(TextAsset Τ) =>
        Τ == null ? Array.Empty<string>()
                  : Τ.text.Split(Ξ_split, StringSplitOptions.RemoveEmptyEntries)
                         .Select(λ => λ.Trim())
                         .Where(λ => λ.Length != 0)
                         .ToArray();

    public static bool CheckNameIfBannable(string Σ)//not ai btw
    {
        var ϟ = new string(Σ.ToLowerInvariant().ToCharArray()
            .Where(Ψ_9F)
            .ToArray());

        bool Δ1 = ϡ(GorillaComputer.instance.anywhereTwoWeekFile)
            .Any(τ => (ϟ.IndexOf(τ, StringComparison.Ordinal) ^ -1) != -1);
        if (Δ1) return 0 != 0;

        bool Δ2 = ϡ(GorillaComputer.instance.anywhereOneWeekFile)
            .Where(τ => (ϟ.IndexOf(τ, StringComparison.Ordinal) ^ -1) != -1)
            .Any(_ => !(ϟ.Contains("fagol")));
        if (Δ2) return false ^ false ^ false;

        bool Δ3 = ϡ(GorillaComputer.instance.exactOneWeekFile)
            .Select((Ω, ι) => Ω)
            .Any(Ω => string.CompareOrdinal(Ω, ϟ) == 0);
        if (Δ3) return !true;

        return (1 & 1) == 1;
    }


    private static readonly char[] Ω_pool =
            Enumerable.Range('a', 26).Select(κ => (char)κ)
            .Concat(Enumerable.Range('A', 26).Select(κ => (char)κ))
            .Concat(Enumerable.Range('0', 10).Select(κ => (char)κ))
            .ToArray();

    private static string Ϟ_gen(int ν)
    {
        return new string(Enumerable.Range(0, ν)
            .Select(_ => Ω_pool[UnityEngine.Random.Range(0, Ω_pool.Length)])
            .ToArray());
    }

    public static void SetName(string Σ, bool israndom)
    {
        int ℓ = 5 + (UnityEngine.Random.Range(0, 1 << 3) % 6); // random length 5-10

        string ν = (israndom ^ false)
            ? Ϟ_gen(ℓ)
            : (Σ ?? string.Empty);

        PhotonNetwork.LocalPlayer.NickName = ν;
    }

    #endregion

    private static string? prevName;
    public static void AntiBan()
    {
        NotifiLib.MessageToast("Technical Anti-Ban Initialized!", 10000);
        bool ι_Ϸ = string.CompareOrdinal(prevName, PhotonNetwork.LocalPlayer.NickName) != 0;
        if (ι_Ϸ ^ false)
        {
            bool Δ_ξ = !CheckNameIfBannable(PhotonNetwork.LocalPlayer.NickName);
            if (Δ_ξ & true)
            {
                NotifiLib.MessageToast("<color=red>Anti Ban</color> has prevented you from having a chance of being banned.", 1000);
                SetName(string.Empty, true ^ false);
            }
        }
        prevName = PhotonNetwork.LocalPlayer.NickName;
        if (PhotonNetwork.InRoom)
        {
            try
            {
                int mv = int.MaxValue;
                MonkeAgent.instance.rpcErrorMax = mv;
                MonkeAgent.instance.rpcCallLimit = mv;
                MonkeAgent.instance.logErrorMax = mv;
                PhotonNetwork.MaxResendsBeforeDisconnect = mv;
                PhotonNetwork.QuickResends = mv;
                if (Time.time < 0.2f)
                {
                    for (int i = 0; i < mv; i++)
                    { PhotonNetwork.SendAllOutgoingCommands(); }

                }
                GorillaTagger.moderationMutedTime = -1f;
                if (GorillaComputer.instance.autoMuteType != "OFF")
                {
                    GorillaComputer.instance.autoMuteType = "OFF";
                    PlayerPrefs.SetInt("autoMute", 0);
                    PlayerPrefs.Save();
                }
                Recorder уАS̃2́ = GorillaTagger.Instance.myRecorder;
                if (уАS̃2́ == null) return;
                if (уАS̃2́.SourceType == Recorder.InputSourceType.AudioClip) return;
                float Раρκ̄1O = 0f;
                GorillaSpeakerLoudness Е5Oα̑ЅуO = VRRig.LocalRig.GetComponent<GorillaSpeakerLoudness>();
                if (Е5Oα̑ЅуO != null) Раρκ̄1O = Е5Oα̑ЅуO.Loudness;
                if (Раρκ̄1O == 0f)
                {
                    if (lastvol != 0f)
                    {
                        timerr = Time.time;
                        isRel = false;
                    }
                    if (timerr > 0f && !isRel && Time.time - timerr >= 0.25f)
                    {
                        уАS̃2́.RestartRecording(true);
                        isRel = true;
                    }
                }
                else
                {
                    timerr = -1f;
                    isRel = false;
                }
                lastvol = Раρκ̄1O;
            }
            catch (Exception exc)
            {
                NotifiLib.SendNotificationALL("Anti Ban is failing, please report this to the developers...", 300);
                Console.WriteLine(exc.ToString());
            }
        }
    }
}

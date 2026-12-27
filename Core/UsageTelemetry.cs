// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using Zenith.Core.Managers;
using Zenith.Libraries.Notifications;
using Zenith.Stuff;

namespace Zenith.Core;

internal sealed class UsageTelemetry : MonoBehaviour
{
    internal const string Revision = "usage-v2", Channel = "preview";
    private const string Endpoint = "https://www.zenith-menu.org/api/v1/telemetry/";
    private static UsageTelemetry? instance;
    internal static bool Enabled { get; private set; }
    internal static bool ConsentOpen { get; private set; }
    internal static int ConsentPage { get; private set; }
    internal static string State { get; private set; } = "Off";
    private string? token;
    private Coroutine? reporting;
    private UnityWebRequest? current;
    private bool started, ended;
    private int sequence;
    private bool preferenceSaved = true;
    private string choice = "off";
    private static bool NoticePending;
    private readonly System.Random jitter = new();
    private static string SavePath => Path.Combine(FileManager.RootFolder,"usage-consent.json");

    [Serializable]
    private sealed class Preference
    {
        public bool Allowed;
        public string Revision = "";
        public string Choice = "";
        public string UpdatedAt = "";
        public bool NoticeSeen;
    }
    private void Awake()
    {
        instance=this;Enabled=false;ConsentOpen=false;NoticePending=false;State="Off";
        try
        {
            long length=new FileInfo(SavePath).Length;
            if(length>1024)State="Off: saved choice could not be read";
            else
            {
                var saved=JsonUtility.FromJson<Preference>(File.ReadAllText(SavePath));
                Enabled=saved!=null&&saved.Allowed&&saved.Choice!="off"&&(saved.Revision==Revision||saved.Revision=="usage-v1");
                choice=saved?.Choice is "default" or "on" or "off"?saved.Choice:saved?.Allowed==true?"on":"off";
                NoticePending=Enabled&&(saved!.Revision!=Revision||!saved.NoticeSeen);
                if(Enabled&&saved!.Revision!=Revision)Save(true);
            }
        }
        catch(FileNotFoundException){DefaultOn();}
        catch(DirectoryNotFoundException){DefaultOn();}
        catch{State="Off: saved choice could not be read";}
        if(Enabled)Begin();
    }
    private void DefaultOn()
    {
        Enabled=true;NoticePending=true;choice="default";Save(true);
    }
    private IEnumerator Start()
    {
        yield return null;
        if(Enabled&&NoticePending)NotifiLib.SendNotificationALL("Usage Statistics is ON. Settings > Network & Privacy > Usage Statistics to turn it off.",8000);
    }
    internal static void ShowNotice()
    {
        if(!NoticePending)return;
        NoticePending=false;Open();if(instance!=null)instance.Save(instance.choice!="off");
    }
    internal static void Open()
    {
        Main.CloseFlowColors();Main.CloseJarvisControls();Main.ClosePosition();Main.CloseSoundboardControl();DesignStore.Blur();SearchManager.Close();
        ConsentPage=0;ConsentOpen=true;Main.RequestRefresh();
    }
    internal static void Close(){ConsentOpen=false;Main.RequestRefresh();}
    internal static void Page(){ConsentPage=1-ConsentPage;Main.RequestRefresh();}
    internal static void Accept()
    {
        if(!ConsentOpen||ConsentPage!=1||instance==null)return;
        Enabled=true;instance.choice="on";instance.Save(true);instance.Begin();Close();
    }
    internal static void Disable()
    {
        Enabled=false;ConsentOpen=false;NoticePending=false;
        if(instance!=null)
        {
            instance.choice="off";instance.Save(false);instance.StopReporting();
            string? old=instance.token;instance.token=null;instance.started=false;
            if(old!=null)instance.StartCoroutine(instance.Withdraw(old));
        }
        SetState("Off: no more reports. Server removal requested if a session exists.");
    }
    internal static void Retry(){if(Enabled&&instance!=null)instance.Begin();}
    private void Save(bool allowed)
    {
        try
        {
            Directory.CreateDirectory(FileManager.RootFolder);string temp=SavePath+".tmp";
            File.WriteAllText(temp,JsonUtility.ToJson(new Preference{Allowed=allowed,Revision=Revision,Choice=choice,UpdatedAt=DateTime.UtcNow.ToString("O"),NoticeSeen=!NoticePending}),new UTF8Encoding(false));
            if(File.Exists(SavePath))File.Replace(temp,SavePath,null);else File.Move(temp,SavePath);
            preferenceSaved=true;
        }
        catch{preferenceSaved=false;SetState(allowed?"On for this run; preference could not be saved":"Stopped for this run. Could not save OFF; set Allowed to false in usage-consent.json before next launch.");}
    }
    private static void SetState(string state){State=state+(instance?.preferenceSaved==false?" (Choice could not be saved; check usage-consent.json before next launch.)":"");Main.RequestRefresh();}
    private void Begin()
    {
        if(reporting!=null||!Enabled)return;
        ended=false;SetState("On: reporting starts shortly. Stop / Remove opts out");reporting=StartCoroutine(Report());
    }
    private void StopReporting()
    {
        if(reporting!=null){StopCoroutine(reporting);reporting=null;}
        if(current!=null){current.Abort();current.Dispose();current=null;}
    }
    private static string Secret()
    {
        var bytes=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);
        return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
    }
    private UnityWebRequest Request(string action,string method,string secret,string? body)
    {
        var request=new UnityWebRequest(Endpoint+action,method){timeout=5,downloadHandler=new DownloadHandlerBuffer(),redirectLimit=0};
        request.SetRequestHeader("Authorization","Bearer "+secret);
        if(body!=null){request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));request.SetRequestHeader("Content-Type","application/json");}
        return request;
    }
    private IEnumerator Report()
    {
        float delay=10,backoff=30;
        while(Enabled)
        {
            if(delay>0)yield return new WaitForSecondsRealtime(delay);
            if(!Enabled)break;
            if(token==null){token=Secret();started=false;sequence=0;}
            string secret=token;
            var payload=started?new JObject{["sequence"]=sequence+1}:new JObject{["version"]=Constantss.Version,["channel"]=Channel,["noticeRevision"]=Revision};
            current=Request(started?"heartbeat":"session","POST",secret,payload.ToString(Newtonsoft.Json.Formatting.None));
            var operation=current.SendWebRequest();yield return operation;
            if(!Enabled||token!=secret){current?.Dispose();current=null;break;}
            long code=current.responseCode;JObject? data=null;
            try{if(current.downloadHandler.text.Length<=4096)data=JObject.Parse(current.downloadHandler.text)["data"] as JObject;}catch{}
            string reason=(string?)data?["reason"]??"unavailable";
            string? retry=current.GetResponseHeader("Retry-After");current.Dispose();current=null;
            if(code==200&&data?["accepted"]?.Value<bool>()==true)
            {
                if(started)sequence++;else started=true;
                backoff=30;delay=60+jitter.Next(-5,6);SetState("Sharing optional session statistics");continue;
            }
            if(code==401){token=null;started=false;delay=30;continue;}
            if(code==409||code==400||code==415)
            {
                Enabled=false;token=null;SetState("Off: update Zenith to review the current statistics disclosure");break;
            }
            if(code==403){SetState(reason=="unsupported_version"?"On, but this build is not enabled on the service":"On, but reporting is disabled by the service");break;}
            delay=code==429&&int.TryParse(retry,out var seconds)?Mathf.Clamp(seconds,30,600):backoff;
            delay+=jitter.Next(0,10);backoff=Mathf.Min(600,backoff*2);SetState("On: service unavailable; retrying later");
        }
        reporting=null;
    }
    private IEnumerator Withdraw(string secret)
    {
        using var request=Request("session","DELETE",secret,null);yield return request.SendWebRequest();
        if(!Enabled)SetState(request.responseCode==204?"Off: current server session removed":"Off: server removal could not be confirmed. Raw reports age out after 24 hours with hourly cleanup.");
    }
    private void End()
    {
        if(ended||token==null)return;ended=true;string secret=token;token=null;StopReporting();
        var request=Request("end","POST",secret,"{}");request.timeout=2;
        try{request.SendWebRequest().completed+=_=>request.Dispose();}catch{request.Dispose();}
    }
    private void OnApplicationQuit()=>End();
    private void OnDestroy(){End();StopReporting();if(instance==this)instance=null;}
}

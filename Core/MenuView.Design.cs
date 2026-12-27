// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using UnityEngine.UI;
using static Zenith.Core.Managers.MenuButtonCollider;

namespace Zenith.Core;

internal sealed partial class MenuView
{
    private MenuSurface? studioPanel;
    private Text? studioMessage;
    private void StudioControls()
    {
        if(studioPanel==null){studioPanel=Surface("Design Studio",new Rect(880,0,650,1120));studioMessage=Caption("Design Studio Status",new Rect(902,930,606,160));}
        studioPanel.enabled=DesignStore.Open;studioMessage!.enabled=DesignStore.Open;
        if(!DesignStore.Open)return;
        studioPanel.Style(22,new Color(.09f,.08f,.13f),new Color(.09f,.08f,.13f),Color.white,0);
        void Row(int row,string text,Action? action)=>Button(new Rect(904,90+row*83,602,72),text,action,Style.Editor);
        void Pair(int row,string a,Action? first,string b,Action? second){Button(new Rect(904,90+row*83,294,72),a,first,Style.Editor);Button(new Rect(1212,90+row*83,294,72),b,second,Style.Editor);}
        Button(new Rect(904,12,602,62),"Design Studio / "+DesignStore.Sections[DesignStore.Page],()=>DesignStore.ChangePage(1),Style.Editor);
        Pair(0,"< Section",()=>DesignStore.ChangePage(-1),"Section >",()=>DesignStore.ChangePage(1));
        if(DesignStore.Page==0)
        {
            Row(1,MenuDesigns.Current.Name,()=>DesignStore.Select(1));
            Pair(2,"< Design",()=>DesignStore.Select(-1),"Design >",()=>DesignStore.Select(1));
            Pair(3,"New / Duplicate",()=>DesignStore.Begin(true),"Edit / Rename",()=>DesignStore.Begin(false));
            Pair(4,"Delete",DesignStore.Delete,"Export JSON",DesignStore.Export);
            Row(5,DesignStore.Imports.Length==0?"Rescan Imports":"Import: "+Path.GetFileName(DesignStore.Imports[DesignStore.ImportIndex]),()=>{if(DesignStore.Imports.Length==0)DesignStore.ReloadImports();else DesignStore.ImportIndex=(DesignStore.ImportIndex+1)%DesignStore.Imports.Length;Main.RequestRefresh();});
            Pair(6,"Rescan",DesignStore.ReloadImports,"Import JSON",DesignStore.Import);
            Pair(7,"Reset to OG",DesignStore.ResetOG,"Close Studio",DesignStore.Close);
            Pair(8,"Save Draft",DesignStore.Draft==null?null:DesignStore.Save,"Cancel Draft",DesignStore.Draft==null?null:DesignStore.Cancel);
        }
        else if(DesignStore.Draft==null)Row(2,"Create an Editable Copy",()=>DesignStore.Begin(false));
        else
        {
            string path=DesignStore.CurrentField;string value=DesignStore.Draft.Data.SelectToken(path)?.ToString()??"inherit";
            Row(1,path,()=>DesignStore.ChangeField(1));
            Pair(2,"< Field",()=>DesignStore.ChangeField(-1),"Field >",()=>DesignStore.ChangeField(1));
            Row(3,value.Length==0?"Edit value":value,DesignStore.Edit);
            Pair(4,"−",()=>DesignStore.Adjust(-1),"+",()=>DesignStore.Adjust(1));
            Pair(5,DesignStore.Fine?"Fine Steps: ON":"Fine Steps: OFF",()=>{DesignStore.Fine=!DesignStore.Fine;Main.RequestRefresh();},"Reset Value",DesignStore.ResetField);
            if(DesignStore.Page==8)Pair(6,"Add Decoration",()=>DesignStore.Decoration(1),"Remove Decoration",()=>DesignStore.Decoration(-1));
            else Pair(6,"Reset Section",DesignStore.ResetSection,"Reset Design",DesignStore.ResetAll);
            Pair(7,"Save Design",DesignStore.Save,"Cancel",DesignStore.Cancel);
            Pair(8,"Export JSON",DesignStore.Export,"Library",()=>{DesignStore.Page=0;Main.RequestRefresh();});
        }
        MenuWidgets.SetLabel(studioMessage,DesignStore.Message+"\nJSON: Zenith/Designs/Imports and Exports",26,false,Color.white);
    }
}

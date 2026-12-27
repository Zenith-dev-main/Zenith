// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

using UnityEngine;
using Zenith.Core.Managers;
using static Zenith.Core.MenuWidgets;
using static Zenith.Core.Managers.MenuButtonCollider;

namespace Zenith.Core;

internal sealed partial class MenuView
{
    private void UsageConsent()
    {
        if(studioPanel!=null)studioPanel.enabled=false;if(studioMessage!=null)studioMessage.enabled=false;
        KeyboardVisible=false;keyboard.enabled=keyboardTitle.enabled=keyboardQuery.enabled=false;
        divider.enabled=rightDivider.enabled=categoryLabel.enabled=false;
        if(colorPreview!=null)colorPreview.enabled=false;
        SetPlayerVisible(false);SetJarvisVisible(false);
        panel.Style(40,new Color(.05f,.04f,.08f),new Color(.05f,.04f,.08f),Color.white,0);
        Place(panel.rectTransform,new Rect(86,116,652,874));
        title.enabled=info.enabled=empty.enabled=true;
        Place(title.rectTransform,new Rect(116,140,592,106));SetLabel(title,"Optional Usage Statistics",43,true,Color.white);
        Place(info.rectTransform,new Rect(116,245,592,50));SetLabel(info,(UsageTelemetry.Enabled?"ON":"OFF")+" | Details "+(UsageTelemetry.ConsentPage+1)+" / 2",25,false,Color.white);
        Place(empty.rectTransform,new Rect(122,310,580,405));
        string text=UsageTelemetry.ConsentPage==0
            ? "Reporting is ON by default when no saved choice exists. Existing saved opt-outs stay OFF.\n\nShare a short-lived menu session, version and build channel so the website can show approximate activity. Reports are sent about once a minute.\n\nNo player names, account IDs, room codes, hardware IDs, microphone data, Jarvis text or mod-use history."
            : "Raw reports are removed after 24 hours by hourly cleanup. A temporary token hash is kept for 24 hours after stopping to block delayed requests. Aggregate history remains. Hosting providers process network traffic.\n\nYou can stop and request removal here. No account is needed. Reports never affect gameplay.\n\n"+UsageTelemetry.State;
        SetLabel(empty,text,27,false,Color.white);
        Button(new Rect(122,730,280,62),"Privacy details",()=>Application.OpenURL("https://www.zenith-menu.org/privacy"),Style.Editor);
        Button(new Rect(422,730,280,62),"Retry connection",UsageTelemetry.Enabled?UsageTelemetry.Retry:null,Style.Editor);
        Button(new Rect(122,808,580,62),UsageTelemetry.ConsentPage==0?"Next: retention and choice":"Previous: what is reported",UsageTelemetry.Page,Style.Editor);
        Button(new Rect(122,884,280,68),UsageTelemetry.Enabled?"Stop / Remove":UsageTelemetry.ConsentPage==1?"Turn On":"Keep Off",UsageTelemetry.Enabled?UsageTelemetry.Disable:UsageTelemetry.ConsentPage==1?UsageTelemetry.Accept:UsageTelemetry.Disable,Style.Editor);
        Button(new Rect(422,884,280,68),UsageTelemetry.Enabled?"Keep On / Back":"Back",UsageTelemetry.Close,Style.Editor);
        for(int i=used;i<buttons.Count;i++)if(buttons[i].gameObject.activeSelf)buttons[i].gameObject.SetActive(false);
        body.Refresh(false,false);
    }
}

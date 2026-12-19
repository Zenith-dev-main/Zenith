// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
//
// This file is part of Zenith.
// ChudOS is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License version 3,
// as published by the Free Software Foundation.
//
// ChudOS is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with Zenith. If not, see <https://www.gnu.org/licenses/>.

using UnityEngine;
using Zenith.Core.Managers;
using Zenith.Libraries;
using Zenith.Mods.Settings;

namespace Zenith.Mods.Rig;

internal class GhostMonke : RigBehaviour
{
    private readonly FaceButtonGate GhostInput = new(), InvisInput = new();
    private bool ghost, invisible;
    private Vector3 frozenPosition, visiblePosition;

    protected override void OnEnable()
    {
        visiblePosition = RigRuntime.RigPosition;
        GhostInput.Reset();
        InvisInput.Reset();
    }

    protected override void Update()
    {
        Refresh();
        if (!ghost && !invisible) visiblePosition = RigRuntime.RigPosition;
        bool wand = ControllerSettings.WandMode;
        bool primary = InputLib.RightControllerAButton;
        bool secondary = InputLib.RightControllerBButton;
        bool ready = ControllerInputPoller.instance != null && !Core.Main.IsMenuOpen && !Core.Main.TextInputActive;
        int mode = wand ? 1 : 0;
        bool changed = false;
        if (GhostInput.Tick(wand ? primary || secondary : primary, ready && Selected("Ghost Monke"), mode))
        {
            ghost = !ghost;
            if (ghost) frozenPosition = invisible ? visiblePosition : RigRuntime.RigPosition;
            changed = true;
        }
        if (InvisInput.Tick(wand ? primary || secondary : secondary, ready && Selected("Invis Monke"), mode))
        {
            if (!invisible && !ghost) visiblePosition = RigRuntime.RigPosition;
            invisible = !invisible;
            changed = true;
        }
        if (changed) Apply();
    }

    internal void Refresh()
    {
        bool changed = false;
        if (ghost && !Selected("Ghost Monke")) { ghost = false; changed = true; }
        if (invisible && !Selected("Invis Monke")) { invisible = false; changed = true; }
        if (changed) Apply();
    }

    private static bool Selected(string name) => ButtonManager.GetButton(name)?.Enabled == true;

    private void Apply()
    {
        if (invisible) RigRuntime.ToggleRig(false, new Vector3(999f, 999f, 999f));
        else if (ghost) RigRuntime.ToggleRig(false, frozenPosition);
        else RigRuntime.RestorePose();
    }

    protected override void OnDisable()
    {
        ghost = invisible = false;
        GhostInput.Reset();
        InvisInput.Reset();
        RigRuntime.RestorePose();
    }
}

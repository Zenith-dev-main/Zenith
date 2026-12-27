// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

// under the terms of the GNU General Public License version 3,





// GNU General Public License for more details.

// You should have received a copy of the GNU General Public License
// along with Zenith. If not, see <https://www.gnu.org/licenses/>.

using Zenith.Libraries;

namespace Zenith.Mods.Rig;

internal sealed class LookAtGun : RigBehaviour
{
    private VRRig? target;
    private bool looking;

    protected override void LateUpdate()
    {
        if (GunLib.UpdateRigGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, ref target) && target != null)
        {
            VRRig.LocalRig.head.rigTarget.LookAt(target.head.rigTarget);
            looking = true;
        }
        else if (looking) { RigRuntime.RestorePose(); looking = false; }
    }

    protected override void OnDisable()
    {
        target = null;
        looking = false;
        GunLib.Hide();
    }
}

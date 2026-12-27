// Part of Zenith, a ChudAI product.
// Copyright (C) 2026 Astra
// SPDX-License-Identifier: GPL-3.0-only

// under the terms of the GNU General Public License version 3,





// GNU General Public License for more details.

// You should have received a copy of the GNU General Public License
// along with Zenith. If not, see <https://www.gnu.org/licenses/>.

using Zenith.Stuff;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Zenith.Mods.Rig;

public static class EvolvingCosmeticMenu
{
    [MenuButton("Evolving Cosmetic", ButtonType.Press, Category = "Rig", Order = 17, Description = "Manage stages, local age and stage cycling for your worn evolving cosmetics")]
    public static void Open()
    {
        Zenith.Core.Main main = Object.FindFirstObjectByType<Zenith.Core.Main>();
        if (main == null) return;
        EvolvingCosmeticManager manager = main.GetComponent<EvolvingCosmeticManager>() ?? main.gameObject.AddComponent<EvolvingCosmeticManager>();
        manager.Open();
    }
}

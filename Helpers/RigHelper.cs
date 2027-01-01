using System;
using System.Collections.Generic;
using System.Text;

namespace Zenith.Helpers
{
    internal class RigHelper
    {
        internal static void OfflineVRRigIsEnabled(bool gh) => GorillaTagger.Instance.offlineVRRig.enabled = gh;
    }
}

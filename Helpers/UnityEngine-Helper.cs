using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Zenith.Helpers
{
    internal class UnityEngine_Helper
    {
        internal static Vector3 RandomVector3(float min = -1f, float max = 1f)
        {
            return
                new Vector3(UnityEngine.Random.Range(min, max), UnityEngine.Random.Range(min, max), UnityEngine.Random.Range(min, max));
        }

        internal static Quaternion RandomQuaternion()
        {
            return
                UnityEngine.Random.rotation;
        }

        internal static Quaternion QuatIdentity = Quaternion.identity;
    }
}

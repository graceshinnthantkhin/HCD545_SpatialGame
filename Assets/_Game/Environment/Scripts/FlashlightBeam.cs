using System.Collections.Generic;
using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// Put this on the flashlight's Spot Light (Member A's flashlight prefab).
    /// <see cref="FlashlightReveal"/> objects use it to know where the beam points.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlashlightBeam : MonoBehaviour
    {
        static readonly List<FlashlightBeam> s_Active = new List<FlashlightBeam>();

        /// <summary>All enabled flashlight beams in the scene.</summary>
        public static IReadOnlyList<FlashlightBeam> Active => s_Active;

        public Light Light { get; private set; }

        /// <summary>True when the beam is switched on and has some brightness.</summary>
        public bool IsLit => isActiveAndEnabled && Light.enabled && Light.intensity > 0.01f;

        void Awake() => Light = GetComponent<Light>();
        void OnEnable() => s_Active.Add(this);
        void OnDisable() => s_Active.Remove(this);
    }
}

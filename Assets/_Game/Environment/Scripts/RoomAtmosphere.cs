using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// Horror atmosphere for the room: thick dark fog that swallows the flashlight beam.
    /// Sits on the Room root, so the fog comes with the prefab into any scene.
    ///
    /// Note for builds: Unity strips fog shaders unless a scene uses fog when building.
    /// Either turn fog on in VRMainScene's Lighting window (Environment → Fog) or set
    /// Project Settings → Graphics → Fog Modes to Custom with Exponential ticked.
    /// </summary>
    [ExecuteAlways]
    public class RoomAtmosphere : MonoBehaviour
    {
        [SerializeField] bool fog = true;
        [SerializeField] Color fogColor = new Color(0.015f, 0.016f, 0.02f);
        [SerializeField, Range(0f, 1f)] float fogDensity = 0.16f;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        public void Apply()
        {
            RenderSettings.fog = fog;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
        }
    }
}

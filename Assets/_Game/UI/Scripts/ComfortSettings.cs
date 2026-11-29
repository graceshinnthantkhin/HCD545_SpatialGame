using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace LightsOut.UI
{
    /// <summary>
    /// Comfort defaults for the whole rig: teleport instead of smooth movement, snap turn instead of
    /// smooth turn, a vignette during any rig movement, and a seated/standing height offset.
    /// Seated raises the view by m_SeatedHeightOffset so a seated player sees the room at standing
    /// height and can reach the high shelf. The choice is remembered between sessions.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ComfortSettings : MonoBehaviour
    {
        const string SeatedPrefKey = "LightsOut.Seated";

        [SerializeField] bool m_TeleportOnly = true;
        [SerializeField] bool m_SnapTurn = true;
        [SerializeField] float m_SnapTurnDegrees = 45f;
        [SerializeField] bool m_Vignette = true;
        [SerializeField] Material m_VignetteMaterial;

        [Tooltip("Metres added to the view height when seated.")]
        [SerializeField] float m_SeatedHeightOffset = 0.45f;

        XROrigin m_Origin;
        float m_BaseFloorOffsetY;
        float m_BaseCameraYOffset;
        ComfortVignette m_VignetteInstance;

        void Start()
        {
            m_Origin = XRRig.Origin;
            if (!m_Origin)
            {
                Debug.LogWarning("[Comfort] No XR Origin in the scene; comfort settings not applied.");
                return;
            }

            if (m_Origin.CameraFloorOffsetObject)
                m_BaseFloorOffsetY = m_Origin.CameraFloorOffsetObject.transform.localPosition.y;
            m_BaseCameraYOffset = m_Origin.CameraYOffset;

            ApplyLocomotion();
            ApplyVignette();
            SetSeated(PlayerPrefs.GetInt(SeatedPrefKey, 0) == 1, log: false);
        }

        void ApplyLocomotion()
        {
            foreach (var manager in m_Origin.GetComponentsInChildren<ControllerInputActionManager>(true))
            {
                manager.smoothMotionEnabled = !m_TeleportOnly;
                manager.smoothTurnEnabled = !m_SnapTurn;
            }

            foreach (var snap in m_Origin.GetComponentsInChildren<SnapTurnProvider>(true))
            {
                snap.enabled = m_SnapTurn;
                snap.turnAmount = m_SnapTurnDegrees;
            }

            foreach (var smooth in m_Origin.GetComponentsInChildren<ContinuousTurnProvider>(true))
                smooth.enabled = !m_SnapTurn;

            foreach (var teleport in m_Origin.GetComponentsInChildren<TeleportationProvider>(true))
                teleport.enabled = true;
        }

        void ApplyVignette()
        {
            var cam = m_Origin.Camera;
            if (!cam) return;
            m_VignetteInstance = cam.GetComponent<ComfortVignette>();
            if (!m_VignetteInstance) m_VignetteInstance = cam.gameObject.AddComponent<ComfortVignette>();
            m_VignetteInstance.Init(m_VignetteMaterial, m_Origin.transform);
            m_VignetteInstance.enabled = m_Vignette;
        }

        public void SetSeated(bool seated) => SetSeated(seated, log: true);

        void SetSeated(bool seated, bool log)
        {
            if (m_Origin)
            {
                float extra = seated ? m_SeatedHeightOffset : 0f;
                if (m_Origin.CurrentTrackingOriginMode == UnityEngine.XR.TrackingOriginModeFlags.Device)
                {
                    m_Origin.CameraYOffset = m_BaseCameraYOffset + extra;
                }
                else if (m_Origin.CameraFloorOffsetObject)
                {
                    var t = m_Origin.CameraFloorOffsetObject.transform;
                    var p = t.localPosition;
                    p.y = m_BaseFloorOffsetY + extra;
                    t.localPosition = p;
                }
            }

            PlayerPrefs.SetInt(SeatedPrefKey, seated ? 1 : 0);
            GameUIBridge.SetSeatedInternal(seated);
            if (log) TestSessionLogger.Log("seated", seated ? "seated" : "standing");
        }

        public void SetVignette(bool on)
        {
            m_Vignette = on;
            if (m_VignetteInstance) m_VignetteInstance.enabled = on;
        }
    }
}

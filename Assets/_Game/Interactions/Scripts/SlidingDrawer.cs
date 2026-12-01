using LightsOut.UI;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightsOut.Interactions
{
    /// <summary>
    /// Physical sliding drawer in the nightstand that conceals one of the 3 fuses.
    /// Grab the handle with either a Quest 3 controller or bare hand and pull along local +Z
    /// (toward the player) to open and reveal the hidden fuse inside.
    /// </summary>
    public class SlidingDrawer : MonoBehaviour
    {
        [Header("Parts")]
        [SerializeField] private Transform drawerTray;
        [SerializeField] private XRSimpleInteractable handleInteractable;
        [SerializeField] private FuseItem hiddenFuse;

        [Header("Slide Range (Local Z)")]
        [SerializeField] private float closedZ = 0f;
        [SerializeField] private float openZ = 0.34f;
        [SerializeField, Tooltip("Minimum opening (m) before the hidden fuse becomes grabbable.")]
        private float revealThreshold = 0.12f;
        [SerializeField] private float hapticStepMeters = 0.055f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip slideTickClip;

        public float OpenAmount => Mathf.InverseLerp(closedZ, openZ, m_CurrentZ);

        private IXRSelectInteractor m_ActiveInteractor;
        private float m_GrabStartInteractorZ;
        private float m_GrabStartDrawerZ;
        private float m_CurrentZ;
        private float m_LastHapticZ;

        private void Awake()
        {
            if (!drawerTray) drawerTray = transform;
            m_CurrentZ = closedZ;
            m_LastHapticZ = closedZ;

            if (!audioSource)
            {
                audioSource = GetComponent<AudioSource>();
                if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
                audioSource.minDistance = 0.2f;
                audioSource.maxDistance = 4f;
            }
        }

        private void OnEnable()
        {
            if (handleInteractable)
            {
                handleInteractable.selectEntered.AddListener(OnHandleGrabbed);
                handleInteractable.selectExited.AddListener(OnHandleReleased);
            }
            ApplyPosition(m_CurrentZ);
        }

        private void OnDisable()
        {
            if (handleInteractable)
            {
                handleInteractable.selectEntered.RemoveListener(OnHandleGrabbed);
                handleInteractable.selectExited.RemoveListener(OnHandleReleased);
            }
            m_ActiveInteractor = null;
        }

        private void OnHandleGrabbed(SelectEnterEventArgs args)
        {
            if (GameUIBridge.IsPaused) return;
            m_ActiveInteractor = args.interactorObject;
            Vector3 localHand = transform.InverseTransformPoint(m_ActiveInteractor.GetAttachTransform(handleInteractable).position);
            m_GrabStartInteractorZ = localHand.z;
            m_GrabStartDrawerZ = m_CurrentZ;
        }

        private void OnHandleReleased(SelectExitEventArgs args)
        {
            if (m_ActiveInteractor == args.interactorObject)
                m_ActiveInteractor = null;
        }

        private void Update()
        {
            if (GameUIBridge.IsPaused || m_ActiveInteractor == null || !handleInteractable) return;

            Transform attach = m_ActiveInteractor.GetAttachTransform(handleInteractable);
            if (!attach) return;

            Vector3 localHand = transform.InverseTransformPoint(attach.position);
            float deltaZ = localHand.z - m_GrabStartInteractorZ;
            float targetZ = Mathf.Clamp(m_GrabStartDrawerZ + deltaZ, closedZ, openZ);

            // Smooth slightly to remove hand-tracking jitter
            float nextZ = Mathf.Lerp(m_CurrentZ, targetZ, 1f - Mathf.Exp(-24f * Time.deltaTime));
            ApplyPosition(nextZ);

            if (Mathf.Abs(m_CurrentZ - m_LastHapticZ) >= hapticStepMeters)
            {
                m_LastHapticZ = m_CurrentZ;
                InteractableFeedback.SendHaptics(m_ActiveInteractor, 0.18f, 0.03f);
                var clip = slideTickClip ? slideTickClip : ProceduralSfx.DrawerTick;
                if (audioSource && clip) audioSource.PlayOneShot(clip, 0.35f);
            }
        }

        private void ApplyPosition(float z)
        {
            m_CurrentZ = Mathf.Clamp(z, closedZ, openZ);
            if (drawerTray)
            {
                Vector3 lp = drawerTray.localPosition;
                lp.z = m_CurrentZ;
                drawerTray.localPosition = lp;
            }

            if (hiddenFuse)
            {
                hiddenFuse.SetHiddenInDrawer(m_CurrentZ < revealThreshold);
            }
        }

        public void AssignHiddenFuse(FuseItem fuse)
        {
            hiddenFuse = fuse;
            ApplyPosition(m_CurrentZ);
        }
    }
}

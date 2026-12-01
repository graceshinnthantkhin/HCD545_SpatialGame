using LightsOut.Environment;
using LightsOut.UI;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightsOut.Interactions
{
    /// <summary>
    /// Collectible fuse for Lights Out.
    /// - Works with direct grab AND ray / near-far grab (for the high shelf fuse).
    /// - Emits a 3D spatial electric hum via Member B's <see cref="SpatialAudioEmitter"/>
    ///   (with a procedural 60 Hz hum fallback if no clip is assigned).
    /// - Automatically respawns at its spawn point if dropped out of bounds or left out of reach.
    /// - Supports starting hidden inside the sliding drawer and detaching cleanly on first grab.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    [RequireComponent(typeof(Rigidbody))]
    public class FuseItem : MonoBehaviour
    {
        [Header("Identification")]
        [SerializeField] private string fuseId = "Fuse";

        [Header("Respawn Safety")]
        [SerializeField] private float minAllowedY = -0.25f;
        [SerializeField] private float maxRoomRadius = 1.65f;
        [SerializeField, Tooltip("If dropped on the floor far from the player, respawn after this many seconds.")]
        private float outOfReachRespawnDelay = 6f;
        [SerializeField] private float outOfReachDistance = 1.35f;

        [Header("Spatial Hum")]
        [SerializeField] private AudioSource humAudioSource;
        [SerializeField] private SpatialAudioEmitter spatialEmitter;

        public string FuseId => fuseId;
        public bool IsSocketed { get; private set; }
        public bool IsGrabbed => m_Grab && m_Grab.isSelected;

        private XRGrabInteractable m_Grab;
        private Rigidbody m_Rb;
        private Collider[] m_Colliders;
        private Vector3 m_SpawnPos;
        private Quaternion m_SpawnRot;
        private Transform m_InitialParent;
        private Vector3 m_InitialLocalPos;
        private Quaternion m_InitialLocalRot;
        private bool m_DetachedFromDrawer;
        private bool m_LockedInDrawer;
        private float m_OutOfReachTimer;

        private void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Rb = GetComponent<Rigidbody>();
            m_Colliders = GetComponentsInChildren<Collider>(true);

            m_SpawnPos = transform.position;
            m_SpawnRot = transform.rotation;
            m_InitialParent = transform.parent;
            m_InitialLocalPos = transform.localPosition;
            m_InitialLocalRot = transform.localRotation;

            // Ensure procedural spatial hum plays if Member B hasn't dropped in a custom clip yet
            if (!humAudioSource) humAudioSource = GetComponent<AudioSource>();
            if (!spatialEmitter) spatialEmitter = GetComponent<SpatialAudioEmitter>();
            if (humAudioSource && !humAudioSource.clip)
            {
                humAudioSource.clip = ProceduralSfx.FuseHum;
            }
        }

        private void OnEnable()
        {
            if (m_Grab)
            {
                m_Grab.selectEntered.AddListener(OnSelectEntered);
                m_Grab.selectExited.AddListener(OnSelectExited);
            }
        }

        private void OnDisable()
        {
            if (m_Grab)
            {
                m_Grab.selectEntered.RemoveListener(OnSelectEntered);
                m_Grab.selectExited.RemoveListener(OnSelectExited);
            }
        }

        /// <summary>
        /// Called by <see cref="SlidingDrawer"/> while the drawer is closed so the player must
        /// open the drawer before grabbing or ray-grabbing the hidden fuse.
        /// </summary>
        public void SetHiddenInDrawer(bool hidden)
        {
            if (m_DetachedFromDrawer || IsSocketed) return;
            m_LockedInDrawer = hidden;
            if (m_Grab) m_Grab.enabled = !hidden;
            if (m_Rb) m_Rb.isKinematic = true;
            foreach (var c in m_Colliders)
                if (c) c.enabled = !hidden;
        }

        public void SetSocketed(bool socketed)
        {
            IsSocketed = socketed;
            m_OutOfReachTimer = 0f;

            // Quieten the hum slightly once slotted in the fuse box
            if (humAudioSource)
                humAudioSource.volume = socketed ? 0.12f : 0.45f;
        }

        public void LockPermanentlyInSocket()
        {
            IsSocketed = true;
            if (m_Grab) m_Grab.enabled = false;
            if (m_Rb) m_Rb.isKinematic = true;
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            m_OutOfReachTimer = 0f;

            // If this fuse started inside the drawer, detach it into world space on first grab
            if (!m_DetachedFromDrawer && m_InitialParent != null && m_InitialParent.GetComponentInParent<SlidingDrawer>() != null)
            {
                m_DetachedFromDrawer = true;
                m_LockedInDrawer = false;
                transform.SetParent(null, true);
                if (m_Rb) m_Rb.isKinematic = false;
            }
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            m_OutOfReachTimer = 0f;
        }

        private void Update()
        {
            if (GameUIBridge.IsPaused || IsGrabbed || IsSocketed || m_LockedInDrawer) return;

            Vector3 p = transform.position;
            float horizDist = new Vector2(p.x, p.z).magnitude;

            // Immediate respawn if it falls through floor or leaves room bounds
            if (p.y < minAllowedY || horizDist > maxRoomRadius)
            {
                Respawn();
                return;
            }

            // Delayed respawn if dropped on the floor out of comfortable reach from the player
            Transform head = LightsOut.UI.XRRig.Head;
            if (head && p.y < 0.12f)
            {
                Vector2 toFuse = new Vector2(p.x - head.position.x, p.z - head.position.z);
                if (toFuse.magnitude > outOfReachDistance)
                {
                    m_OutOfReachTimer += Time.deltaTime;
                    if (m_OutOfReachTimer >= outOfReachRespawnDelay)
                        Respawn();
                    return;
                }
            }

            m_OutOfReachTimer = 0f;
        }

        public void Respawn()
        {
            m_OutOfReachTimer = 0f;
            if (m_Rb)
            {
                m_Rb.linearVelocity = Vector3.zero;
                m_Rb.angularVelocity = Vector3.zero;
            }

            if (m_InitialParent != null && m_InitialParent.GetComponentInParent<SlidingDrawer>() != null)
            {
                m_DetachedFromDrawer = false;
                transform.SetParent(m_InitialParent, false);
                transform.localPosition = m_InitialLocalPos;
                transform.localRotation = m_InitialLocalRot;
                if (m_Rb) m_Rb.isKinematic = true;
            }
            else
            {
                transform.SetPositionAndRotation(m_SpawnPos, m_SpawnRot);
            }
        }
    }
}

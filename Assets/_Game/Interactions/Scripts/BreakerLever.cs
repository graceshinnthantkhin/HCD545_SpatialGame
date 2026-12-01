using LightsOut.Environment;
using LightsOut.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightsOut.Interactions
{
    /// <summary>
    /// Heavy two-handed breaker lever.
    /// Requires grabbing BOTH the left and right T-bar handles simultaneously and pulling downward
    /// once 3/3 fuses are inserted. Latching ON triggers Member B's <see cref="RoomLightingController.TurnOn"/>,
    /// unlocks the door keypad, and advances <see cref="GameUIBridge"/> to <see cref="GameStage.EnterCode"/>.
    /// </summary>
    public class BreakerLever : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Parts")]
        [SerializeField] private Transform leverPivot;
        [SerializeField] private XRSimpleInteractable leftHandle;
        [SerializeField] private XRSimpleInteractable rightHandle;
        [SerializeField] private Renderer statusLed;
        [SerializeField] private TMP_Text statusLabel;

        [Header("Linked Systems")]
        [SerializeField] private RoomLightingController roomLighting;
        [SerializeField] private FuseBoxController fuseBox;
        [SerializeField] private DoorKeypad doorKeypad;

        [Header("Lever Geometry")]
        [SerializeField, Tooltip("Pivot X angle when OFF (lever pointing up toward player).")]
        private float upAngleX = -42f;
        [SerializeField, Tooltip("Pivot X angle when ON (lever pulled down).")]
        private float downAngleX = 42f;
        [SerializeField] private float pullDistanceMeters = 0.26f;
        [SerializeField] private float latchThreshold = 0.85f;
        [SerializeField] private float springReturnSpeed = 5f;

        [Header("Testing")]
        [SerializeField, Tooltip("Allows single-hand pull inside Unity Editor for mouse-based XR Simulator testing. On Quest 3 device, both hands are always required.")]
        private bool allowSingleHandInEditor = true;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip clunkClip;
        [SerializeField] private AudioClip blockedClip;

        public UnityEvent onPowerRestored;

        public bool IsLatchedOn { get; private set; }
        public bool FusesReady { get; private set; }

        private IXRSelectInteractor m_LeftInteractor;
        private IXRSelectInteractor m_RightInteractor;
        private float m_Progress; // 0 = UP (OFF), 1 = DOWN (ON)
        private float m_GrabStartY;
        private float m_GrabStartProgress;
        private float m_LastRatchetProgress;
        private float m_WarningCooldown;
        private MaterialPropertyBlock m_Block;

        private void Awake()
        {
            m_Block = new MaterialPropertyBlock();

            if (!audioSource)
            {
                audioSource = GetComponent<AudioSource>();
                if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
                audioSource.minDistance = 0.3f;
                audioSource.maxDistance = 6f;
            }

            if (statusLed && statusLed.sharedMaterial)
                statusLed.sharedMaterial.EnableKeyword("_EMISSION");
        }

        private void Start()
        {
            if (!roomLighting) roomLighting = FindFirstObjectByType<RoomLightingController>();
            if (!fuseBox) fuseBox = FindFirstObjectByType<FuseBoxController>();
            if (!doorKeypad) doorKeypad = FindFirstObjectByType<DoorKeypad>();
            ApplyVisuals();
        }

        private void OnEnable()
        {
            if (leftHandle)
            {
                leftHandle.selectEntered.AddListener(OnLeftGrabbed);
                leftHandle.selectExited.AddListener(OnLeftReleased);
            }
            if (rightHandle)
            {
                rightHandle.selectEntered.AddListener(OnRightGrabbed);
                rightHandle.selectExited.AddListener(OnRightReleased);
            }
            ApplyPivot(m_Progress);
            ApplyVisuals();
        }

        private void OnDisable()
        {
            if (leftHandle)
            {
                leftHandle.selectEntered.RemoveListener(OnLeftGrabbed);
                leftHandle.selectExited.RemoveListener(OnLeftReleased);
            }
            if (rightHandle)
            {
                rightHandle.selectEntered.RemoveListener(OnRightGrabbed);
                rightHandle.selectExited.RemoveListener(OnRightReleased);
            }
            m_LeftInteractor = null;
            m_RightInteractor = null;
        }

        public void SetFusesReady(bool ready)
        {
            FusesReady = ready;
            ApplyVisuals();
        }

        public void SetLinks(RoomLightingController lighting, FuseBoxController box, DoorKeypad keypad)
        {
            roomLighting = lighting;
            fuseBox = box;
            doorKeypad = keypad;
        }

        private void OnLeftGrabbed(SelectEnterEventArgs args)
        {
            m_LeftInteractor = args.interactorObject;
            TryBeginPull();
        }

        private void OnLeftReleased(SelectExitEventArgs args)
        {
            if (m_LeftInteractor == args.interactorObject) m_LeftInteractor = null;
            ApplyVisuals();
        }

        private void OnRightGrabbed(SelectEnterEventArgs args)
        {
            m_RightInteractor = args.interactorObject;
            TryBeginPull();
        }

        private void OnRightReleased(SelectExitEventArgs args)
        {
            if (m_RightInteractor == args.interactorObject) m_RightInteractor = null;
            ApplyVisuals();
        }

        private bool HasRequiredGrip()
        {
            if (m_LeftInteractor != null && m_RightInteractor != null) return true;
#if UNITY_EDITOR
            if (allowSingleHandInEditor && (m_LeftInteractor != null || m_RightInteractor != null)) return true;
#endif
            return false;
        }

        private float GetAverageGripLocalY()
        {
            float sum = 0f;
            int count = 0;
            if (m_LeftInteractor != null && leftHandle)
            {
                var t = m_LeftInteractor.GetAttachTransform(leftHandle);
                if (t) { sum += transform.InverseTransformPoint(t.position).y; count++; }
            }
            if (m_RightInteractor != null && rightHandle)
            {
                var t = m_RightInteractor.GetAttachTransform(rightHandle);
                if (t) { sum += transform.InverseTransformPoint(t.position).y; count++; }
            }
            return count > 0 ? sum / count : 0f;
        }

        private void TryBeginPull()
        {
            if (IsLatchedOn) return;

            if (HasRequiredGrip())
            {
                m_GrabStartY = GetAverageGripLocalY();
                m_GrabStartProgress = m_Progress;
                m_LastRatchetProgress = m_Progress;
            }
            else if (FusesReady)
            {
                // Hint the player to use their second hand
                if (statusLabel) statusLabel.text = "USE BOTH\nHANDS";
            }
            ApplyVisuals();
        }

        private void Update()
        {
            if (GameUIBridge.IsPaused || IsLatchedOn) return;
            if (m_WarningCooldown > 0f) m_WarningCooldown -= Time.deltaTime;

            if (HasRequiredGrip())
            {
                float currentY = GetAverageGripLocalY();
                float downwardDelta = m_GrabStartY - currentY;
                float rawTarget = Mathf.Clamp01(m_GrabStartProgress + downwardDelta / pullDistanceMeters);

                if (!FusesReady)
                {
                    // Lever resists beyond 16% if fuses are missing
                    float clamped = Mathf.Min(rawTarget, 0.16f);
                    ApplyPivot(Mathf.Lerp(m_Progress, clamped, 1f - Mathf.Exp(-18f * Time.deltaTime)));

                    if (rawTarget > 0.12f && m_WarningCooldown <= 0f)
                    {
                        m_WarningCooldown = 0.85f;
                        SendBothHaptics(0.55f, 0.12f);
                        var clip = blockedClip ? blockedClip : ProceduralSfx.ErrorBuzz;
                        if (audioSource && clip) audioSource.PlayOneShot(clip, 0.55f);
                        if (statusLabel) statusLabel.text = "NEED 3\nFUSES";
                    }
                    return;
                }

                float next = Mathf.Lerp(m_Progress, rawTarget, 1f - Mathf.Exp(-20f * Time.deltaTime));
                ApplyPivot(next);

                if (Mathf.Abs(m_Progress - m_LastRatchetProgress) >= 0.14f)
                {
                    m_LastRatchetProgress = m_Progress;
                    SendBothHaptics(Mathf.Lerp(0.22f, 0.65f, m_Progress), 0.045f);
                    if (audioSource) audioSource.PlayOneShot(ProceduralSfx.DrawerTick, 0.4f);
                }

                if (m_Progress >= latchThreshold)
                {
                    LatchPowerOn();
                }
            }
            else if (m_Progress > 0.001f)
            {
                // Spring back up if released before latching
                ApplyPivot(Mathf.MoveTowards(m_Progress, 0f, springReturnSpeed * Time.deltaTime));
            }
        }

        private void LatchPowerOn()
        {
            IsLatchedOn = true;
            ApplyPivot(1f);

            SendBothHaptics(0.9f, 0.18f);
            var clip = clunkClip ? clunkClip : ProceduralSfx.BreakerClunk;
            if (audioSource && clip) audioSource.PlayOneShot(clip, 0.9f);

            if (fuseBox) fuseBox.LockAllFuses();
            if (roomLighting) roomLighting.TurnOn();
            if (doorKeypad) doorKeypad.SetPowerOn(true);

            GameUIBridge.SetStage(GameStage.EnterCode);
            onPowerRestored?.Invoke();
            ApplyVisuals();
        }

        private void ApplyPivot(float progress)
        {
            m_Progress = Mathf.Clamp01(progress);
            if (leverPivot)
            {
                float angle = Mathf.Lerp(upAngleX, downAngleX, m_Progress);
                leverPivot.localRotation = Quaternion.Euler(angle, 0f, 0f);
            }
        }

        private void ApplyVisuals()
        {
            Color ledColor;
            string text;

            if (IsLatchedOn)
            {
                ledColor = new Color(0.2f, 2.0f, 0.4f);
                text = "POWER\nON";
            }
            else if (FusesReady)
            {
                ledColor = new Color(1.8f, 1.2f, 0.15f);
                bool oneHand = (m_LeftInteractor != null) ^ (m_RightInteractor != null);
                text = oneHand ? "GRAB BOTH\nHANDLES" : "PULL DOWN\n(2 HANDS)";
            }
            else
            {
                ledColor = new Color(1.2f, 0.1f, 0.08f);
                text = "LOCKED\n0-2 FUSES";
            }

            if (statusLed)
            {
                statusLed.GetPropertyBlock(m_Block);
                m_Block.SetColor(EmissionColorId, ledColor);
                statusLed.SetPropertyBlock(m_Block);
            }

            if (statusLabel)
            {
                statusLabel.text = text;
                statusLabel.color = IsLatchedOn
                    ? new Color(0.45f, 0.95f, 0.55f)
                    : (FusesReady ? new Color(1f, 0.88f, 0.45f) : new Color(0.95f, 0.45f, 0.4f));
            }
        }

        private void SendBothHaptics(float amplitude, float duration)
        {
            InteractableFeedback.SendHaptics(m_LeftInteractor, amplitude, duration);
            InteractableFeedback.SendHaptics(m_RightInteractor, amplitude, duration);
        }
    }
}

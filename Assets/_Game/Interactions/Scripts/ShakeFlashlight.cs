using LightsOut.Environment;
using LightsOut.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightsOut.Interactions
{
    /// <summary>
    /// Member A's Original Interaction: Shake-to-Recharge Flashlight.
    ///
    /// - Direct-grabbable with both Quest 3 controllers and bare hands.
    /// - Drives Member B's <see cref="FlashlightBeam"/> Spot Light so hidden wall writing reveals in the beam.
    /// - Battery drains gradually while lit; low battery dims and flickers the beam.
    /// - Shaking the flashlight while held (velocity reversal / jerk impulse) recharges the battery
    ///   with progressive haptics, mechanical rattle sound, and a 4-bar LED charge meter on the handle.
    /// - Notifies <see cref="GameUIBridge.NotifyFlashlightGrabbed"/> on first grab for Member C's onboarding.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    [RequireComponent(typeof(Rigidbody))]
    public class ShakeFlashlight : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Beam & Visuals")]
        [SerializeField] private Light spotLight;
        [SerializeField] private FlashlightBeam flashlightBeam;
        [SerializeField] private Renderer lensRenderer;
        [SerializeField] private Renderer[] batteryLedBars;

        [Header("Light Settings (matches Member B spec)")]
        [SerializeField] private float maxIntensity = 12f;
        [SerializeField] private float minDimIntensity = 0.6f;

        [Header("Battery & Shake-to-Recharge")]
        [SerializeField, Range(0f, 1f)] private float startBattery = 0.85f;
        [SerializeField, Tooltip("Battery fraction drained per second while active.")]
        private float drainPerSecond = 0.016f;
        [SerializeField, Tooltip("Minimum hand/controller acceleration (m/s^2) to register a shake impulse.")]
        private float shakeAccelThreshold = 13.5f;
        [SerializeField, Tooltip("Minimum speed (m/s) required during the shake.")]
        private float shakeSpeedThreshold = 1.15f;
        [SerializeField, Tooltip("Battery added per detected shake.")]
        private float chargePerShake = 0.15f;
        [SerializeField] private float shakeCooldown = 0.14f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip shakeClip;

        [Header("Safety Respawn")]
        [SerializeField] private float minAllowedY = -0.35f;
        [SerializeField] private float maxDistanceFromOrigin = 3.2f;

        public float Battery => m_Battery;
        public bool IsHeld => m_Grab && m_Grab.isSelected;

        private XRGrabInteractable m_Grab;
        private Rigidbody m_Rb;
        private MaterialPropertyBlock m_Block;

        private float m_Battery;
        private Vector3 m_PrevPos;
        private Vector3 m_PrevVel;
        private float m_LastShakeTime = -10f;
        private bool m_HasTrackingSample;
        private Vector3 m_SpawnPos;
        private Quaternion m_SpawnRot;
        private IXRInteractor m_ActiveInteractor;

        private void Awake()
        {
            m_Grab = GetComponent<XRGrabInteractable>();
            m_Rb = GetComponent<Rigidbody>();
            m_Block = new MaterialPropertyBlock();
            m_Battery = Mathf.Clamp01(startBattery);
            m_SpawnPos = transform.position;
            m_SpawnRot = transform.rotation;

            if (!spotLight) spotLight = GetComponentInChildren<Light>(true);
            if (!flashlightBeam && spotLight) flashlightBeam = spotLight.GetComponent<FlashlightBeam>();
            if (!audioSource)
            {
                audioSource = GetComponent<AudioSource>();
                if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
                audioSource.minDistance = 0.2f;
                audioSource.maxDistance = 4f;
            }

            if (lensRenderer && lensRenderer.sharedMaterial)
                lensRenderer.sharedMaterial.EnableKeyword("_EMISSION");
            if (batteryLedBars != null)
            {
                foreach (var r in batteryLedBars)
                    if (r && r.sharedMaterial) r.sharedMaterial.EnableKeyword("_EMISSION");
            }
        }

        private void OnEnable()
        {
            if (m_Grab)
            {
                m_Grab.selectEntered.AddListener(OnGrabbed);
                m_Grab.selectExited.AddListener(OnReleased);
            }
            UpdateLightAndLeds(0f);
        }

        private void OnDisable()
        {
            if (m_Grab)
            {
                m_Grab.selectEntered.RemoveListener(OnGrabbed);
                m_Grab.selectExited.RemoveListener(OnReleased);
            }
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            m_ActiveInteractor = args.interactorObject;
            m_HasTrackingSample = false;
            GameUIBridge.NotifyFlashlightGrabbed();
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            if (m_ActiveInteractor == args.interactorObject)
                m_ActiveInteractor = null;
            m_HasTrackingSample = false;
        }

        private void Update()
        {
            if (GameUIBridge.IsPaused) return;

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            // Drain gradually once the game starts (or while held during onboarding)
            if (GameUIBridge.HasStarted || IsHeld)
            {
                m_Battery = Mathf.Max(0.03f, m_Battery - drainPerSecond * dt);
            }

            // Detect physical shake while held
            if (IsHeld)
            {
                DetectShake(dt);
            }

#if UNITY_EDITOR
            // Desktop / XR Interaction Simulator convenience: press R to simulate shaking the flashlight
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                ApplyShakeRecharge();
            }
#endif

            UpdateLightAndLeds(Time.time);
            CheckSafetyRespawn();
        }

        private void DetectShake(float dt)
        {
            Vector3 currentPos = transform.position;
            if (!m_HasTrackingSample)
            {
                m_PrevPos = currentPos;
                m_PrevVel = Vector3.zero;
                m_HasTrackingSample = true;
                return;
            }

            Vector3 velocity = (currentPos - m_PrevPos) / dt;
            Vector3 accel = (velocity - m_PrevVel) / dt;

            // Direction reversal makes shake detection robust against normal walking/turning
            bool reversed = Vector3.Dot(velocity, m_PrevVel) < 0f;
            float speed = velocity.magnitude;
            float accelMag = accel.magnitude;

            if ((accelMag >= shakeAccelThreshold && speed >= shakeSpeedThreshold) ||
                (reversed && accelMag >= shakeAccelThreshold * 0.7f && speed >= shakeSpeedThreshold * 0.8f))
            {
                if (Time.time - m_LastShakeTime >= shakeCooldown)
                {
                    ApplyShakeRecharge();
                }
            }

            m_PrevPos = currentPos;
            m_PrevVel = velocity;
        }

        public void ApplyShakeRecharge()
        {
            m_LastShakeTime = Time.time;
            m_Battery = Mathf.Clamp01(m_Battery + chargePerShake);

            // Progressive haptic pulse (feels fuller as battery approaches 100%)
            float amp = Mathf.Lerp(0.28f, 0.72f, m_Battery);
            InteractableFeedback.SendHaptics(m_ActiveInteractor, amp, 0.065f);

            // Mechanical rattle / dynamo charge sound
            var clip = shakeClip ? shakeClip : ProceduralSfx.ShakeClick;
            if (audioSource && clip)
            {
                audioSource.pitch = Mathf.Lerp(0.88f, 1.25f, m_Battery);
                audioSource.PlayOneShot(clip, 0.65f);
            }
        }

        private void UpdateLightAndLeds(float now)
        {
            // Smooth curve so above 35% feels bright and below 25% visibly warns the player
            float normalized = Mathf.InverseLerp(0.05f, 0.85f, m_Battery);
            float intensity = Mathf.Lerp(minDimIntensity, maxIntensity, Mathf.Pow(normalized, 0.85f));

            // Low-battery stutter flicker below 25%
            if (m_Battery < 0.25f)
            {
                float lowFactor = 1f - (m_Battery / 0.25f);
                float noise = Mathf.PerlinNoise(now * 18f, 0.37f);
                if (noise < 0.32f * lowFactor)
                    intensity *= 0.18f;
            }

            if (spotLight)
            {
                spotLight.enabled = true;
                spotLight.intensity = intensity;
            }

            // Lens glow
            if (lensRenderer)
            {
                float glow = Mathf.Clamp01(intensity / maxIntensity);
                lensRenderer.GetPropertyBlock(m_Block);
                m_Block.SetColor(EmissionColorId, new Color(1f, 0.92f, 0.75f) * (glow * 2.4f));
                lensRenderer.SetPropertyBlock(m_Block);
            }

            // 4-bar battery charge indicator along flashlight grip
            if (batteryLedBars != null && batteryLedBars.Length > 0)
            {
                Color activeColor = m_Battery > 0.5f
                    ? new Color(0.2f, 1.4f, 0.35f)
                    : (m_Battery > 0.25f ? new Color(1.5f, 0.9f, 0.1f) : new Color(1.6f, 0.15f, 0.1f));

                for (int i = 0; i < batteryLedBars.Length; i++)
                {
                    var bar = batteryLedBars[i];
                    if (!bar) continue;
                    float threshold = (i + 0.5f) / batteryLedBars.Length;
                    bool lit = m_Battery >= threshold - 0.12f;
                    bar.GetPropertyBlock(m_Block);
                    m_Block.SetColor(EmissionColorId, lit ? activeColor : new Color(0.04f, 0.04f, 0.04f));
                    bar.SetPropertyBlock(m_Block);
                }
            }
        }

        private void CheckSafetyRespawn()
        {
            if (IsHeld) return;
            Vector3 p = transform.position;
            if (p.y < minAllowedY || new Vector2(p.x, p.z).magnitude > maxDistanceFromOrigin)
            {
                Respawn();
            }
        }

        public void Respawn()
        {
            if (m_Rb)
            {
                m_Rb.linearVelocity = Vector3.zero;
                m_Rb.angularVelocity = Vector3.zero;
            }
            transform.SetPositionAndRotation(m_SpawnPos, m_SpawnRot);
        }
    }
}

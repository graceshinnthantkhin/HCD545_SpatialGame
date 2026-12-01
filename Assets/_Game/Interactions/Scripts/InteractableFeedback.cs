using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LightsOut.Interactions
{
    /// <summary>
    /// Provides consistent hover, select, and release visual feedback (URP MaterialPropertyBlock emission)
    /// and controller haptic impulses on every XR interactable in Lights Out.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRBaseInteractable))]
    public class InteractableFeedback : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Visual Highlight")]
        [SerializeField] private Renderer[] targetRenderers;
        [SerializeField, ColorUsage(false, true)] private Color idleEmission = Color.black;
        [SerializeField, ColorUsage(false, true)] private Color hoverEmission = new Color(0.28f, 0.55f, 0.72f);
        [SerializeField, ColorUsage(false, true)] private Color selectEmission = new Color(0.75f, 0.58f, 0.22f);
        [SerializeField, ColorUsage(false, true)] private Color releaseFlashEmission = new Color(0.2f, 0.4f, 0.25f);
        [SerializeField] private float releaseFlashDuration = 0.14f;

        [Header("Controller Haptics")]
        [SerializeField, Range(0f, 1f)] private float hoverAmplitude = 0.14f;
        [SerializeField] private float hoverDuration = 0.035f;
        [SerializeField, Range(0f, 1f)] private float selectAmplitude = 0.42f;
        [SerializeField] private float selectDuration = 0.07f;
        [SerializeField, Range(0f, 1f)] private float releaseAmplitude = 0.16f;
        [SerializeField] private float releaseDuration = 0.045f;

        private XRBaseInteractable m_Interactable;
        private MaterialPropertyBlock m_Block;
        private int m_HoverCount;
        private int m_SelectCount;
        private float m_ReleaseFlashTimer;

        private void Awake()
        {
            m_Interactable = GetComponent<XRBaseInteractable>();
            m_Block = new MaterialPropertyBlock();

            if (targetRenderers == null || targetRenderers.Length == 0)
            {
                var list = new List<Renderer>();
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                {
                    // Skip text meshes and LEDs so we only highlight the interactable body
                    if (r.name.Contains("LED") || r.name.Contains("Label") || r.name.Contains("Display"))
                        continue;
                    list.Add(r);
                }
                targetRenderers = list.ToArray();
            }

            // Ensure emission keyword is enabled on shared materials so MPB _EmissionColor shows in URP
            foreach (var r in targetRenderers)
            {
                if (!r) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m) m.EnableKeyword("_EMISSION");
                }
            }
        }

        private void OnEnable()
        {
            if (!m_Interactable) return;
            m_Interactable.hoverEntered.AddListener(OnHoverEntered);
            m_Interactable.hoverExited.AddListener(OnHoverExited);
            m_Interactable.selectEntered.AddListener(OnSelectEntered);
            m_Interactable.selectExited.AddListener(OnSelectExited);
            ApplyCurrentVisual();
        }

        private void OnDisable()
        {
            if (!m_Interactable) return;
            m_Interactable.hoverEntered.RemoveListener(OnHoverEntered);
            m_Interactable.hoverExited.RemoveListener(OnHoverExited);
            m_Interactable.selectEntered.RemoveListener(OnSelectEntered);
            m_Interactable.selectExited.RemoveListener(OnSelectExited);
            m_HoverCount = 0;
            m_SelectCount = 0;
            ApplyEmission(idleEmission);
        }

        private void Update()
        {
            if (m_ReleaseFlashTimer > 0f)
            {
                m_ReleaseFlashTimer -= Time.unscaledDeltaTime;
                if (m_ReleaseFlashTimer <= 0f)
                    ApplyCurrentVisual();
            }
        }

        private void OnHoverEntered(HoverEnterEventArgs args)
        {
            m_HoverCount++;
            SendHaptics(args.interactorObject, hoverAmplitude, hoverDuration);
            ApplyCurrentVisual();
        }

        private void OnHoverExited(HoverExitEventArgs args)
        {
            m_HoverCount = Mathf.Max(0, m_HoverCount - 1);
            ApplyCurrentVisual();
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            m_SelectCount++;
            m_ReleaseFlashTimer = 0f;
            SendHaptics(args.interactorObject, selectAmplitude, selectDuration);
            ApplyCurrentVisual();
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            m_SelectCount = Mathf.Max(0, m_SelectCount - 1);
            SendHaptics(args.interactorObject, releaseAmplitude, releaseDuration);
            if (m_SelectCount == 0)
            {
                m_ReleaseFlashTimer = releaseFlashDuration;
                ApplyEmission(releaseFlashEmission);
            }
            else
            {
                ApplyCurrentVisual();
            }
        }

        private void ApplyCurrentVisual()
        {
            if (m_SelectCount > 0)
                ApplyEmission(selectEmission);
            else if (m_HoverCount > 0)
                ApplyEmission(hoverEmission);
            else
                ApplyEmission(idleEmission);
        }

        private void ApplyEmission(Color emission)
        {
            if (targetRenderers == null || m_Block == null) return;
            foreach (var r in targetRenderers)
            {
                if (!r) continue;
                r.GetPropertyBlock(m_Block);
                m_Block.SetColor(EmissionColorId, emission);
                r.SetPropertyBlock(m_Block);
            }
        }

        /// <summary>Sends a haptic impulse to whichever XR controller is driving the given interactor.</summary>
        public static void SendHaptics(IXRInteractor interactor, float amplitude, float duration)
        {
            if (interactor == null || amplitude <= 0f || duration <= 0f) return;

            if (interactor is XRBaseInputInteractor inputInteractor)
            {
                if (inputInteractor.SendHapticImpulse(amplitude, duration))
                    return;
            }

            if (interactor is Component comp)
            {
                var player = comp.GetComponentInParent<HapticImpulsePlayer>();
                if (player)
                    player.SendHapticImpulse(amplitude, duration);
            }
        }
    }
}

using LightsOut.UI;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightsOut.Interactions
{
    /// <summary>
    /// Single physical 3D poke button on the door keypad.
    /// Responds to both direct finger poke (via XRPokeFilter + XRSimpleInteractable) and ray select,
    /// animates a crisp inward depression, and forwards presses to <see cref="DoorKeypad"/>.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class DoorKeypadButton : MonoBehaviour
    {
        [SerializeField] private string keyValue = "0";
        [SerializeField] private DoorKeypad keypad;
        [SerializeField] private Transform visualCap;
        [SerializeField] private float pressDepth = 0.006f;
        [SerializeField] private float debounceSeconds = 0.22f;

        private XRSimpleInteractable m_Interactable;
        private Vector3 m_RestLocalPos;
        private float m_LastPressTime = -10f;
        private float m_PressedTimer;

        private void Awake()
        {
            m_Interactable = GetComponent<XRSimpleInteractable>();
            if (!visualCap) visualCap = transform;
            m_RestLocalPos = visualCap.localPosition;
            if (!keypad) keypad = GetComponentInParent<DoorKeypad>();
        }

        private void OnEnable()
        {
            if (m_Interactable)
                m_Interactable.selectEntered.AddListener(OnPressed);
        }

        private void OnDisable()
        {
            if (m_Interactable)
                m_Interactable.selectEntered.RemoveListener(OnPressed);
            ResetCap();
        }

        public void Configure(DoorKeypad owner, string value, Transform cap)
        {
            keypad = owner;
            keyValue = value;
            visualCap = cap;
        }

        private void OnPressed(SelectEnterEventArgs args)
        {
            if (GameUIBridge.IsPaused) return;
            if (Time.unscaledTime - m_LastPressTime < debounceSeconds) return;

            m_LastPressTime = Time.unscaledTime;
            m_PressedTimer = 0.14f;
            if (visualCap)
                visualCap.localPosition = m_RestLocalPos - new Vector3(0f, 0f, pressDepth);

            InteractableFeedback.SendHaptics(args.interactorObject, 0.35f, 0.045f);
            if (keypad) keypad.PressKey(keyValue);
        }

        private void Update()
        {
            if (m_PressedTimer > 0f)
            {
                m_PressedTimer -= Time.unscaledDeltaTime;
                if (m_PressedTimer <= 0f)
                    ResetCap();
            }
        }

        private void ResetCap()
        {
            if (visualCap) visualCap.localPosition = m_RestLocalPos;
        }
    }
}

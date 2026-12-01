using LightsOut.UI;
using TMPro;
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
            EnsureLabelVisibleInFrontOfCap();
            m_RestLocalPos = visualCap.localPosition;
            if (!keypad) keypad = GetComponentInParent<DoorKeypad>();
        }

        /// <summary>
        /// Ensures the button's TMP label sits cleanly in front of the button cap at 1:1 scale
        /// (never squished inside a scaled Cap primitive) and moves with the cap on press.
        /// </summary>
        private void EnsureLabelVisibleInFrontOfCap()
        {
            var tmp = GetComponentInChildren<TMP_Text>(true);
            if (!tmp) return;

            // If visualCap itself is a non-uniformly scaled Cap cube, wrap Cap + Label under an unscaled pivot
            if (visualCap && visualCap != transform && visualCap.localScale.x < 0.5f)
            {
                var pivot = new GameObject("ButtonVisual").transform;
                pivot.SetParent(transform, false);
                pivot.localPosition = visualCap.localPosition;
                pivot.localRotation = Quaternion.identity;
                pivot.localScale = Vector3.one;

                Transform capMesh = visualCap;
                capMesh.SetParent(pivot, false);
                capMesh.localPosition = Vector3.zero;
                tmp.transform.SetParent(pivot, false);
                visualCap = pivot;
            }

            tmp.transform.localPosition = new Vector3(0f, 0f, 0.0085f);
            tmp.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            tmp.transform.localScale = Vector3.one;

            tmp.text = keyValue;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.045f;
            tmp.fontSizeMax = keyValue.Length > 1 ? 0.085f : 0.16f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.margin = Vector4.zero;
            tmp.rectTransform.sizeDelta = new Vector2(0.023f, 0.023f);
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

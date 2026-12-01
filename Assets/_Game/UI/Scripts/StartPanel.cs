using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightsOut.UI
{
    /// <summary>
    /// Two-step onboarding, aimed at under 60 seconds:
    ///   1. Grab the flashlight  (detected from the flashlight's grab interactable, or GameUIBridge)
    ///   2. Poke START           (unlocked by step 1, or after a fallback delay so no one gets stuck)
    /// Also offers a Seated toggle up front. Logs the onboarding time for the test log.
    /// </summary>
    public class StartPanel : MonoBehaviour
    {
        /// <summary>
        /// The goal and the controls, shown on the start panel (set by the UI builder). First playtest:
        /// a first-time player didn't know what to do or how, so both are spelled out before START.
        /// </summary>
        public const string HowToPlay =
            "You wake up in the dark. Get the power back on and escape.\n" +
            "<color=#FFF2DB><b>Goal:</b></color> find 3 humming fuses, plug them into the fuse box, pull the breaker, " +
            "then find the door code with your flashlight and type it on the keypad.\n" +
            "<color=#FFF2DB><b>Grab:</b></color> hold the side grip button. Hands: pinch thumb and finger.\n" +
            "<color=#FFF2DB><b>Move:</b></color> thumbstick forward, aim, let go. Left or right to turn.\n" +
            "<color=#FFF2DB><b>Press:</b></color> touch it with a finger, or point and pull the trigger.\n" +
            "<color=#E8A33A>Best with controllers.</color> Stuck? Hints pop up on their own.";

        [Header("Parts (set by the UI builder)")]
        [SerializeField] GameObject m_Panel;
        [SerializeField] TMP_Text m_Step1Text;
        [SerializeField] TMP_Text m_Step2Text;
        [SerializeField] Button m_StartButton;
        [SerializeField] TMP_Text m_StartLabel;
        [SerializeField] Button m_SeatedButton;
        [SerializeField] TMP_Text m_SeatedLabel;

        [Header("Links")]
        [Tooltip("The flashlight's grab interactable. If empty, one named \"Flashlight\" or \"Torch\" is found at start.")]
        [SerializeField] XRBaseInteractable m_Flashlight;
        [SerializeField] ComfortSettings m_Comfort;
        [SerializeField] NoticePanel m_Notice;

        [Header("Behaviour")]
        [Tooltip("Unlocks START anyway after this many seconds, in case the grab isn't detected.")]
        [SerializeField] float m_FallbackUnlockSeconds = 25f;

        static readonly Color s_Done = new(0.45f, 0.9f, 0.5f);
        static readonly Color s_Todo = new(1f, 0.93f, 0.8f);
        static readonly Color s_Waiting = new(1f, 1f, 1f, 0.45f);

        float m_ShownAt;
        bool m_Unlocked;

        void Awake()
        {
            if (!m_Comfort) m_Comfort = FindFirstObjectByType<ComfortSettings>();
            if (!m_Notice) m_Notice = FindFirstObjectByType<NoticePanel>();
            UIButtonFeedback.AttachTo(gameObject);
            m_StartButton.onClick.AddListener(OnStart);
            m_SeatedButton.onClick.AddListener(OnSeated);
        }

        void OnEnable()
        {
            GameUIBridge.FlashlightGrabbed += OnFlashlightGrabbed;
            GameUIBridge.SeatedChanged += OnSeatedChanged;
            XRRig.AssignEventCamera(gameObject);
            ListenToFlashlight(true);
        }

        void OnDisable()
        {
            GameUIBridge.FlashlightGrabbed -= OnFlashlightGrabbed;
            GameUIBridge.SeatedChanged -= OnSeatedChanged;
            ListenToFlashlight(false);
        }

        void Start()
        {
            if (GameUIBridge.HasStarted)
            {
                m_Panel.SetActive(false);
                return;
            }

            if (!m_Flashlight)
            {
                // Found here rather than in Awake so Member A's objects have all been created.
                m_Flashlight = FindFlashlight();
                ListenToFlashlight(true);
            }
            if (!m_Flashlight)
                Debug.Log("[StartPanel] No flashlight interactable found; START unlocks via GameUIBridge or the fallback timer.");

            m_Panel.SetActive(true);
            m_ShownAt = Time.unscaledTime;
            TestSessionLogger.Log("onboarding_start");
            SetUnlocked(GameUIBridge.FlashlightHasBeenGrabbed);
            OnSeatedChanged(GameUIBridge.IsSeated);
        }

        void Update()
        {
            if (!m_Unlocked && m_Panel.activeSelf && Time.unscaledTime - m_ShownAt > m_FallbackUnlockSeconds)
            {
                TestSessionLogger.Log("onboarding_fallback_unlock");
                SetUnlocked(true);
            }
        }

        static XRBaseInteractable FindFlashlight()
        {
            foreach (var grab in FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None))
            {
                string n = grab.name.ToLowerInvariant();
                if (n.Contains("flashlight") || n.Contains("torch")) return grab;
            }
            return null;
        }

        void ListenToFlashlight(bool listen)
        {
            if (!m_Flashlight) return;
            // Remove first so enabling twice never double-subscribes.
            m_Flashlight.selectEntered.RemoveListener(OnFlashlightSelected);
            if (listen) m_Flashlight.selectEntered.AddListener(OnFlashlightSelected);
        }

        void OnFlashlightSelected(SelectEnterEventArgs _) => GameUIBridge.NotifyFlashlightGrabbed();

        void OnFlashlightGrabbed()
        {
            TestSessionLogger.Log("onboarding_step1_done", "", Time.unscaledTime - m_ShownAt);
            SetUnlocked(true);
        }

        void SetUnlocked(bool unlocked)
        {
            m_Unlocked = unlocked;
            bool grabbed = GameUIBridge.FlashlightHasBeenGrabbed;
            m_Step1Text.text = grabbed ? "1. Grab the flashlight  - done" : "1. Grab the flashlight on the table";
            m_Step1Text.color = grabbed ? s_Done : s_Todo;
            m_Step2Text.color = unlocked ? s_Todo : s_Waiting;
            m_StartButton.interactable = unlocked;
            m_StartLabel.text = unlocked ? "START" : "...";
        }

        void OnSeated()
        {
            if (m_Comfort) m_Comfort.SetSeated(!GameUIBridge.IsSeated);
        }

        void OnSeatedChanged(bool seated)
        {
            if (m_SeatedLabel) m_SeatedLabel.text = seated ? "Playing seated" : "Playing standing";
        }

        void OnStart()
        {
            float seconds = Time.unscaledTime - m_ShownAt;
            TestSessionLogger.Log("onboarding_complete", GameUIBridge.FlashlightHasBeenGrabbed ? "grabbed" : "fallback", seconds);
            m_Panel.SetActive(false);
            GameUIBridge.MarkStarted();
            if (m_Notice)
                m_Notice.ShowTimed("Your goal",
                    HintSystem.ObjectiveLine() + "\nMenu: turn your left palm toward your face, or press the left menu button.", 8f);
        }
    }
}

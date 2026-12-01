using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LightsOut.UI
{
    /// <summary>
    /// Left-wrist menu: Pause/Resume, Hint, Seated/Standing, Restart, Quit.
    ///
    /// Opens with: left palm facing your face (hand tracking), or the left controller's menu
    /// button (toggle), or M on the keyboard in the editor. Always stays open while paused.
    /// Restart and Quit need a second tap within a few seconds, so a stray poke can't end the game.
    /// Buttons are standard uGUI buttons on a world-space canvas, so both poke and ray work.
    /// </summary>
    public class WristMenu : MonoBehaviour
    {
        [Header("Parts (set by the UI builder)")]
        [SerializeField] GameObject m_Panel;
        [SerializeField] Button m_PauseButton;
        [SerializeField] Button m_HintButton;
        [SerializeField] Button m_SeatedButton;
        [SerializeField] Button m_RestartButton;
        [SerializeField] Button m_QuitButton;
        [SerializeField] TMP_Text m_PauseLabel;
        [SerializeField] TMP_Text m_SeatedLabel;
        [SerializeField] TMP_Text m_RestartLabel;
        [SerializeField] TMP_Text m_QuitLabel;
        [SerializeField] TMP_Text m_StatusText;
        [SerializeField] TMP_Text m_HintText;

        [Header("Systems (found automatically if empty)")]
        [SerializeField] GameFlowController m_Flow;
        [SerializeField] HintSystem m_Hints;
        [SerializeField] ComfortSettings m_Comfort;
        [SerializeField] PalmUpDetector m_PalmUp;
        [SerializeField] WristAnchorFollower m_Follower;

        [Header("Behaviour")]
        [SerializeField] float m_HintSeconds = 12f;
        [SerializeField] float m_ConfirmSeconds = 3f;

        InputAction m_ToggleAction;
        bool m_Pinned;
        float m_HintUntil;
        float m_RestartArmedUntil;
        float m_QuitArmedUntil;
        const string DefaultHintText = "Need help? Tap Hint.";

        public bool IsOpen => m_Panel && m_Panel.activeSelf;

        void Awake()
        {
            if (!m_Flow) m_Flow = FindFirstObjectByType<GameFlowController>();
            if (!m_Hints) m_Hints = FindFirstObjectByType<HintSystem>();
            if (!m_Comfort) m_Comfort = FindFirstObjectByType<ComfortSettings>();
            if (!m_PalmUp) m_PalmUp = GetComponent<PalmUpDetector>();
            if (!m_Follower) m_Follower = GetComponent<WristAnchorFollower>();

            UIButtonFeedback.AttachTo(gameObject);
            m_PauseButton.onClick.AddListener(OnPause);
            m_HintButton.onClick.AddListener(OnHint);
            m_SeatedButton.onClick.AddListener(OnSeated);
            m_RestartButton.onClick.AddListener(OnRestart);
            m_QuitButton.onClick.AddListener(OnQuit);

            m_ToggleAction = new InputAction("Toggle Wrist Menu", InputActionType.Button);
            m_ToggleAction.AddBinding("<XRController>{LeftHand}/menuButton");
            m_ToggleAction.AddBinding("<XRController>{LeftHand}/menu");
            m_ToggleAction.AddBinding("<Keyboard>/m");
            m_ToggleAction.performed += _ => TogglePinned();
        }

        void OnEnable()
        {
            m_ToggleAction.Enable();
            GameUIBridge.PausedChanged += OnBridgeChanged;
            GameUIBridge.SeatedChanged += OnBridgeChanged;
            GameUIBridge.StageChanged += OnStageChanged;
            XRRig.AssignEventCamera(gameObject);
            Refresh();
            SetOpen(false);
        }

        void OnDisable()
        {
            m_ToggleAction.Disable();
            GameUIBridge.PausedChanged -= OnBridgeChanged;
            GameUIBridge.SeatedChanged -= OnBridgeChanged;
            GameUIBridge.StageChanged -= OnStageChanged;
        }

        void OnDestroy() => m_ToggleAction?.Dispose();

        void Update()
        {
            bool wantOpen = m_Pinned || GameUIBridge.IsPaused || (m_PalmUp && m_PalmUp.IsPalmUp);
            if (m_Follower && !m_Follower.HasAnchor && !GameUIBridge.IsPaused) wantOpen = false;
            if (wantOpen != IsOpen) SetOpen(wantOpen);

            if (!IsOpen) return;

            float now = Time.unscaledTime;
            if (m_HintUntil > 0f && now > m_HintUntil)
            {
                m_HintUntil = 0f;
                m_HintText.text = DefaultHintText;
            }
            if (m_RestartArmedUntil > 0f && now > m_RestartArmedUntil)
            {
                m_RestartArmedUntil = 0f;
                m_RestartLabel.text = "Restart";
            }
            if (m_QuitArmedUntil > 0f && now > m_QuitArmedUntil)
            {
                m_QuitArmedUntil = 0f;
                m_QuitLabel.text = "Quit";
            }
        }

        public void TogglePinned()
        {
            m_Pinned = !m_Pinned;
            TestSessionLogger.Log("menu_toggle", m_Pinned ? "open" : "close");
        }

        void SetOpen(bool open)
        {
            if (!m_Panel) return;
            if (open && !m_Panel.activeSelf) TestSessionLogger.Log("menu_open", m_Pinned ? "button" : "palm");
            m_Panel.SetActive(open);
            if (open) Refresh();
        }

        // ------------------------------------------------------------------ buttons

        void OnPause()
        {
            if (m_Flow) m_Flow.TogglePause();
            // Resuming closes a menu that was only open because of the pause.
            if (!GameUIBridge.IsPaused) m_Pinned = false;
        }

        void OnHint()
        {
            if (!m_Hints) return;
            m_HintText.text = m_Hints.NextHint();
            m_HintUntil = Time.unscaledTime + m_HintSeconds;
        }

        void OnSeated()
        {
            if (m_Comfort) m_Comfort.SetSeated(!GameUIBridge.IsSeated);
        }

        void OnRestart()
        {
            if (Time.unscaledTime <= m_RestartArmedUntil)
            {
                if (m_Flow) m_Flow.Restart();
                return;
            }
            m_RestartArmedUntil = Time.unscaledTime + m_ConfirmSeconds;
            m_RestartLabel.text = "Tap again";
        }

        void OnQuit()
        {
            if (Time.unscaledTime <= m_QuitArmedUntil)
            {
                if (m_Flow) m_Flow.Quit();
                return;
            }
            m_QuitArmedUntil = Time.unscaledTime + m_ConfirmSeconds;
            m_QuitLabel.text = "Tap again";
        }

        // ------------------------------------------------------------------ labels

        void OnBridgeChanged(bool _) => Refresh();
        void OnStageChanged(GameStage _) => Refresh();

        void Refresh()
        {
            if (m_PauseLabel) m_PauseLabel.text = GameUIBridge.IsPaused ? "Resume" : "Pause";
            if (m_SeatedLabel) m_SeatedLabel.text = GameUIBridge.IsSeated ? "Seated" : "Standing";
            if (m_StatusText) m_StatusText.text = GameUIBridge.IsPaused ? "PAUSED" : HintSystem.StatusLine();
            if (m_HintText && m_HintUntil <= 0f) m_HintText.text = DefaultHintText;
        }
    }
}

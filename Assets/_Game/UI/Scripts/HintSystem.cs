using UnityEngine;

namespace LightsOut.UI
{
    /// <summary>
    /// One hint per stage of the escape, plus a stronger second hint if the player asks twice.
    /// Texts are editable in the Inspector (index = GameStage).
    ///
    /// Players who are stuck rarely open a menu, so hints also come to them: after a stretch with
    /// no progress the next hint pops up on the notice panel, and each new stage briefly shows
    /// what to do next. Paused time doesn't count.
    /// </summary>
    public class HintSystem : MonoBehaviour
    {
        [SerializeField, TextArea(2, 4)]
        string[] m_FirstHints =
        {
            "Your flashlight is on the table in front of you. Reach out and grab it.",
            "Listen. The fuses hum. Turn your head to find the sound, then light it up.",
            "Plug each fuse into the metal fuse box by the door.",
            "All 3 fuses are in. Pull the breaker lever down with both hands.",
            "Shine your flashlight across the walls. The door code only shows in the beam.",
            "You escaped! Restart from this menu to play again.",
        };

        [SerializeField, TextArea(2, 4)]
        string[] m_SecondHints =
        {
            "Squeeze the grip button (or pinch with your hand) while touching the flashlight.",
            "One fuse is inside the drawer, one is on the high shelf (point at it and grab from afar), and one is hiding somewhere else in the room.",
            "Hold a fuse near an empty slot in the fuse box and let go. It snaps in.",
            "The breaker is beside the fuse box. Grab the handle with both hands and pull.",
            "Look around the walls while the lights are on (or sweep with the flashlight) to spot the red code, then type it on the keypad.",
            "Thanks for playing.",
        };

        [Header("Hints that come to the player")]
        [Tooltip("Seconds without progress before a hint pops up on its own. 0 turns automatic hints off.")]
        [SerializeField] float m_AutoHintAfter = 40f;
        [Tooltip("Seconds between later automatic hints while still stuck (the second one is more direct).")]
        [SerializeField] float m_AutoHintRepeat = 40f;
        [SerializeField] float m_AutoHintShowSeconds = 10f;
        [Tooltip("How long the \"Next step\" message stays up when a stage is completed.")]
        [SerializeField] float m_NextStepShowSeconds = 5f;
        [Tooltip("Where automatic hints are shown. Found in the scene if empty.")]
        [SerializeField] NoticePanel m_Notice;

        GameStage m_LastHintStage = (GameStage)(-1);
        int m_TimesAskedThisStage;
        GameStage m_LastSeenStage;
        int m_LastSeenFuses;
        float m_StuckSeconds;
        float m_NextAutoHintAt;

        public int HintsUsed { get; private set; }
        public int AutoHintsShown { get; private set; }

        void Awake()
        {
            if (!m_Notice) m_Notice = FindFirstObjectByType<NoticePanel>();
        }

        void OnEnable()
        {
            GameUIBridge.StageChanged += OnStageChanged;
            GameUIBridge.GameStarted += ResetStuckTimer;
            m_LastSeenStage = GameUIBridge.Stage;
            m_LastSeenFuses = GameUIBridge.FusesInserted;
            ResetStuckTimer();
        }

        void OnDisable()
        {
            GameUIBridge.StageChanged -= OnStageChanged;
            GameUIBridge.GameStarted -= ResetStuckTimer;
        }

        void Update()
        {
            if (m_AutoHintAfter <= 0f || !m_Notice) return;
            if (!GameUIBridge.HasStarted || GameUIBridge.Stage == GameStage.Escaped) return;

            // Time.deltaTime is zero while paused (time scale 0), so pausing doesn't trigger hints.
            m_StuckSeconds += Time.deltaTime;
            if (m_StuckSeconds < m_NextAutoHintAt) return;

            m_NextAutoHintAt = m_StuckSeconds + Mathf.Max(5f, m_AutoHintRepeat);
            string hint = TakeHint("auto_hint");
            AutoHintsShown++;
            m_Notice.ShowTimed("Hint", hint, m_AutoHintShowSeconds);
        }

        /// <summary>Returns the hint for the current stage; asking again in the same stage gives the more direct one.</summary>
        public string NextHint()
        {
            string hint = TakeHint("hint");
            HintsUsed++;
            ResetStuckTimer(); // they just got help; give them time to use it
            return hint;
        }

        string TakeHint(string logEvent)
        {
            var stage = GameUIBridge.Stage;
            if (stage != m_LastHintStage)
            {
                m_LastHintStage = stage;
                m_TimesAskedThisStage = 0;
            }

            int i = Mathf.Clamp((int)stage, 0, m_FirstHints.Length - 1);
            string hint = m_TimesAskedThisStage == 0 || i >= m_SecondHints.Length ? m_FirstHints[i] : m_SecondHints[i];
            m_TimesAskedThisStage++;
            TestSessionLogger.Log(logEvent, stage.ToString(), m_TimesAskedThisStage);
            return hint;
        }

        void OnStageChanged(GameStage stage)
        {
            bool newStage = stage != m_LastSeenStage;
            bool fuseAdded = GameUIBridge.FusesInserted > m_LastSeenFuses;
            m_LastSeenStage = stage;
            m_LastSeenFuses = GameUIBridge.FusesInserted;
            if (!newStage && !fuseAdded) return;

            ResetStuckTimer(); // progress
            if (!GameUIBridge.HasStarted || !m_Notice || stage == GameStage.Escaped) return;

            if (newStage)
                m_Notice.ShowTimed("Next step", ObjectiveLine(), m_NextStepShowSeconds);
            else
                m_Notice.ShowTimed("Fuse in!", ObjectiveLine(), m_NextStepShowSeconds * 0.6f);
        }

        void ResetStuckTimer()
        {
            m_StuckSeconds = 0f;
            m_NextAutoHintAt = m_AutoHintAfter;
        }

        /// <summary>One-line status for the menu, e.g. "Fuses 2/3".</summary>
        public static string StatusLine()
        {
            switch (GameUIBridge.Stage)
            {
                case GameStage.GrabFlashlight: return "Find your flashlight";
                case GameStage.FindFuses:
                case GameStage.InsertFuses: return $"Fuses {GameUIBridge.FusesInserted}/{GameUIBridge.FuseCount}";
                case GameStage.PullBreaker: return "Fuses 3/3 - pull the breaker";
                case GameStage.EnterCode: return "Lights on - find the code";
                default: return "Escaped!";
            }
        }

        /// <summary>What to do right now, in one plain sentence, for first-time players.</summary>
        public static string ObjectiveLine()
        {
            switch (GameUIBridge.Stage)
            {
                case GameStage.GrabFlashlight: return "Grab the flashlight on the table.";
                case GameStage.FindFuses: return "Find the 3 humming fuses. Follow the sound.";
                case GameStage.InsertFuses:
                    return $"Plug the fuses into the fuse box by the door ({GameUIBridge.FusesInserted}/{GameUIBridge.FuseCount} in).";
                case GameStage.PullBreaker: return "All fuses are in. Pull the breaker lever.";
                case GameStage.EnterCode: return "The power is on. Find the door code and type it on the keypad.";
                default: return "You escaped!";
            }
        }
    }
}

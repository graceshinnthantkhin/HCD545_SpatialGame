using UnityEngine;

namespace LightsOut.UI
{
    /// <summary>
    /// One hint per stage of the escape, plus a stronger second hint if the player asks twice.
    /// Texts are editable in the Inspector (index = GameStage).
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

        GameStage m_LastHintStage = (GameStage)(-1);
        int m_TimesAskedThisStage;

        public int HintsUsed { get; private set; }

        /// <summary>Returns the hint for the current stage; asking again in the same stage gives the more direct one.</summary>
        public string NextHint()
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
            HintsUsed++;
            TestSessionLogger.Log("hint", stage.ToString(), m_TimesAskedThisStage);
            return hint;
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
    }
}

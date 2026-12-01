using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LightsOut.UI
{
    /// <summary>
    /// Measures poke reliability for the test log (top rubric level): a 22 mm target jumps to a
    /// random spot on a board for N trials. Poking the target is a hit; poking the board around it
    /// is a miss. Results go to the on-screen summary and the CSV log.
    /// </summary>
    public class PokeReliabilityTest : MonoBehaviour
    {
        [SerializeField] RectTransform m_Board;
        [SerializeField] Button m_BoardButton;
        [SerializeField] Button m_Target;
        [SerializeField] Button m_BeginButton;
        [SerializeField] TMP_Text m_Status;
        [SerializeField] int m_Trials = 20;
        [Tooltip("Minimum time between counted pokes, to ignore the double-trigger from one poke.")]
        [SerializeField] float m_Debounce = 0.25f;

        int m_Trial;
        int m_Hits;
        int m_Misses;
        float m_TrialStart;
        float m_TotalHitTime;
        float m_LastPoke;
        bool m_Running;

        void Awake()
        {
            UIButtonFeedback.AttachTo(gameObject);
            m_BeginButton.onClick.AddListener(Begin);
            m_Target.onClick.AddListener(OnHit);
            m_BoardButton.onClick.AddListener(OnMiss);
            m_Target.gameObject.SetActive(false);
            m_Status.text = $"Poke test: {m_Trials} trials.\nTap Begin.";
        }

        void OnEnable() => XRRig.AssignEventCamera(gameObject);

        public void Begin()
        {
            m_Trial = m_Hits = m_Misses = 0;
            m_TotalHitTime = 0f;
            m_Running = true;
            m_BeginButton.gameObject.SetActive(false);
            m_Target.gameObject.SetActive(true);
            TestSessionLogger.Log("poke_test_begin", "", m_Trials);
            NextTrial();
        }

        void NextTrial()
        {
            if (m_Trial >= m_Trials)
            {
                Finish();
                return;
            }
            m_Trial++;
            var target = (RectTransform)m_Target.transform;
            Vector2 half = (m_Board.rect.size - target.rect.size) * 0.5f;
            target.anchoredPosition = new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y));
            m_TrialStart = Time.unscaledTime;
            m_Status.text = $"Trial {m_Trial}/{m_Trials}   Hits {m_Hits}   Misses {m_Misses}";
        }

        bool Debounced()
        {
            if (!m_Running || Time.unscaledTime - m_LastPoke < m_Debounce) return false;
            m_LastPoke = Time.unscaledTime;
            return true;
        }

        void OnHit()
        {
            if (!Debounced()) return;
            float t = Time.unscaledTime - m_TrialStart;
            m_Hits++;
            m_TotalHitTime += t;
            TestSessionLogger.Log("poke_trial", $"hit #{m_Trial}", t);
            NextTrial();
        }

        void OnMiss()
        {
            if (!Debounced()) return;
            m_Misses++;
            TestSessionLogger.Log("poke_trial", $"miss #{m_Trial}");
            m_Status.text = $"Trial {m_Trial}/{m_Trials}   Hits {m_Hits}   Misses {m_Misses}";
        }

        void Finish()
        {
            m_Running = false;
            m_Target.gameObject.SetActive(false);
            m_BeginButton.gameObject.SetActive(true);
            int attempts = m_Hits + m_Misses;
            float rate = attempts > 0 ? 100f * m_Hits / attempts : 0f;
            float avg = m_Hits > 0 ? m_TotalHitTime / m_Hits : 0f;
            m_Status.text = $"Done. {m_Hits} hits / {attempts} pokes = {rate:0}% accuracy\nAverage time to hit {avg:0.00} s";
            TestSessionLogger.Log("poke_test_result", $"{m_Hits}/{attempts}", rate);
        }
    }
}

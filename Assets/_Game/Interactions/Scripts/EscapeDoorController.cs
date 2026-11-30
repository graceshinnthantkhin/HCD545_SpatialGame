using System.Collections;
using LightsOut.Environment;
using LightsOut.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LightsOut.Interactions
{
    /// <summary>
    /// Opens Member B's <c>Room/DoorPivot</c> outward, triggers <c>Room/Audio/DoorCreak</c>,
    /// displays the 3D Win Screen with escape time and Play Again button, and notifies
    /// <see cref="GameUIBridge.NotifyGameWon"/>.
    /// </summary>
    public class EscapeDoorController : MonoBehaviour
    {
        [Header("Door Reference")]
        [SerializeField] private Transform doorPivot;
        [SerializeField] private SpatialAudioEmitter doorCreakAudio;
        [SerializeField, Tooltip("Outward Y swing angle in degrees (negative swings outward toward +Z).")]
        private float openAngleY = -95f;
        [SerializeField] private float openDuration = 1.8f;

        [Header("Win Screen")]
        [SerializeField] private GameObject winPanelRoot;
        [SerializeField] private TMP_Text winSummaryLabel;
        [SerializeField] private Button playAgainButton;

        public bool IsOpen { get; private set; }

        private float m_RunStartTime;
        private Quaternion m_ClosedRot;

        private void Awake()
        {
            if (winPanelRoot) winPanelRoot.SetActive(false);
            if (playAgainButton) playAgainButton.onClick.AddListener(RestartScene);
        }

        private void OnEnable()
        {
            GameUIBridge.GameStarted += OnGameStarted;
        }

        private void OnDisable()
        {
            GameUIBridge.GameStarted -= OnGameStarted;
        }

        private void Start()
        {
            m_RunStartTime = Time.time;

            if (!doorPivot)
            {
                var found = GameObject.Find("DoorPivot");
                if (found) doorPivot = found.transform;
            }
            if (doorPivot) m_ClosedRot = doorPivot.localRotation;

            if (!doorCreakAudio)
            {
                var creak = GameObject.Find("DoorCreak");
                if (creak) doorCreakAudio = creak.GetComponent<SpatialAudioEmitter>();
            }
        }

        private void OnGameStarted()
        {
            m_RunStartTime = Time.time;
        }

        public void SetReferences(Transform pivot, SpatialAudioEmitter creak, GameObject panel, TMP_Text summary, Button restartBtn)
        {
            doorPivot = pivot;
            doorCreakAudio = creak;
            winPanelRoot = panel;
            winSummaryLabel = summary;
            playAgainButton = restartBtn;
        }

        public void OpenDoorAndWin()
        {
            if (IsOpen) return;
            IsOpen = true;

            if (doorCreakAudio) doorCreakAudio.Play();
            StartCoroutine(SwingDoorAndShowWin());
        }

        private IEnumerator SwingDoorAndShowWin()
        {
            Quaternion targetRot = m_ClosedRot * Quaternion.Euler(0f, openAngleY, 0f);
            float elapsed = 0f;

            while (elapsed < openDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / openDuration);
                float eased = 1f - Mathf.Pow(1f - u, 3f); // cubic ease-out
                if (doorPivot)
                    doorPivot.localRotation = Quaternion.Slerp(m_ClosedRot, targetRot, eased);
                yield return null;
            }

            if (doorPivot) doorPivot.localRotation = targetRot;

            ShowWinPanel();
            GameUIBridge.NotifyGameWon();
        }

        private void ShowWinPanel()
        {
            if (!winPanelRoot) return;

            float elapsed = Mathf.Max(0f, Time.time - m_RunStartTime);
            int mins = Mathf.FloorToInt(elapsed / 60f);
            int secs = Mathf.FloorToInt(elapsed % 60f);

            if (winSummaryLabel)
            {
                winSummaryLabel.text = $"You restored the power and escaped!\nTime: {mins:00}:{secs:00}";
            }

            // Position cleanly in front of the player at comfortable reading distance (0.95 m)
            Transform head = XRRig.Head;
            if (head)
            {
                Vector3 fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
                if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
                fwd.Normalize();
                Vector3 targetPos = head.position + fwd * 0.95f;
                targetPos.y = Mathf.Clamp(head.position.y - 0.05f, 1.05f, 1.75f);
                winPanelRoot.transform.position = targetPos;
                winPanelRoot.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            }

            winPanelRoot.SetActive(true);
            XRRig.AssignEventCamera(winPanelRoot);
        }

        private void RestartScene()
        {
            var flow = FindFirstObjectByType<GameFlowController>();
            if (flow)
            {
                flow.Restart();
                return;
            }

            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

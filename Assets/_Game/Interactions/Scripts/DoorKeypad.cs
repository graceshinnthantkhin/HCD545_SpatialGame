using System.Collections;
using LightsOut.Environment;
using LightsOut.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace LightsOut.Interactions
{
    /// <summary>
    /// 3D poke door keypad mounted at Member B's KeypadAnchor.
    /// Stays unpowered ("NO POWER") until the breaker is pulled, then accepts 4-digit input
    /// and validates against <see cref="PuzzleSettings.DoorCode"/> ("4071").
    /// Correct code unlocks the escape door via <see cref="EscapeDoorController"/>.
    /// </summary>
    public class DoorKeypad : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Display & LED")]
        [SerializeField] private TMP_Text displayLabel;
        [SerializeField] private Renderer statusLed;

        [Header("Links")]
        [SerializeField] private EscapeDoorController escapeDoor;
        [SerializeField] private RoomLightingController roomLighting;
        [SerializeField] private bool requirePower = true;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip beepClip;
        [SerializeField] private AudioClip errorClip;
        [SerializeField] private AudioClip unlockClip;

        public UnityEvent onCodeAccepted;
        public UnityEvent onCodeRejected;

        public bool IsPowered { get; private set; }
        public bool IsUnlocked { get; private set; }

        private string m_Entered = string.Empty;
        private bool m_ShowingFeedback;
        private MaterialPropertyBlock m_Block;

        private void Awake()
        {
            m_Block = new MaterialPropertyBlock();

            if (!audioSource)
            {
                audioSource = GetComponent<AudioSource>();
                if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
                audioSource.minDistance = 0.25f;
                audioSource.maxDistance = 5f;
            }

            if (statusLed && statusLed.sharedMaterial)
                statusLed.sharedMaterial.EnableKeyword("_EMISSION");

            if (displayLabel)
            {
                displayLabel.alignment = TextAlignmentOptions.Center;
                displayLabel.textWrappingMode = TextWrappingModes.NoWrap;
                displayLabel.enableAutoSizing = true;
                displayLabel.fontSizeMin = 0.06f;
                displayLabel.fontSizeMax = 0.20f;
                displayLabel.margin = Vector4.zero;
                displayLabel.rectTransform.sizeDelta = new Vector2(0.124f, 0.034f);
                displayLabel.transform.localPosition = new Vector3(0f, 0.084f, 0.0115f);
            }
        }

        private void Start()
        {
            if (!escapeDoor) escapeDoor = FindFirstObjectByType<EscapeDoorController>();
            if (!roomLighting) roomLighting = FindFirstObjectByType<RoomLightingController>();
            if (roomLighting)
            {
                roomLighting.onLightsOn.AddListener(HandleLightsOn);
                if (roomLighting.IsLit) IsPowered = true;
            }
            if (!requirePower) IsPowered = true;

            RefreshDisplay();
        }

        private void OnDestroy()
        {
            if (roomLighting) roomLighting.onLightsOn.RemoveListener(HandleLightsOn);
        }

        private void HandleLightsOn() => SetPowerOn(true);

        public void SetPowerOn(bool powered)
        {
            IsPowered = powered;
            RefreshDisplay();
        }

        public void SetLinks(EscapeDoorController door, RoomLightingController lighting)
        {
            escapeDoor = door;
            roomLighting = lighting;
        }

        public void PressKey(string key)
        {
            if (GameUIBridge.IsPaused || IsUnlocked || m_ShowingFeedback) return;

            if (!IsPowered)
            {
                PlayClip(errorClip ? errorClip : ProceduralSfx.ErrorBuzz, 0.45f, 0.85f);
                return;
            }

            if (key == "CLR")
            {
                m_Entered = string.Empty;
                PlayClip(beepClip ? beepClip : ProceduralSfx.KeyBeep, 0.5f, 0.78f);
                RefreshDisplay();
                return;
            }

            if (key == "OK")
            {
                ValidateCode();
                return;
            }

            // Digit 0-9
            int maxLen = PuzzleSettings.DoorCode.Length;
            if (m_Entered.Length < maxLen)
            {
                m_Entered += key;
                PlayClip(beepClip ? beepClip : ProceduralSfx.KeyBeep, 0.55f, 1.0f + m_Entered.Length * 0.04f);
                RefreshDisplay();

                // Auto-submit once 4 digits are entered for smooth VR flow
                if (m_Entered.Length == maxLen)
                    ValidateCode();
            }
        }

        private void ValidateCode()
        {
            if (m_Entered == PuzzleSettings.DoorCode)
            {
                IsUnlocked = true;
                SetLed(new Color(0.2f, 2.2f, 0.4f));
                if (displayLabel)
                {
                    displayLabel.text = "UNLOCKED";
                    displayLabel.color = new Color(0.35f, 1f, 0.45f);
                }

                PlayClip(unlockClip ? unlockClip : ProceduralSfx.UnlockChime, 0.85f, 1f);
                onCodeAccepted?.Invoke();

                if (escapeDoor) escapeDoor.OpenDoorAndWin();
                else GameUIBridge.NotifyGameWon();
            }
            else
            {
                PlayClip(errorClip ? errorClip : ProceduralSfx.ErrorBuzz, 0.75f, 1f);
                onCodeRejected?.Invoke();
                StartCoroutine(ShowWrongFeedback());
            }
        }

        private IEnumerator ShowWrongFeedback()
        {
            m_ShowingFeedback = true;
            SetLed(new Color(2.0f, 0.1f, 0.1f));
            if (displayLabel)
            {
                displayLabel.text = "WRONG";
                displayLabel.color = new Color(1f, 0.25f, 0.25f);
            }

            yield return new WaitForSeconds(0.95f);

            m_Entered = string.Empty;
            m_ShowingFeedback = false;
            RefreshDisplay();
        }

        private void RefreshDisplay()
        {
            if (IsUnlocked) return;

            if (!IsPowered)
            {
                SetLed(new Color(0.55f, 0.05f, 0.05f));
                if (displayLabel)
                {
                    displayLabel.text = "NO POWER";
                    displayLabel.color = new Color(0.75f, 0.25f, 0.25f);
                }
                return;
            }

            SetLed(new Color(0.15f, 0.9f, 1.4f));
            if (displayLabel)
            {
                int len = PuzzleSettings.DoorCode.Length;
                string padded = m_Entered.PadRight(len, '-');
                displayLabel.text = padded;
                displayLabel.color = new Color(0.55f, 0.95f, 1f);
            }
        }

        private void SetLed(Color emission)
        {
            if (!statusLed) return;
            statusLed.GetPropertyBlock(m_Block);
            m_Block.SetColor(EmissionColorId, emission);
            statusLed.SetPropertyBlock(m_Block);
        }

        private void PlayClip(AudioClip clip, float volume, float pitch)
        {
            if (!audioSource || !clip) return;
            audioSource.pitch = pitch;
            audioSource.PlayOneShot(clip, volume);
        }
    }
}

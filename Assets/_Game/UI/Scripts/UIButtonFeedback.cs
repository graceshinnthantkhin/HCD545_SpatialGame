using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LightsOut.UI
{
    /// <summary>
    /// Feedback for every 3D UI button, matching Member A's InteractableFeedback convention:
    ///   hover   - blue tint (Button colour transition) + soft tick + light haptic
    ///   select  - bright tint (Button colour transition) + click + stronger haptic
    ///   release - short green flash over the button
    /// Sounds play at the button (3D) and ignore the pause, so the menu still answers while paused.
    /// Haptics go to the controller that hovered or pressed; tracked hands get the sound only.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class UIButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler
    {
        static readonly Color s_ReleaseColor = new(0.35f, 0.95f, 0.5f, 0.55f);
        const float ReleaseSeconds = 0.22f;

        static AudioClip s_Tick;
        static AudioClip s_Click;

        Selectable m_Selectable;
        AudioSource m_Audio;
        Image m_Flash;
        float m_FlashUntil = -1f;

        /// <summary>Adds feedback to every button under root that doesn't have it yet.</summary>
        public static void AttachTo(GameObject root)
        {
            foreach (var s in root.GetComponentsInChildren<Selectable>(true))
                if (!s.GetComponent<UIButtonFeedback>()) s.gameObject.AddComponent<UIButtonFeedback>();
        }

        void Awake()
        {
            m_Selectable = GetComponent<Selectable>();

            m_Audio = gameObject.AddComponent<AudioSource>();
            m_Audio.playOnAwake = false;
            m_Audio.spatialBlend = 1f;
            m_Audio.minDistance = 0.3f;
            m_Audio.maxDistance = 4f;
            m_Audio.rolloffMode = AudioRolloffMode.Linear;
            m_Audio.ignoreListenerPause = true;

            var flash = new GameObject("ReleaseFlash", typeof(RectTransform), typeof(Image));
            flash.transform.SetParent(transform, false);
            var rt = (RectTransform)flash.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            m_Flash = flash.GetComponent<Image>();
            var target = m_Selectable.targetGraphic as Image;
            if (target)
            {
                m_Flash.sprite = target.sprite;
                m_Flash.type = target.type;
                m_Flash.pixelsPerUnitMultiplier = target.pixelsPerUnitMultiplier;
            }
            m_Flash.raycastTarget = false;
            m_Flash.color = Color.clear;
            flash.transform.SetAsFirstSibling(); // behind the label, above the button background
        }

        void OnDisable()
        {
            m_FlashUntil = -1f;
            if (m_Flash) m_Flash.color = Color.clear;
        }

        void Update()
        {
            if (m_FlashUntil < 0f) return;
            float left = m_FlashUntil - Time.unscaledTime;
            if (left <= 0f)
            {
                m_FlashUntil = -1f;
                m_Flash.color = Color.clear;
                return;
            }
            var c = s_ReleaseColor;
            c.a *= left / ReleaseSeconds;
            m_Flash.color = c;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!m_Selectable.IsInteractable()) return;
            Play(Tick, 0.25f);
            Haptic(eventData, 0.12f, 0.03f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!m_Selectable.IsInteractable()) return;
            Play(Click, 0.6f);
            Haptic(eventData, 0.45f, 0.07f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!m_Selectable.IsInteractable()) return;
            m_FlashUntil = Time.unscaledTime + ReleaseSeconds;
            Haptic(eventData, 0.15f, 0.04f);
        }

        void Play(AudioClip clip, float volume)
        {
            if (m_Audio && clip) m_Audio.PlayOneShot(clip, volume);
        }

        static void Haptic(PointerEventData eventData, float amplitude, float duration)
        {
            if (eventData is not TrackedDeviceEventData tracked) return;
            if (tracked.interactor is not Component interactor) return;
            var player = interactor.GetComponentInParent<HapticImpulsePlayer>();
            if (player) player.SendHapticImpulse(amplitude, duration);
        }

        // ------------------------------------------------------------ generated clips (no audio assets)

        static AudioClip Tick => s_Tick ? s_Tick : (s_Tick = Tone("UI Tick", 0.025f, 2400f, 0.5f));
        static AudioClip Click => s_Click ? s_Click : (s_Click = Tone("UI Click", 0.05f, 1300f, 0.9f));

        static AudioClip Tone(string name, float seconds, float hz, float gain)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(seconds * rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Exp(-t * 9f / seconds);        // fast decay
                float attack = Mathf.Clamp01(i / (rate * 0.002f)); // 2 ms fade-in, no click artefact
                data[i] = Mathf.Sin(2f * Mathf.PI * hz * t) * env * attack * gain;
            }
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Tick = null;
            s_Click = null;
        }
    }
}

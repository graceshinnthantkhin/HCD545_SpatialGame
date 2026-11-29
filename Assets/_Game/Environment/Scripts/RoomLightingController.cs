using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace LightsOut.Environment
{
    /// <summary>
    /// Switches the room between "power off" (dark, flashlight only) and "power on".
    /// Member A's breaker lever calls <see cref="TurnOn"/> when all 3 fuses are in.
    ///
    /// The room lights are realtime but have no shadows, and they are off for most of
    /// the game, which keeps the frame cost low on Quest 3.
    /// </summary>
    public class RoomLightingController : MonoBehaviour
    {
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("What turns on")]
        [SerializeField] Light[] roomLights;
        [SerializeField] Renderer[] emissiveRenderers;
        [SerializeField, ColorUsage(false, true)] Color emissionOn = new Color(3f, 2.5f, 1.8f);

        [Header("Ambient light")]
        [SerializeField] Color darkAmbient = new Color(0.015f, 0.015f, 0.025f);
        [SerializeField] Color litAmbient = new Color(0.22f, 0.2f, 0.18f);

        [Header("Power-up effect")]
        [SerializeField] bool startLit;
        [SerializeField, Min(0f)] float fadeDuration = 1.2f;
        [SerializeField] bool flickerOnPowerUp = true;
        [SerializeField] AudioSource powerOnSound;

        public UnityEvent onLightsOn;
        public UnityEvent onLightsOff;

        public bool IsLit { get; private set; }

        float[] _targetIntensities;
        MaterialPropertyBlock _block;
        Coroutine _transition;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _targetIntensities = new float[roomLights.Length];
            for (int i = 0; i < roomLights.Length; i++)
                _targetIntensities[i] = roomLights[i] ? roomLights[i].intensity : 0f;

            RenderSettings.ambientMode = AmbientMode.Flat;
            IsLit = startLit;
            Apply(startLit ? 1f : 0f);
        }

        public void TurnOn() => SetLightsOn(true);
        public void TurnOff() => SetLightsOn(false);

        public void SetLightsOn(bool on)
        {
            if (on == IsLit) return;
            IsLit = on;

            if (_transition != null) StopCoroutine(_transition);
            _transition = StartCoroutine(Transition(on));

            if (on)
            {
                if (powerOnSound) powerOnSound.Play();
                onLightsOn?.Invoke();
            }
            else
            {
                onLightsOff?.Invoke();
            }
        }

        IEnumerator Transition(bool on)
        {
            if (on && flickerOnPowerUp)
            {
                float[] flicker = { 0.6f, 0f, 0.3f, 0f, 0.8f, 0.1f };
                foreach (float level in flicker)
                {
                    Apply(level);
                    yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
                }
            }

            float from = on ? 0f : 1f, to = on ? 1f : 0f;
            for (float t = 0f; t < fadeDuration; t += Time.deltaTime)
            {
                Apply(Mathf.Lerp(from, to, t / fadeDuration));
                yield return null;
            }
            Apply(to);
            _transition = null;
        }

        void Apply(float level)
        {
            for (int i = 0; i < roomLights.Length; i++)
            {
                var light = roomLights[i];
                if (!light) continue;
                light.intensity = _targetIntensities[i] * level;
                light.enabled = level > 0.001f;
            }

            foreach (var r in emissiveRenderers)
            {
                if (!r) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(EmissionColorId, emissionOn * level);
                r.SetPropertyBlock(_block);
            }

            RenderSettings.ambientLight = Color.Lerp(darkAmbient, litAmbient, level);
        }
    }
}

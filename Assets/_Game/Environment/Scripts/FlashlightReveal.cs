using TMPro;
using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// Makes hidden writing (the door code) visible only while a flashlight beam points at it.
    /// A dimmer flashlight reveals it less, so it ties in with shake-to-recharge.
    ///
    /// Put it on the object holding the writing: it fades every TextMeshPro text in its
    /// children, and any child renderer whose material uses a transparent _BaseColor.
    /// </summary>
    public class FlashlightReveal : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Flashlight intensity at which the writing is fully visible.")]
        [SerializeField, Min(0.01f)] float fullRevealIntensity = 1.5f;

        [Tooltip("Fraction of the cone (0-1) that reveals fully; it fades out towards the edge.")]
        [SerializeField, Range(0f, 1f)] float innerCone = 0.6f;

        [Tooltip("Seconds to fade in or out.")]
        [SerializeField, Min(0.01f)] float fadeTime = 0.25f;

        [Tooltip("Stays visible after it has been fully revealed once.")]
        [SerializeField] bool stayRevealed;

        [Tooltip("Also becomes clearly visible once the room lights are switched on via the breaker.")]
        [SerializeField] bool revealWhenLightsOn;

        TMP_Text[] _texts;
        Renderer[] _renderers;
        Color[] _textColors;
        Color[] _rendererColors;
        MaterialPropertyBlock _block;
        RoomLightingController _roomLighting;
        float _visibility;
        bool _wasFullyRevealed;

        /// <summary>0 = hidden, 1 = fully visible.</summary>
        public float Visibility => _visibility;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _roomLighting = FindFirstObjectByType<RoomLightingController>();

            // Always ensure the escape door code stays legible once found OR once room power is restored.
            if (name.IndexOf("DoorCode", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                stayRevealed = true;
                revealWhenLightsOn = true;
                fullRevealIntensity = Mathf.Min(fullRevealIntensity, 0.8f);
            }

            _texts = GetComponentsInChildren<TMP_Text>(true);
            _textColors = new Color[_texts.Length];
            for (int i = 0; i < _texts.Length; i++)
            {
                _textColors[i] = _texts[i].color;
                if (revealWhenLightsOn && _textColors[i].r < 0.8f)
                    _textColors[i] = new Color(0.9f, 0.12f, 0.09f, 1f);
            }

            // TextMeshPro has its own MeshRenderer; it is faded through its text colour instead.
            _renderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(true),
                r => !r.TryGetComponent<TMP_Text>(out _));
            _rendererColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                var mat = _renderers[i].sharedMaterial;
                _rendererColors[i] = mat && mat.HasProperty(BaseColorId) ? mat.GetColor(BaseColorId) : Color.white;
            }

            Apply(0f);
        }

        void Update()
        {
            if (!_roomLighting && revealWhenLightsOn)
                _roomLighting = FindFirstObjectByType<RoomLightingController>();

            bool litReveal = revealWhenLightsOn && _roomLighting != null && _roomLighting.IsLit;
            float target = (_wasFullyRevealed || litReveal) ? 1f : BeamStrength();
            _visibility = Mathf.MoveTowards(_visibility, target, Time.deltaTime / fadeTime);
            if (stayRevealed && _visibility >= 0.85f) _wasFullyRevealed = true;
            Apply(_visibility);
        }

        float BeamStrength()
        {
            float best = 0f;
            Vector3 p = transform.position;

            foreach (var beam in FlashlightBeam.Active)
            {
                if (!beam.IsLit) continue;
                var light = beam.Light;
                Vector3 toTarget = p - light.transform.position;
                float distance = toTarget.magnitude;
                if (distance > light.range) continue;

                float halfAngle = light.spotAngle * 0.5f;
                float angle = Vector3.Angle(light.transform.forward, toTarget);
                if (angle > halfAngle) continue;

                float coneFactor = 1f - Mathf.InverseLerp(halfAngle * innerCone, halfAngle, angle);
                float distanceFactor = 1f - Mathf.Pow(distance / light.range, 2f);
                float brightness = Mathf.Clamp01(light.intensity / fullRevealIntensity);
                best = Mathf.Max(best, coneFactor * distanceFactor * brightness);
            }
            return Mathf.Clamp01(best);
        }

        void Apply(float alpha)
        {
            for (int i = 0; i < _texts.Length; i++)
            {
                var c = _textColors[i];
                c.a *= alpha;
                _texts[i].color = c;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                var c = _rendererColors[i];
                c.a *= alpha;
                _renderers[i].GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                _renderers[i].SetPropertyBlock(_block);
                _renderers[i].enabled = alpha > 0.001f;
            }
        }
    }
}

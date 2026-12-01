using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// The old TV switches itself on while the player is looking away: flickering static, a cold
    /// glow and hiss. If the player looks at it for a moment it snaps off.
    /// </summary>
    public class HauntedTV : MonoBehaviour
    {
        static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] Renderer screen;
        [SerializeField] Light glow;
        [SerializeField] AudioSource hiss;
        [SerializeField] float firstDelay = 20f;
        [SerializeField] Vector2 interval = new Vector2(20f, 40f);
        [SerializeField] float onDuration = 8f;
        [SerializeField] float lookOffTime = 1.2f;

        Transform _camera;
        MaterialPropertyBlock _block;
        bool _on;
        float _next, _offAt, _lookedSince = -1f;

        void Start()
        {
            _block = new MaterialPropertyBlock();
            _next = Time.time + firstDelay;
            SetOn(false);
        }

        void Update()
        {
            if (!_camera)
            {
                var cam = Camera.main;
                if (!cam) return;
                _camera = cam.transform;
            }
            float angle = Vector3.Angle(_camera.forward, transform.position - _camera.position);

            if (!_on)
            {
                if (Time.time >= _next && angle > 90f)
                {
                    SetOn(true);
                    _offAt = Time.time + onDuration;
                }
                return;
            }

            // Static: jump the noise texture around and flicker the brightness.
            float flicker = 0.6f + 0.4f * Random.value;
            screen.GetPropertyBlock(_block);
            _block.SetVector(BaseMapStId, new Vector4(1f, 1f, Random.value, Random.value));
            _block.SetColor(BaseColorId, new Color(0.75f, 0.85f, 1f) * flicker);
            screen.SetPropertyBlock(_block);
            if (glow) glow.intensity = 0.8f * flicker;

            if (angle < 25f) { if (_lookedSince < 0f) _lookedSince = Time.time; }
            else _lookedSince = -1f;

            if (Time.time > _offAt || (_lookedSince >= 0f && Time.time - _lookedSince > lookOffTime))
            {
                SetOn(false);
                _next = Time.time + Random.Range(interval.x, interval.y);
            }
        }

        /// <summary>Turns the TV on now for a few seconds, wherever the player is looking.</summary>
        public void ForceOn(float seconds)
        {
            SetOn(true);
            _offAt = Time.time + seconds;
        }

        void SetOn(bool on)
        {
            _on = on;
            _lookedSince = -1f;
            if (screen) screen.enabled = on;
            if (glow) glow.enabled = on;
            if (hiss) { if (on) hiss.Play(); else hiss.Stop(); }
        }
    }
}

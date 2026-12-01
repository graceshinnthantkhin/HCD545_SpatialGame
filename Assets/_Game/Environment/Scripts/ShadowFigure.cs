using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace LightsOut.Environment
{
    /// <summary>
    /// A tall shadow figure with faint red eyes. It only appears somewhere the player is NOT
    /// looking (behind or beside them), stays while they stare at it in the dark, and vanishes
    /// the moment the flashlight beam touches it. Spatial: it depends on where the player looks
    /// and points the torch in 3D.
    /// </summary>
    public class ShadowFigure : MonoBehaviour
    {
        [SerializeField] Transform[] spots;
        [SerializeField] float firstAppearDelay = 12f;
        [SerializeField] Vector2 hiddenTime = new Vector2(10f, 25f);
        [SerializeField] float maxVisibleTime = 8f;
        [Tooltip("Only appears at spots at least this many degrees away from where the player looks.")]
        [SerializeField] float minAngleFromView = 75f;
        [SerializeField] AudioSource vanishSound;
        [Tooltip("Recorded stingers; one is picked at random each time it vanishes.")]
        [SerializeField] AudioClip[] stingers;
        [Tooltip("2D heartbeat that plays while the figure is visible.")]
        [SerializeField] AudioSource heartbeat;

        [Header("Jump scare when the power comes back")]
        [SerializeField] Transform powerOnSpot;
        [SerializeField] float powerOnDelay = 0.25f;
        [SerializeField] float powerOnDuration = 1.3f;

        public UnityEvent onAppear;
        public UnityEvent onVanish;

        Renderer[] _renderers;
        Transform _camera;
        bool _visible;
        float _nextAppear, _visibleSince, _ignoreFlashlightUntil;
        bool _approach;
        int _approachStep;

        public bool IsVisible => _visible;

        void Start()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            SetVisible(false);
            _nextAppear = Time.time + firstAppearDelay;
        }

        void Update()
        {
            if (!_camera)
            {
                var cam = Camera.main;
                if (!cam) return;
                _camera = cam.transform;
            }

            if (!_visible)
            {
                if (Time.time >= _nextAppear) TryAppear();
                return;
            }

            bool lit = Time.time >= _ignoreFlashlightUntil && HitByFlashlight();
            float limit = maxVisibleTimeOverride > 0f ? maxVisibleTimeOverride : maxVisibleTime;
            if (lit || Time.time - _visibleSince > limit) { maxVisibleTimeOverride = -1f; Vanish(); }
        }

        void TryAppear()
        {
            if (spots == null || spots.Length == 0) return;
            int start = Random.Range(0, spots.Length);
            for (int i = 0; i < spots.Length; i++)
            {
                var spot = spots[(start + i) % spots.Length];
                Vector3 to = spot.position + Vector3.up * 1.2f - _camera.position;
                if (Vector3.Angle(_camera.forward, to) < minAngleFromView) continue;

                // Stand at the spot (or closer, once it is approaching), facing the player.
                Vector3 pos = spot.position;
                if (_approach)
                {
                    _approachStep++;
                    Vector3 flat = spot.position - _camera.position;
                    flat.y = 0f;
                    float dist = Mathf.Max(0.9f, flat.magnitude - 0.45f * _approachStep);
                    pos = new Vector3(_camera.position.x, spot.position.y, _camera.position.z) + flat.normalized * dist;
                }
                Vector3 look = _camera.position - pos;
                look.y = 0f;
                transform.SetPositionAndRotation(pos,
                    look.sqrMagnitude > 0.001f ? Quaternion.LookRotation(look) : spot.rotation);
                SetVisible(true);
                _visibleSince = Time.time;
                onAppear?.Invoke();
                return;
            }
            _nextAppear = Time.time + 2f; // every spot is in view; try again shortly
        }

        bool HitByFlashlight()
        {
            Vector3 p = transform.position + Vector3.up * 1.2f;
            foreach (var beam in FlashlightBeam.Active)
            {
                if (!beam.IsLit) continue;
                var light = beam.Light;
                Vector3 to = p - light.transform.position;
                if (to.magnitude > light.range) continue;
                if (Vector3.Angle(light.transform.forward, to) < light.spotAngle * 0.5f) return true;
            }
            return false;
        }

        public void SetHiddenTime(Vector2 range) => hiddenTime = range;

        /// <summary>From now on every appearance is a step closer to the player.</summary>
        public void SetApproach(bool on) { _approach = on; _approachStep = 0; }

        /// <summary>Appear behind the player right now (if not already visible).</summary>
        public void AppearBehindNow()
        {
            if (_visible) return;
            if (!_camera && Camera.main) _camera = Camera.main.transform;
            if (_camera) TryAppear();
        }

        /// <summary>
        /// Extreme scare: stands right in front of the player's face for a moment, ignoring the
        /// flashlight, then vanishes with the stinger.
        /// </summary>
        public void FaceScare(float distance, float seconds)
        {
            if (!_camera && Camera.main) _camera = Camera.main.transform;
            if (!_camera) return;
            Vector3 fwd = _camera.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = _camera.up;
            fwd.Normalize();
            Vector3 feet = new Vector3(_camera.position.x, transform.position.y, _camera.position.z) + fwd * distance;
            transform.SetPositionAndRotation(feet, Quaternion.LookRotation(-fwd));
            SetVisible(true);
            _visibleSince = Time.time;
            _ignoreFlashlightUntil = Time.time + seconds;
            maxVisibleTimeOverride = seconds;
            onAppear?.Invoke();
        }

        float maxVisibleTimeOverride = -1f;

        /// <summary>
        /// Jump scare: while the lights flicker on, the figure stands in front of the door for a
        /// moment, then vanishes with a stinger. Hooked to RoomLightingController.onLightsOn.
        /// </summary>
        public void PowerOnScare()
        {
            if (powerOnSpot) StartCoroutine(PowerOnScareRoutine());
        }

        IEnumerator PowerOnScareRoutine()
        {
            yield return new WaitForSeconds(powerOnDelay);
            if (!_camera && Camera.main) _camera = Camera.main.transform;
            Vector3 look = _camera ? _camera.position - powerOnSpot.position : -powerOnSpot.forward;
            look.y = 0f;
            transform.SetPositionAndRotation(powerOnSpot.position,
                look.sqrMagnitude > 0.001f ? Quaternion.LookRotation(look) : powerOnSpot.rotation);
            SetVisible(true);
            _visibleSince = Time.time;
            onAppear?.Invoke();
            yield return new WaitForSeconds(powerOnDuration);
            if (_visible) Vanish();
        }

        void Vanish()
        {
            SetVisible(false);
            if (vanishSound)
            {
                if (stingers != null && stingers.Length > 0) vanishSound.clip = stingers[Random.Range(0, stingers.Length)];
                vanishSound.Play();
            }
            onVanish?.Invoke();
            _nextAppear = Time.time + Random.Range(hiddenTime.x, hiddenTime.y);
        }

        void SetVisible(bool visible)
        {
            _visible = visible;
            foreach (var r in _renderers) r.enabled = visible;
            if (heartbeat)
            {
                if (visible && !heartbeat.isPlaying) heartbeat.Play();
                else if (!visible) heartbeat.Stop();
            }
        }
    }
}

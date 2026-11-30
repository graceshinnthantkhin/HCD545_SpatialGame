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
        [SerializeField] float firstAppearDelay = 25f;
        [SerializeField] Vector2 hiddenTime = new Vector2(15f, 35f);
        [SerializeField] float maxVisibleTime = 8f;
        [Tooltip("Only appears at spots at least this many degrees away from where the player looks.")]
        [SerializeField] float minAngleFromView = 75f;
        [SerializeField] AudioSource vanishSound;

        public UnityEvent onAppear;
        public UnityEvent onVanish;

        Renderer[] _renderers;
        Transform _camera;
        bool _visible;
        float _nextAppear, _visibleSince;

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

            if (HitByFlashlight() || Time.time - _visibleSince > maxVisibleTime) Vanish();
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

                // Stand at the spot, facing the player.
                Vector3 look = _camera.position - spot.position;
                look.y = 0f;
                transform.SetPositionAndRotation(spot.position,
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

        void Vanish()
        {
            SetVisible(false);
            if (vanishSound) vanishSound.Play();
            onVanish?.Invoke();
            _nextAppear = Time.time + Random.Range(hiddenTime.x, hiddenTime.y);
        }

        void SetVisible(bool visible)
        {
            _visible = visible;
            foreach (var r in _renderers) r.enabled = visible;
        }
    }
}

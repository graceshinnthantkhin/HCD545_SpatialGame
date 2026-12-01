using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// The rocking chair starts rocking (and creaking) on its own while the player looks away,
    /// and stops quickly when they turn to look at it. Uses where the player's head points in 3D.
    /// </summary>
    public class HauntedRockingChair : MonoBehaviour
    {
        [Tooltip("Seconds after the game starts before the chair can move.")]
        [SerializeField] float startDelay = 8f;
        [Tooltip("Seconds the player must look away before it starts rocking.")]
        [SerializeField] float lookAwayTime = 2.5f;
        [Tooltip("Angle from the view direction counted as 'looking away' (behind the player).")]
        [SerializeField] float awayAngle = 80f;
        [Tooltip("Angle from the view direction counted as 'looking at it'.")]
        [SerializeField] float lookedAtAngle = 40f;
        [SerializeField] float maxAngle = 11f;
        [SerializeField] float period = 1.7f;
        [SerializeField] AudioSource creak;

        /// <summary>0 = still, 1 = rocking fully. The ghost in the chair fades with this.</summary>
        public float Amplitude01 => maxAngle > 0f ? _amplitude / maxAngle : 0f;

        Quaternion _baseRotation;
        Transform _camera;
        float _amplitude, _phase, _awaySince = -1f, _lastDirection;

        void Start() => _baseRotation = transform.localRotation;

        void Update()
        {
            if (!_camera)
            {
                var cam = Camera.main;
                if (!cam) return;
                _camera = cam.transform;
            }

            Vector3 toChair = transform.position + Vector3.up * 0.5f - _camera.position;
            float angle = Vector3.Angle(_camera.forward, toChair);
            bool lookedAt = angle < lookedAtAngle;

            if (angle > awayAngle) { if (_awaySince < 0f) _awaySince = Time.time; }
            else _awaySince = -1f;

            bool rock = Time.timeSinceLevelLoad > startDelay && _awaySince >= 0f &&
                        Time.time - _awaySince > lookAwayTime;

            // Builds up while unseen; when the player turns to look it is still rocking,
            // then slowly settles over about two seconds, so they catch it moving.
            float rate = lookedAt ? maxAngle * 0.45f : maxAngle * 0.6f;
            _amplitude = Mathf.MoveTowards(_amplitude, rock ? maxAngle : 0f, rate * Time.deltaTime);

            _phase += Time.deltaTime * Mathf.PI * 2f / period;
            transform.localRotation = _baseRotation * Quaternion.Euler(Mathf.Sin(_phase) * _amplitude, 0f, 0f);

            // Creak at each end of the swing.
            float direction = Mathf.Sign(Mathf.Cos(_phase));
            if (direction != _lastDirection && _amplitude > 1f && creak)
            {
                creak.pitch = Random.Range(0.9f, 1.1f);
                creak.volume = Mathf.Clamp01(_amplitude / maxAngle);
                creak.Play();
            }
            _lastDirection = direction;
        }
    }
}

using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// While the player looks away, an invisible hand flicks this object toward them:
    /// the rusted can clatters and rolls across the floor. Happens a few times per game.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Poltergeist : MonoBehaviour
    {
        [SerializeField] float firstDelay = 30f;
        [SerializeField] Vector2 interval = new Vector2(35f, 60f);
        [SerializeField] int maxTimes = 3;
        [SerializeField] float push = 0.9f;
        [SerializeField] AudioSource clatter;

        Rigidbody _rb;
        Transform _camera;
        Vector3 _home;
        Quaternion _homeRot;
        float _next;
        int _times;

        void Start()
        {
            _rb = GetComponent<Rigidbody>();
            _home = transform.position;
            _homeRot = transform.rotation;
            _next = Time.time + firstDelay;
        }

        void Update()
        {
            // Safety: if it ever leaves the room, put it back.
            if (transform.position.y < -1f || transform.position.magnitude > 4f)
            {
                _rb.linearVelocity = Vector3.zero;
                transform.SetPositionAndRotation(_home, _homeRot);
            }

            if (_times >= maxTimes || Time.time < _next) return;
            if (!_camera)
            {
                var cam = Camera.main;
                if (!cam) return;
                _camera = cam.transform;
            }
            if (Vector3.Angle(_camera.forward, transform.position - _camera.position) < 100f) return;

            Vector3 toPlayer = _camera.position - transform.position;
            toPlayer.y = 0f;
            _rb.isKinematic = false;
            _rb.AddForce((toPlayer.normalized + Vector3.up * 0.35f) * push, ForceMode.Impulse);
            _rb.AddTorque(Random.onUnitSphere * 0.05f, ForceMode.Impulse);
            if (clatter) clatter.Play();
            _times++;
            _next = Time.time + Random.Range(interval.x, interval.y);
        }
    }
}

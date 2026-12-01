using UnityEngine;

namespace LightsOut.UI
{
    /// <summary>
    /// Keeps a panel in front of the player at a fixed distance, but only re-centres once the head
    /// has turned past a threshold, so the panel feels placed in the world rather than glued to the face.
    ///
    /// Playtest fix: a panel 0.7 m ahead used to sink into the fuse box when the player stood close
    /// to it. Now, if a wall or piece of furniture is in the way, the panel comes closer and shrinks
    /// by the same amount, so it sits in front of the obstacle and still looks the same size.
    /// </summary>
    public class LazyHeadFollow : MonoBehaviour
    {
        [SerializeField] float m_Distance = 0.8f;
        [Tooltip("Metres below eye height.")]
        [SerializeField] float m_Drop = 0.15f;
        [Tooltip("Degrees the head can turn away before the panel follows.")]
        [SerializeField] float m_FollowAngle = 25f;
        [SerializeField] float m_Smoothing = 4f;
        [Tooltip("If off, the panel is placed once when enabled and then stays put.")]
        [SerializeField] bool m_KeepFollowing = true;

        [Header("Walls and furniture")]
        [Tooltip("Bring the panel in front of anything solid between the eyes and the panel.")]
        [SerializeField] bool m_AvoidObstacles = true;
        [Tooltip("Never closer than this, even right up against a wall.")]
        [SerializeField] float m_MinDistance = 0.35f;
        [Tooltip("Gap kept between the panel and the obstacle.")]
        [SerializeField] float m_Gap = 0.05f;
        [Tooltip("How wide a path must be clear (about half the panel's height).")]
        [SerializeField] float m_ClearRadius = 0.1f;

        static readonly RaycastHit[] s_Hits = new RaycastHit[16];

        bool m_Placed;
        bool m_Recentering;
        Vector3 m_BaseScale = Vector3.one;

        public void PlaceNow()
        {
            if (!TryGetTarget(out var pos, out var rot, out float scale)) return;
            transform.SetPositionAndRotation(pos, rot);
            transform.localScale = m_BaseScale * scale;
            m_Placed = true;
        }

        void Awake() => m_BaseScale = transform.localScale;

        void OnEnable()
        {
            m_Placed = false;
            PlaceNow();
        }

        void LateUpdate()
        {
            if (!m_Placed)
            {
                PlaceNow();
                return;
            }
            if (!m_KeepFollowing || !TryGetTarget(out var pos, out var rot, out float scale)) return;

            var head = XRRig.Head;
            Vector3 toPanel = transform.position - head.position;
            Vector3 fwd = Flat(head.forward);
            float angle = Vector3.Angle(Flat(toPanel), fwd);
            if (angle > m_FollowAngle) m_Recentering = true;
            // Also move when the player has walked or teleported a long way toward or away from it.
            if (Mathf.Abs(toPanel.magnitude - Vector3.Distance(head.position, pos)) > 0.3f) m_Recentering = true;
            if (!m_Recentering) return;

            float t = 1f - Mathf.Exp(-m_Smoothing * Time.unscaledDeltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, pos, t), Quaternion.Slerp(transform.rotation, rot, t));
            transform.localScale = Vector3.Lerp(transform.localScale, m_BaseScale * scale, t);
            if (Vector3.Distance(transform.position, pos) < 0.02f) m_Recentering = false;
        }

        /// <param name="scale">Fraction of the normal size: below 1 when the panel had to come closer.</param>
        bool TryGetTarget(out Vector3 pos, out Quaternion rot, out float scale)
        {
            var head = XRRig.Head;
            pos = default;
            rot = default;
            scale = 1f;
            if (!head) return false;

            Vector3 ideal = Flat(head.forward) * m_Distance + Vector3.down * m_Drop;
            float full = ideal.magnitude;
            Vector3 dir = ideal / full;
            float distance = m_AvoidObstacles ? ClearDistance(head.position, dir, full) : full;

            pos = head.position + dir * distance;
            rot = Quaternion.LookRotation(dir, Vector3.up);
            scale = distance / full; // same apparent size at any distance
            return true;
        }

        /// <summary>How far along dir the panel can go before it would touch the room.</summary>
        float ClearDistance(Vector3 from, Vector3 dir, float full)
        {
            int count = Physics.SphereCastNonAlloc(from, m_ClearRadius, dir, s_Hits, full + m_Gap,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = s_Hits[i];
                // Only the room itself counts: anything with a rigidbody moves (held flashlight, fuses,
                // the drawer), and a hit at distance 0 is something the head is already inside.
                if (hit.collider.attachedRigidbody || hit.distance <= 0f) continue;
                nearest = Mathf.Min(nearest, hit.distance);
            }

            if (float.IsPositiveInfinity(nearest)) return full;
            return Mathf.Clamp(nearest - m_Gap, Mathf.Min(m_MinDistance, full), full);
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized;
        }
    }
}

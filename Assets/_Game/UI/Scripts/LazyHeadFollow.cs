using UnityEngine;

namespace LightsOut.UI
{
    /// <summary>
    /// Keeps a panel in front of the player at a fixed distance, but only re-centres once the head
    /// has turned past a threshold, so the panel feels placed in the world rather than glued to the face.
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

        bool m_Placed;
        bool m_Recentering;

        public void PlaceNow()
        {
            if (!TryGetTarget(out var pos, out var rot)) return;
            transform.SetPositionAndRotation(pos, rot);
            m_Placed = true;
        }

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
            if (!m_KeepFollowing || !TryGetTarget(out var pos, out var rot)) return;

            var head = XRRig.Head;
            Vector3 toPanel = transform.position - head.position;
            Vector3 fwd = Flat(head.forward);
            float angle = Vector3.Angle(Flat(toPanel), fwd);
            if (angle > m_FollowAngle) m_Recentering = true;
            if (!m_Recentering) return;

            float t = 1f - Mathf.Exp(-m_Smoothing * Time.unscaledDeltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, pos, t), Quaternion.Slerp(transform.rotation, rot, t));
            if (Vector3.Distance(transform.position, pos) < 0.02f) m_Recentering = false;
        }

        bool TryGetTarget(out Vector3 pos, out Quaternion rot)
        {
            var head = XRRig.Head;
            pos = default;
            rot = default;
            if (!head) return false;

            Vector3 fwd = Flat(head.forward);
            pos = head.position + fwd * m_Distance + Vector3.down * m_Drop;
            rot = Quaternion.LookRotation(pos - head.position, Vector3.up);
            return true;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized;
        }
    }
}

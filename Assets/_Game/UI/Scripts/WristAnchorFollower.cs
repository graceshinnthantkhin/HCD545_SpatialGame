using UnityEngine;
using UnityEngine.XR.Hands;

namespace LightsOut.UI
{
    /// <summary>
    /// Keeps the wrist menu just above the left wrist (tracked hand) or the left controller,
    /// turned to face the player's head so the text stays readable.
    /// Light smoothing removes tracking jitter without making the panel feel laggy to poke.
    /// </summary>
    public class WristAnchorFollower : MonoBehaviour
    {
        [Tooltip("Optional. Leave empty to use the rig's \"Left Controller\".")]
        [SerializeField] Transform m_ControllerAnchor;

        [Tooltip("Offset from the anchor in world space (metres). Up = above the wrist.")]
        [SerializeField] Vector3 m_WorldOffset = new(0f, 0.11f, 0f);

        [Tooltip("Offset along the anchor's own axes (metres). +X moves toward the thumb side of the left hand.")]
        [SerializeField] Vector3 m_LocalOffset = new(0.02f, 0f, 0.02f);

        [Tooltip("Higher = snappier. 0 = no smoothing.")]
        [SerializeField] float m_Smoothing = 18f;

        bool m_HasPose;

        public bool HasAnchor { get; private set; }

        void OnEnable() => m_HasPose = false;

        void LateUpdate()
        {
            if (!TryGetAnchor(out var anchor))
            {
                HasAnchor = false;
                return;
            }
            HasAnchor = true;

            var head = XRRig.Head;
            Vector3 targetPos = anchor.position + anchor.rotation * m_LocalOffset + m_WorldOffset;
            Quaternion targetRot = transform.rotation;
            if (head)
            {
                Vector3 toPanel = targetPos - head.position;
                toPanel.y *= 0.6f; // keep the panel more upright than a pure look-at
                if (toPanel.sqrMagnitude > 1e-4f) targetRot = Quaternion.LookRotation(toPanel, Vector3.up);
            }

            if (!m_HasPose || m_Smoothing <= 0f)
            {
                transform.SetPositionAndRotation(targetPos, targetRot);
                m_HasPose = true;
                return;
            }

            float t = 1f - Mathf.Exp(-m_Smoothing * Time.unscaledDeltaTime);
            transform.SetPositionAndRotation(
                Vector3.Lerp(transform.position, targetPos, t),
                Quaternion.Slerp(transform.rotation, targetRot, t));
        }

        bool TryGetAnchor(out Pose anchor)
        {
            if (XRRig.TryGetJointPose(Handedness.Left, XRHandJointID.Wrist, out anchor))
                return true;

            var controller = m_ControllerAnchor ? m_ControllerAnchor : XRRig.LeftController;
            if (controller && controller.gameObject.activeInHierarchy)
            {
                anchor = new Pose(controller.position, controller.rotation);
                return true;
            }

            anchor = default;
            return false;
        }
    }
}

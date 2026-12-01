using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Hands;

namespace LightsOut.UI
{
    /// <summary>
    /// Palm-up gesture (XR Hands): fires when the left palm turns to face the player's head and
    /// stays there briefly, and again when it turns away. Hysteresis and a hold time stop the
    /// menu flickering while the hand moves.
    /// </summary>
    public class PalmUpDetector : MonoBehaviour
    {
        [SerializeField] Handedness m_Hand = Handedness.Left;

        [Tooltip("Cosine of the angle between the palm normal and the direction to the head. 0.6 = within ~53 degrees.")]
        [SerializeField, Range(0f, 1f)] float m_OpenThreshold = 0.6f;

        [SerializeField, Range(-1f, 1f)] float m_CloseThreshold = 0.3f;

        [Tooltip("Seconds the palm must face the head before the gesture counts.")]
        [SerializeField] float m_HoldTime = 0.25f;

        [Tooltip("Seconds the palm must face away before the gesture ends.")]
        [SerializeField] float m_ReleaseTime = 0.4f;

        public UnityEvent onPalmUp = new();
        public UnityEvent onPalmDown = new();

        public event Action<bool> PalmUpChanged;

        float m_Timer;

        public bool IsPalmUp { get; private set; }

        void OnDisable() => SetState(false);

        void Update()
        {
            bool facing = IsPalmUp ? Facing(m_CloseThreshold) : Facing(m_OpenThreshold);

            if (facing == IsPalmUp)
            {
                m_Timer = 0f;
                return;
            }

            m_Timer += Time.unscaledDeltaTime;
            if (m_Timer >= (IsPalmUp ? m_ReleaseTime : m_HoldTime))
            {
                m_Timer = 0f;
                SetState(facing);
            }
        }

        bool Facing(float threshold)
        {
            var head = XRRig.Head;
            if (!head || !XRRig.TryGetJointPose(m_Hand, XRHandJointID.Palm, out var palm)) return false;

            // OpenXR hand joints: +Y points out of the back of the hand, so the palm faces -Y.
            Vector3 palmNormal = palm.rotation * Vector3.down;
            Vector3 toHead = (head.position - palm.position).normalized;
            return Vector3.Dot(palmNormal, toHead) > threshold;
        }

        void SetState(bool up)
        {
            if (up == IsPalmUp) return;
            IsPalmUp = up;
            PalmUpChanged?.Invoke(up);
            (up ? onPalmUp : onPalmDown).Invoke();
        }
    }
}

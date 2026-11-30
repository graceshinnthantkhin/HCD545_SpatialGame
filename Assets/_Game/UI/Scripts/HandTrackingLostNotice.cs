using UnityEngine;

namespace LightsOut.UI
{
    /// <summary>
    /// Shows "Hands not tracked" when the player is playing with hands, both hands drop out of
    /// tracking, and no controller has taken over. Clears as soon as a hand or controller is back.
    /// A short grace period ignores the brief drop-outs that happen during normal play.
    /// </summary>
    public class HandTrackingLostNotice : MonoBehaviour
    {
        const string Key = "hands-lost";

        [SerializeField] NoticePanel m_Notice;
        [SerializeField] float m_GraceSeconds = 0.75f;

        bool m_SeenHands;
        bool m_Showing;
        float m_LostSince = -1f;
        float m_ShownAt;

        void Awake()
        {
            if (!m_Notice) m_Notice = FindFirstObjectByType<NoticePanel>();
        }

        void Update()
        {
            bool handsTracked = XRRig.AnyHandTracked;
            bool controllers = XRRig.AnyControllerTracked;
            if (handsTracked) m_SeenHands = true;

            // Only warn people who are actually playing with hands.
            bool lost = m_SeenHands && !handsTracked && !controllers && XRRig.Hands != null;

            if (!lost)
            {
                m_LostSince = -1f;
                if (m_Showing) Hide();
                return;
            }

            if (m_LostSince < 0f) m_LostSince = Time.unscaledTime;
            if (!m_Showing && Time.unscaledTime - m_LostSince >= m_GraceSeconds) Show();
        }

        void Show()
        {
            m_Showing = true;
            m_ShownAt = Time.unscaledTime;
            TestSessionLogger.Log("hands_lost");
            if (m_Notice)
                m_Notice.ShowSticky(Key, "Can't see your hands",
                    "Hold your hands up in front of you, where the headset can see them.\nOr pick up a controller.");
        }

        void Hide()
        {
            m_Showing = false;
            TestSessionLogger.Log("hands_found", "", Time.unscaledTime - m_ShownAt);
            if (m_Notice) m_Notice.ClearSticky(Key);
        }
    }
}

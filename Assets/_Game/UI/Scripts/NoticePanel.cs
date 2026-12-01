using TMPro;
using UnityEngine;

namespace LightsOut.UI
{
    /// <summary>
    /// Small head-following message panel used for tips ("Turn your left palm toward you for the menu")
    /// and the hand-tracking-lost warning. A sticky message stays until cleared; a timed one fades out.
    /// </summary>
    public class NoticePanel : MonoBehaviour
    {
        [SerializeField] GameObject m_Panel;
        [SerializeField] TMP_Text m_Title;
        [SerializeField] TMP_Text m_Body;

        float m_HideAt = -1f;
        string m_StickyKey;

        void Awake()
        {
            if (!m_Panel) return;
            // Messages float in front of the player: never let them catch a ray meant for the room behind.
            if (!m_Panel.TryGetComponent(out CanvasGroup group)) group = m_Panel.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            m_Panel.SetActive(false);
        }

        void OnEnable() => XRRig.AssignEventCamera(gameObject);

        /// <summary>Shows a message for a few seconds, unless a sticky message is showing.</summary>
        public void ShowTimed(string title, string body, float seconds)
        {
            if (m_StickyKey != null) return;
            Show(title, body);
            m_HideAt = Time.unscaledTime + seconds;
        }

        /// <summary>Shows a message until ClearSticky(key) is called.</summary>
        public void ShowSticky(string key, string title, string body)
        {
            m_StickyKey = key;
            m_HideAt = -1f;
            Show(title, body);
        }

        public void ClearSticky(string key)
        {
            if (m_StickyKey != key) return;
            m_StickyKey = null;
            m_Panel.SetActive(false);
        }

        void Show(string title, string body)
        {
            m_Title.text = title;
            m_Body.text = body;
            if (!m_Panel.activeSelf)
            {
                m_Panel.SetActive(true);
                var follow = GetComponent<LazyHeadFollow>();
                if (follow) follow.PlaceNow();
            }
        }

        void Update()
        {
            if (m_HideAt > 0f && Time.unscaledTime >= m_HideAt)
            {
                m_HideAt = -1f;
                if (m_StickyKey == null) m_Panel.SetActive(false);
            }
        }
    }
}

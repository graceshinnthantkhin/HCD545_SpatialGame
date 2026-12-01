using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LightsOut.Environment
{
    /// <summary>
    /// Adds a "Scare: Normal / EXTREME" button next to the Seated button on Member C's start panel,
    /// by copying that button at runtime (same size, poke and ray support, 16 mm apart).
    /// </summary>
    public class ScareLevelSwitch : MonoBehaviour
    {
        Button _button;
        TMP_Text _label;
        Image _image;
        Color _normalColor;

        void Start()
        {
            var panel = FindAnyObjectByType<LightsOut.UI.StartPanel>(FindObjectsInactive.Include);
            if (!panel) return;
            Transform seated = null;
            foreach (var t in panel.GetComponentsInChildren<Transform>(true))
                if (t.name == "Seated" && t.GetComponent<Button>()) { seated = t; break; }
            if (!seated) return;

            // Put the two buttons side by side: Seated on the left, Scare on the right.
            var seatedRt = (RectTransform)seated;
            float w = seatedRt.sizeDelta.x;
            Vector2 pos = seatedRt.anchoredPosition;
            seatedRt.anchoredPosition = new Vector2(pos.x - (w / 2f + 8f), pos.y);

            var copy = Instantiate(seated.gameObject, seated.parent);
            copy.name = "ScareLevel";
            var rt = (RectTransform)copy.transform;
            rt.anchoredPosition = new Vector2(pos.x + (w / 2f + 8f), pos.y);

            _button = copy.GetComponent<Button>();
            _button.onClick = new Button.ButtonClickedEvent();
            _button.onClick.AddListener(() => ScareSettings.Extreme = !ScareSettings.Extreme);
            _label = copy.GetComponentInChildren<TMP_Text>(true);
            _image = copy.GetComponent<Image>();
            if (_image) _normalColor = _image.color;

            ScareSettings.Changed += Refresh;
            Refresh(ScareSettings.Extreme);
        }

        void OnDestroy() => ScareSettings.Changed -= Refresh;

        void Refresh(bool extreme)
        {
            if (_label)
            {
                _label.text = extreme ? "Scare: EXTREME" : "Scare: Normal";
                _label.color = extreme ? new Color(1f, 0.35f, 0.3f) : new Color(0.9f, 0.9f, 0.9f);
            }
            if (_image) _image.color = extreme ? new Color(0.35f, 0.05f, 0.05f, 1f) : _normalColor;
        }
    }
}

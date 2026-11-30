using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightsOut.Environment
{
    /// <summary>
    /// Touch (grab/pinch, or select with the ray) the cassette player to switch the radio static
    /// to an old, out-of-tune lullaby. When the lullaby ends, something whispers.
    /// Works with controllers and hands through an XRSimpleInteractable on the same object.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class MusicBoxPlayer : MonoBehaviour
    {
        [SerializeField] AudioSource radio;
        [SerializeField] AudioSource lullaby;
        [SerializeField] SpatialAudioEmitter whisperAfter;

        XRSimpleInteractable _interactable;
        bool _wasPlaying;

        void Awake() => _interactable = GetComponent<XRSimpleInteractable>();
        void OnEnable() => _interactable.selectEntered.AddListener(OnSelected);
        void OnDisable() => _interactable.selectEntered.RemoveListener(OnSelected);

        void OnSelected(SelectEnterEventArgs args)
        {
            if (!lullaby) return;
            if (lullaby.isPlaying)
            {
                lullaby.Stop();
                if (radio) radio.Play();
                return;
            }
            if (radio) radio.Stop();
            lullaby.Play();
        }

        void Update()
        {
            if (!lullaby) return;
            if (_wasPlaying && !lullaby.isPlaying)
            {
                if (whisperAfter) whisperAfter.Play();
                if (radio) radio.Play();
            }
            _wasPlaying = lullaby.isPlaying;
        }
    }
}

using System.Collections;
using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// Plays a <see cref="SpatialAudioEmitter"/> after a delay. Hooked to the power coming on,
    /// so a few seconds after the lights return, something knocks on the door.
    /// </summary>
    public class DelayedSound : MonoBehaviour
    {
        [SerializeField] SpatialAudioEmitter emitter;
        [SerializeField, Min(0f)] float delay = 4f;

        public void PlayDelayed() => StartCoroutine(PlayAfterDelay());

        IEnumerator PlayAfterDelay()
        {
            yield return new WaitForSeconds(delay);
            if (emitter) emitter.Play();
        }
    }
}

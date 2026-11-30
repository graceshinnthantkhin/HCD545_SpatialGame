using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// Gives an AudioSource a generated horror sound when no real clip has been assigned.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ProceduralAudioFallback : MonoBehaviour
    {
        [SerializeField] ProceduralHorrorAudio.Kind kind;

        void Awake()
        {
            var source = GetComponent<AudioSource>();
            if (source.clip) return;
            var emitter = GetComponent<SpatialAudioEmitter>();
            if (emitter && emitter.HasClips) return;
            source.clip = ProceduralHorrorAudio.Get(kind);
        }
    }
}

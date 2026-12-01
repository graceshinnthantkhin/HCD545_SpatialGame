using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace LightsOut.Environment
{
    /// <summary>
    /// A sound that travels: footsteps that start far down the corridor and walk toward the
    /// room, or creaks that cross the ceiling above the player. The audio source moves from
    /// point to point and plays one clip per step, so in VR you hear it come closer in 3D.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MovingSoundPath : MonoBehaviour
    {
        [SerializeField] Transform[] path;
        [SerializeField] AudioClip[] clips;
        [SerializeField] Vector2 stepInterval = new Vector2(0.55f, 0.75f);
        [SerializeField] Vector2 volume = new Vector2(0.5f, 1f); // first step .. last step
        [SerializeField] bool slowDownAtEnd = true;

        [Header("Automatic (optional)")]
        [SerializeField] bool auto;
        [SerializeField] float firstDelay = 45f;
        [SerializeField] Vector2 interval = new Vector2(70f, 120f);

        public UnityEvent onFinished;

        AudioSource _source;
        bool _playing;
        float _next;

        public bool IsPlaying => _playing;

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 1f;
            _source.dopplerLevel = 0f;
            _source.rolloffMode = AudioRolloffMode.Logarithmic;
            _source.minDistance = 0.6f;
            _source.maxDistance = 12f;
            _next = Time.time + firstDelay;
        }

        void Update()
        {
            if (!auto || _playing || Time.time < _next) return;
            if (LightsOut.UI.GameUIBridge.IsPaused) return;
            Play();
            _next = Time.time + Random.Range(interval.x, interval.y);
        }

        public void Play()
        {
            if (_playing || path == null || path.Length == 0 || clips == null || clips.Length == 0) return;
            StartCoroutine(Walk());
        }

        IEnumerator Walk()
        {
            _playing = true;
            for (int i = 0; i < path.Length; i++)
            {
                if (!path[i]) continue;
                transform.position = path[i].position;
                float u = path.Length > 1 ? (float)i / (path.Length - 1) : 1f;
                _source.pitch = Random.Range(0.92f, 1.05f);
                _source.PlayOneShot(clips[Random.Range(0, clips.Length)], Mathf.Lerp(volume.x, volume.y, u));
                float wait = Random.Range(stepInterval.x, stepInterval.y);
                if (slowDownAtEnd) wait *= Mathf.Lerp(1f, 1.8f, u * u); // hesitates as it gets close
                yield return new WaitForSeconds(wait);
            }
            _playing = false;
            onFinished?.Invoke();
        }
    }
}

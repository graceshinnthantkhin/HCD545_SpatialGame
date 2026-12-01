using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// Sets up an AudioSource for the game's sound design: positioned 3D sound
    /// (fuse hum, radio, whispers, door creak) or 2D ambient background.
    ///
    /// Play modes:
    ///  - Loop: plays continuously (ambient loop, radio, fuse hum).
    ///  - RandomInterval: plays a random clip every few seconds (whispers behind the player).
    ///  - Manual: plays only when <see cref="Play"/> is called (door creak, from a UnityEvent).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SpatialAudioEmitter : MonoBehaviour
    {
        public enum PlayMode { Loop, RandomInterval, Manual }

        [SerializeField] PlayMode playMode = PlayMode.Loop;

        [Tooltip("On: 3D sound positioned in the room. Off: 2D background (ambient).")]
        [SerializeField] bool positional = true;

        [Tooltip("Clips to choose from. If empty, the AudioSource's own clip is used.")]
        [SerializeField] AudioClip[] clips;

        [SerializeField, Range(0f, 1f)] float volume = 0.8f;
        [SerializeField, Min(0.01f)] float minDistance = 0.3f;
        [SerializeField, Min(0.1f)] float maxDistance = 6f;
        [SerializeField] Vector2 pitchRange = new Vector2(1f, 1f);

        [Tooltip("How many clips one Play() makes (e.g. 3 knocks).")]
        [SerializeField, Min(1)] int repeat = 1;
        [SerializeField] Vector2 repeatGap = new Vector2(0.3f, 0.45f);

        [Tooltip("Seconds between plays in RandomInterval mode.")]
        [SerializeField] Vector2 intervalRange = new Vector2(8f, 20f);

        AudioSource _source;
        float _nextPlayTime;

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = playMode == PlayMode.Loop;
            _source.volume = volume;
            _source.spatialBlend = positional ? 1f : 0f;
            _source.rolloffMode = AudioRolloffMode.Logarithmic;
            _source.minDistance = minDistance;
            _source.maxDistance = maxDistance;
            _source.dopplerLevel = 0f; // no pitch shift when the player moves their head
            _source.spread = 0f;
        }

        void Start()
        {
            if (playMode == PlayMode.Loop) Play();
            ScheduleNext();
        }

        void Update()
        {
            if (playMode != PlayMode.RandomInterval) return;
            if (Time.time < _nextPlayTime || _source.isPlaying) return;
            Play();
            ScheduleNext();
        }

        /// <summary>Plays a clip now. Hook this to UnityEvents (e.g. the door opening).</summary>
        public void Play()
        {
            if (repeat > 1) { StartCoroutine(PlaySeries()); return; }
            var clip = PickClip();
            if (!clip) return;
            _source.clip = clip;
            _source.pitch = Random.Range(pitchRange.x, pitchRange.y);
            _source.Play();
        }

        System.Collections.IEnumerator PlaySeries()
        {
            for (int i = 0; i < repeat; i++)
            {
                var clip = PickClip();
                if (clip)
                {
                    _source.pitch = Random.Range(pitchRange.x, pitchRange.y);
                    _source.PlayOneShot(clip, volume);
                }
                yield return new WaitForSeconds(Random.Range(repeatGap.x, repeatGap.y));
            }
        }

        public void Stop() => _source.Stop();

        /// <summary>True when real clips were assigned in the Inspector.</summary>
        public bool HasClips => clips != null && clips.Length > 0;

        AudioClip PickClip()
        {
            if (clips != null && clips.Length > 0) return clips[Random.Range(0, clips.Length)];
            return _source.clip;
        }

        void ScheduleNext() => _nextPlayTime = Time.time + Random.Range(intervalRange.x, intervalRange.y);
    }
}

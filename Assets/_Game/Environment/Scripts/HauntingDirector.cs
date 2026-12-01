using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using LightsOut.UI;

namespace LightsOut.Environment
{
    /// <summary>
    /// The haunting gets worse with every fuse the player inserts.
    ///   1 fuse : a whisper right behind the player's ear, a touch (controller buzz), the door rattles.
    ///   2 fuses: Normal - the TV screams static. Extreme - the creature appears closer every time.
    ///   3 fuses: Normal - a whisper and a glimpse behind. Extreme - the flashlight dies for 3 s with
    ///            only a heartbeat, then the creature is right in front of the player's face.
    ///   Power on: Extreme - violent banging on the door while they type the code.
    /// Comfort: no strobe, no forced movement, each scare is short; pause/exit always works.
    /// </summary>
    public class HauntingDirector : MonoBehaviour
    {
        [SerializeField] ShadowFigure figure;
        [SerializeField] CandleFlicker candle;
        [SerializeField] RoomLightingController lighting;
        [SerializeField] HauntedTV tv;
        [SerializeField] SpatialAudioEmitter knock;
        [SerializeField] Transform door;
        [SerializeField] MovingSoundPath corridorSteps;
        [SerializeField] AudioClip[] bangClips;

        AudioSource _ear, _heart, _bang;
        int _level;
        bool _lightsDone;
        float _blackoutUntil;

        void Start()
        {
            ApplyLevel(ScareSettings.Extreme);
            ScareSettings.Changed += ApplyLevel;
            if (lighting) lighting.onLightsOn.AddListener(OnLightsOn);
        }

        void OnDestroy()
        {
            ScareSettings.Changed -= ApplyLevel;
            if (lighting) lighting.onLightsOn.RemoveListener(OnLightsOn);
        }

        void ApplyLevel(bool extreme)
        {
            if (figure) figure.SetHiddenTime(extreme ? new Vector2(6f, 14f) : new Vector2(10f, 25f));
        }

        void Update()
        {
            if (GameUIBridge.IsPaused) return;
            int fuses = GameUIBridge.FusesInserted;
            while (_level < fuses)
            {
                _level++;
                StartCoroutine(OnFuseLevel(_level));
            }
        }

        IEnumerator OnFuseLevel(int level)
        {
            bool extreme = ScareSettings.Extreme;
            yield return new WaitForSeconds(1.5f); // let the "clunk" of the fuse land first

            switch (level)
            {
                case 1:
                    EarWhisper();
                    Haptic(0.35f, 0.25f);
                    StartCoroutine(Rattle(door, 1.2f, 1.5f));
                    break;
                case 2:
                    // Footsteps walk down the dark corridor toward the room... and stop.
                    if (corridorSteps) corridorSteps.Play();
                    yield return new WaitForSeconds(9f);
                    if (tv) tv.ForceOn(6f);
                    if (extreme && figure) figure.SetApproach(true);
                    yield return new WaitForSeconds(4f);
                    EarWhisper();
                    break;
                case 3:
                    if (extreme) yield return Blackout();
                    else
                    {
                        EarWhisper();
                        if (figure) figure.AppearBehindNow();
                    }
                    break;
            }
        }

        IEnumerator Blackout()
        {
            if (candle) candle.Snuff(8f);
            var heart = Source(ref _heart, ProceduralHorrorAudio.Kind.Heartbeat, null, true, 0f);
            heart.Play();
            _blackoutUntil = Time.time + 3f;
            yield return new WaitForSeconds(3f);
            heart.Stop();
            if (figure) figure.FaceScare(0.65f, 1.1f);
            Haptic(0.9f, 0.5f);
        }

        /// <summary>
        /// Keeps the flashlight off during the blackout. LateUpdate runs after the flashlight's own
        /// Update (which switches it back on every frame) and before rendering.
        /// </summary>
        void LateUpdate()
        {
            if (Time.time >= _blackoutUntil) return;
            foreach (var b in FlashlightBeam.Active) if (b && b.Light) b.Light.enabled = false;
        }

        void OnLightsOn()
        {
            if (_lightsDone || !ScareSettings.Extreme) return;
            _lightsDone = true;
            StartCoroutine(DoorBanging());
        }

        IEnumerator DoorBanging()
        {
            yield return new WaitForSeconds(9f); // after the power-on jump scare and the first knock
            var bang = Source(ref _bang, ProceduralHorrorAudio.Kind.Knock, door, false, 1f);
            bang.minDistance = 0.8f;
            bang.maxDistance = 10f;
            for (int i = 0; i < 4; i++)
            {
                bang.pitch = Random.Range(0.85f, 1.0f);
                if (bangClips != null && bangClips.Length > 0) bang.PlayOneShot(bangClips[Random.Range(0, bangClips.Length)], 1f);
                else bang.Play();
                StartCoroutine(Rattle(door, 0.9f, 3f));
                Haptic(0.25f, 0.15f);
                yield return new WaitForSeconds(Random.Range(1.1f, 1.8f));
            }
        }

        // ------------------------------------------------------------ helpers

        /// <summary>A whisper placed just behind the player's right ear.</summary>
        void EarWhisper()
        {
            var cam = Camera.main;
            if (!cam) return;
            var ear = Source(ref _ear, ProceduralHorrorAudio.Kind.Whisper, cam.transform, false, 1f);
            ear.transform.localPosition = new Vector3(0.18f, 0.02f, -0.22f);
            ear.minDistance = 0.08f;
            ear.maxDistance = 2f;
            ear.volume = 1f;
            ear.Play();
        }

        AudioSource Source(ref AudioSource cache, ProceduralHorrorAudio.Kind kind, Transform parent, bool loop, float spatial)
        {
            if (!cache)
            {
                var go = new GameObject("Haunt_" + kind);
                go.transform.SetParent(parent ? parent : transform, false);
                cache = go.AddComponent<AudioSource>();
                cache.playOnAwake = false;
                cache.dopplerLevel = 0f;
                cache.rolloffMode = AudioRolloffMode.Logarithmic;
                cache.clip = ProceduralHorrorAudio.Get(kind);
            }
            cache.loop = loop;
            cache.spatialBlend = spatial;
            return cache;
        }

        static IEnumerator Rattle(Transform t, float seconds, float degrees)
        {
            if (!t) yield break;
            var start = t.localRotation;
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                t.localRotation = start * Quaternion.Euler(Random.Range(-degrees, degrees) * 0.3f, Random.Range(-degrees, degrees), 0f);
                yield return new WaitForSeconds(0.04f);
            }
            t.localRotation = start;
        }

        static readonly List<InputDevice> s_Devices = new List<InputDevice>();

        /// <summary>Buzz both controllers, like something touching the player's hands.</summary>
        static void Haptic(float amplitude, float seconds)
        {
            InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller | InputDeviceCharacteristics.HeldInHand, s_Devices);
            foreach (var d in s_Devices)
                if (d.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
                    d.SendHapticImpulse(0, amplitude, seconds);
        }
    }
}

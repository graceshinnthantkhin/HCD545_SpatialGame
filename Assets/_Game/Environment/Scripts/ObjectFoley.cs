using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightsOut.Environment
{
    /// <summary>Plays pick-up and impact sounds for one grabbable object.</summary>
    public class ObjectFoley : MonoBehaviour
    {
        AudioClip[] _pickup, _rustle, _hit;
        AudioSource _source;
        float _lastHit;

        public void Setup(XRGrabInteractable grab, AudioClip[] pickup, AudioClip[] rustle, AudioClip[] hit)
        {
            _pickup = pickup; _rustle = rustle; _hit = hit;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 1f;
            _source.minDistance = 0.3f;
            _source.maxDistance = 6f;
            _source.dopplerLevel = 0f;
            grab.selectEntered.AddListener(OnGrab);
        }

        void OnGrab(SelectEnterEventArgs args)
        {
            // Ignore the fuse box sockets "grabbing" a fuse: only hands and controllers count.
            if (args.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor) return;
            Play(_pickup, 0.8f);
            Play(_rustle, 0.25f);
        }

        void OnCollisionEnter(Collision c)
        {
            float speed = c.relativeVelocity.magnitude;
            if (speed < 0.35f || Time.time - _lastHit < 0.12f) return;
            _lastHit = Time.time;
            Play(_hit, Mathf.Clamp01(speed / 3f));
        }

        void Play(AudioClip[] clips, float vol)
        {
            if (clips == null || clips.Length == 0 || !_source) return;
            _source.pitch = Random.Range(0.94f, 1.06f);
            _source.PlayOneShot(clips[Random.Range(0, clips.Length)], vol);
        }
    }
}

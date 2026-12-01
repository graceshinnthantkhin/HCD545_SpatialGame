using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace LightsOut.Environment
{
    /// <summary>
    /// Real recorded sounds for touching things (CC0 recordings): when the player grabs an object
    /// it makes its own pick-up sound, and when it is dropped it hits the floor or table with a
    /// sound that gets louder the faster it falls. Added at runtime to Member A's grabbable objects,
    /// so their prefabs do not need to change. Works the same with hands and controllers.
    /// </summary>
    public class InteractionFoley : MonoBehaviour
    {
        [Header("Pick-up sounds")]
        [SerializeField] AudioClip[] metalPickup;
        [SerializeField] AudioClip[] clothPickup;
        [SerializeField] AudioClip[] woodPickup;

        [Header("Drop / hit sounds")]
        [SerializeField] AudioClip[] metalHit;
        [SerializeField] AudioClip[] woodHit;

        [Header("Fuse box and breaker")]
        [SerializeField] AudioClip fuseLatch;
        [SerializeField] AudioClip breakerSlam;
        [SerializeField] RoomLightingController lighting;

        IEnumerator Start()
        {
            yield return null; // let Member A's objects finish setting up

            foreach (var grab in FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (grab.GetComponent<ObjectFoley>()) continue;
                string n = grab.name.ToLowerInvariant();
                bool metal = n.Contains("fuse") || n.Contains("flashlight") || n.Contains("breaker") || n.Contains("handle") || n.Contains("can");
                bool wood = n.Contains("drawer");
                var f = grab.gameObject.AddComponent<ObjectFoley>();
                f.Setup(grab,
                    wood ? woodPickup : metal ? metalPickup : clothPickup,
                    clothPickup,
                    wood ? woodHit : metal ? metalHit : woodHit);
            }

            var fuseBox = FindAnyObjectByType<LightsOut.Interactions.FuseBoxController>();
            if (fuseBox && fuseLatch)
            {
                int last = 0;
                fuseBox.onFuseCountChanged.AddListener(count =>
                {
                    if (count > last) AudioSource.PlayClipAtPoint(fuseLatch, fuseBox.transform.position, 0.9f);
                    last = count;
                });
            }
            if (lighting && breakerSlam)
            {
                var breaker = FindAnyObjectByType<LightsOut.Interactions.BreakerLever>();
                lighting.onLightsOn.AddListener(() =>
                    AudioSource.PlayClipAtPoint(breakerSlam, breaker ? breaker.transform.position : transform.position, 1f));
            }
        }
    }
}

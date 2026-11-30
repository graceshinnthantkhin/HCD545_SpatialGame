using System.Collections.Generic;
using LightsOut.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;

namespace LightsOut.Interactions
{
    /// <summary>
    /// Tracks 3 snap sockets in the fuse box (0/3 to 3/3 fuses inserted).
    /// Updates per-slot LEDs and status readout, notifies <see cref="GameUIBridge.SetFusesInserted"/>,
    /// and unlocks <see cref="BreakerLever"/> once all 3 fuses are inserted.
    /// </summary>
    public class FuseBoxController : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Sockets & Visuals")]
        [SerializeField] private FuseSocketInteractor[] sockets;
        [SerializeField] private Renderer[] slotLeds;
        [SerializeField] private TMP_Text statusLabel;

        [Header("Connected Breaker")]
        [SerializeField] private BreakerLever breakerLever;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip snapClip;

        public UnityEvent<int> onFuseCountChanged;
        public UnityEvent onAllFusesInserted;

        public int InsertedCount { get; private set; }
        public bool AllFusesInserted => InsertedCount >= (sockets != null ? sockets.Length : 3);

        private MaterialPropertyBlock m_Block;
        private readonly HashSet<FuseItem> m_InsertedFuses = new();
        private bool m_Locked; // true once the breaker is ON: fuses stay counted as inserted

        private void Awake()
        {
            m_Block = new MaterialPropertyBlock();

            if (!audioSource)
            {
                audioSource = GetComponent<AudioSource>();
                if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
                audioSource.minDistance = 0.25f;
                audioSource.maxDistance = 5f;
            }

            if (slotLeds != null)
            {
                foreach (var led in slotLeds)
                    if (led && led.sharedMaterial) led.sharedMaterial.EnableKeyword("_EMISSION");
            }
        }

        private void OnEnable()
        {
            if (sockets == null) return;
            foreach (var s in sockets)
            {
                if (!s) continue;
                s.selectEntered.AddListener(OnSocketFilled);
                s.selectExited.AddListener(OnSocketEmptied);
            }
            RefreshState(playAudio: false);
        }

        private void OnDisable()
        {
            if (sockets == null) return;
            foreach (var s in sockets)
            {
                if (!s) continue;
                s.selectEntered.RemoveListener(OnSocketFilled);
                s.selectExited.RemoveListener(OnSocketEmptied);
            }
        }

        private void OnSocketFilled(SelectEnterEventArgs args)
        {
            if (args.interactableObject is Component c)
            {
                var fuse = c.GetComponent<FuseItem>();
                if (fuse)
                {
                    fuse.SetSocketed(true);
                    m_InsertedFuses.Add(fuse);
                }
            }
            RefreshState(playAudio: true);
        }

        private void OnSocketEmptied(SelectExitEventArgs args)
        {
            // Locking a fuse disables its grab interactable, which makes the socket "release" it.
            // After the breaker is ON that is not a real removal, so keep the count at 3/3.
            if (m_Locked) return;

            if (args.interactableObject is Component c)
            {
                var fuse = c.GetComponent<FuseItem>();
                if (fuse)
                {
                    fuse.SetSocketed(false);
                    m_InsertedFuses.Remove(fuse);
                }
            }
            RefreshState(playAudio: false);
        }

        private void RefreshState(bool playAudio)
        {
            int count = 0;
            int total = sockets != null ? sockets.Length : 0;

            for (int i = 0; i < total; i++)
            {
                bool filled = sockets[i] != null && sockets[i].hasSelection;
                if (filled) count++;

                if (slotLeds != null && i < slotLeds.Length && slotLeds[i])
                {
                    slotLeds[i].GetPropertyBlock(m_Block);
                    m_Block.SetColor(EmissionColorId, filled
                        ? new Color(0.2f, 1.8f, 0.35f)
                        : new Color(0.9f, 0.08f, 0.05f));
                    slotLeds[i].SetPropertyBlock(m_Block);
                }
            }

            InsertedCount = count;

            if (statusLabel)
            {
                statusLabel.text = count >= total
                    ? $"FUSES {count}/{total}\nPULL BREAKER"
                    : $"FUSES {count}/{total}";
                statusLabel.color = count >= total
                    ? new Color(0.45f, 0.95f, 0.55f)
                    : new Color(1f, 0.8f, 0.45f);
            }

            if (playAudio && audioSource)
            {
                var clip = snapClip ? snapClip : ProceduralSfx.SnapClunk;
                if (clip) audioSource.PlayOneShot(clip, 0.7f);
            }

            GameUIBridge.SetFusesInserted(count);
            onFuseCountChanged?.Invoke(count);

            if (breakerLever)
                breakerLever.SetFusesReady(count >= total);

            if (count >= total)
                onAllFusesInserted?.Invoke();
        }

        /// <summary>Called once the breaker latches ON so fuses cannot be pulled back out.</summary>
        public void LockAllFuses()
        {
            m_Locked = true;
            // Copy first: locking triggers socket events, and the set must not change while looping.
            foreach (var fuse in new List<FuseItem>(m_InsertedFuses))
            {
                if (fuse) fuse.LockPermanentlyInSocket();
            }
        }

        public void SetBreakerLever(BreakerLever lever)
        {
            breakerLever = lever;
            if (breakerLever) breakerLever.SetFusesReady(AllFusesInserted);
        }
    }
}

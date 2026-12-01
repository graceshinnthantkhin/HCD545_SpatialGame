using System.Collections;
using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// A small candle flame: the light and flame wobble like a real candle.
    /// <see cref="Snuff"/> blows it out for a few seconds (the shadow figure does this when it appears).
    /// </summary>
    public class CandleFlicker : MonoBehaviour
    {
        [SerializeField] Light flameLight;
        [SerializeField] Transform flame;
        [SerializeField] float baseIntensity = 0.6f;

        Vector3 _flameScale;
        float _seed;
        bool _out;

        void Start()
        {
            _seed = Random.value * 100f;
            if (flame) _flameScale = flame.localScale;
        }

        void Update()
        {
            if (_out) return;
            float n = Mathf.PerlinNoise(_seed, Time.time * 6f);
            if (flameLight) flameLight.intensity = baseIntensity * Mathf.Lerp(0.6f, 1.15f, n);
            if (flame) flame.localScale = new Vector3(_flameScale.x, _flameScale.y * Mathf.Lerp(0.8f, 1.2f, n), _flameScale.z);
        }

        public void Snuff(float seconds) => StartCoroutine(SnuffFor(seconds));

        IEnumerator SnuffFor(float seconds)
        {
            _out = true;
            if (flameLight) flameLight.enabled = false;
            if (flame) flame.gameObject.SetActive(false);
            yield return new WaitForSeconds(seconds);
            if (flameLight) flameLight.enabled = true;
            if (flame) flame.gameObject.SetActive(true);
            _out = false;
        }
    }
}

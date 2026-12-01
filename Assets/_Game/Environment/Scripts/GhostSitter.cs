using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// A pale, see-through ghost sitting in the rocking chair. It is only there while the chair
    /// rocks, so when the player turns around they glimpse it, and it fades as the chair settles.
    /// </summary>
    public class GhostSitter : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] HauntedRockingChair chair;
        [SerializeField] Color color = new Color(0.75f, 0.85f, 1f, 0.32f);

        Renderer[] _renderers;
        MaterialPropertyBlock _block;

        void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
            Apply(0f);
        }

        void Update()
        {
            float a = chair ? Mathf.SmoothStep(0f, 1f, chair.Amplitude01) : 0f;
            // a faint shimmer so it never looks solid
            a *= 0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 3f, 0.5f);
            Apply(a);
        }

        void Apply(float alpha)
        {
            var c = color;
            c.a *= alpha;
            foreach (var r in _renderers)
            {
                r.enabled = alpha > 0.01f;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                r.SetPropertyBlock(_block);
            }
        }
    }
}

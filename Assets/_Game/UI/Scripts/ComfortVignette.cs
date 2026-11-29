using UnityEngine;

namespace LightsOut.UI
{
    /// <summary>
    /// Tunnelling vignette that narrows the view whenever the XR Origin itself moves or turns
    /// (teleport, snap turn, smooth move), but never for head movement.
    /// Works by watching the rig root, so it needs no hooks into the locomotion providers.
    /// Rendered as a feathered ring mesh just in front of the camera (multiview-safe shader).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ComfortVignette : MonoBehaviour
    {
        [Tooltip("Half-angle of the clear view at full strength (degrees).")]
        [SerializeField] float m_MinApertureDegrees = 32f;
        [SerializeField] float m_MaxApertureDegrees = 75f;
        [SerializeField] float m_PulseSeconds = 0.3f;
        [SerializeField] float m_FadeInSpeed = 12f;
        [SerializeField] float m_FadeOutSpeed = 3f;
        [SerializeField] float m_Distance = 0.12f;

        Transform m_Rig;
        Transform m_Quad;
        MeshRenderer m_Renderer;
        Vector3 m_LastPos;
        float m_LastYaw;
        float m_PulseUntil;
        float m_Intensity;

        public float Intensity => m_Intensity;

        public void Init(Material material, Transform rig)
        {
            m_Rig = rig;
            if (m_Quad) return;

            var go = new GameObject("Comfort Vignette");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, m_Distance);
            go.AddComponent<MeshFilter>().sharedMesh = BuildRing();
            m_Renderer = go.AddComponent<MeshRenderer>();
            m_Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_Renderer.receiveShadows = false;
            if (material) m_Renderer.sharedMaterial = material;
            else Debug.LogWarning("[ComfortVignette] No material assigned; the vignette is invisible.");
            m_Renderer.enabled = false;
            m_Quad = go.transform;
            ResetTracking();
        }

        void OnEnable() => ResetTracking();

        void OnDisable()
        {
            m_Intensity = 0f;
            if (m_Renderer) m_Renderer.enabled = false;
        }

        void ResetTracking()
        {
            if (!m_Rig) return;
            m_LastPos = m_Rig.position;
            m_LastYaw = m_Rig.eulerAngles.y;
        }

        void LateUpdate()
        {
            if (!m_Rig || !m_Quad) return;

            float dt = Time.unscaledDeltaTime;
            Vector3 pos = m_Rig.position;
            float yaw = m_Rig.eulerAngles.y;
            float moved = Vector3.Distance(pos, m_LastPos);
            float turned = Mathf.Abs(Mathf.DeltaAngle(yaw, m_LastYaw));
            m_LastPos = pos;
            m_LastYaw = yaw;

            // Jumps (teleport, snap turn) trigger a short pulse; continuous motion scales with speed.
            if (moved > 0.08f || turned > 5f) m_PulseUntil = Time.unscaledTime + m_PulseSeconds;
            float speed = dt > 0f ? moved / dt : 0f;
            float angSpeed = dt > 0f ? turned / dt : 0f;
            float target = Time.unscaledTime < m_PulseUntil
                ? 1f
                : Mathf.Clamp01(Mathf.Max(speed / 1.5f, angSpeed / 90f));

            float rate = target > m_Intensity ? m_FadeInSpeed : m_FadeOutSpeed;
            m_Intensity = Mathf.MoveTowards(m_Intensity, target, rate * dt);

            bool visible = m_Intensity > 0.01f;
            m_Renderer.enabled = visible;
            if (!visible) return;

            float aperture = Mathf.Lerp(m_MaxApertureDegrees, m_MinApertureDegrees, m_Intensity);
            float radius = m_Distance * Mathf.Tan(aperture * Mathf.Deg2Rad);
            m_Quad.localScale = new Vector3(radius, radius, 1f);
        }

        /// <summary>Unit ring: clear inside r=1, feathered to opaque at r=1.5, opaque out to r=12.</summary>
        static Mesh BuildRing()
        {
            const int segments = 48;
            float[] radii = { 1f, 1.5f, 12f };
            float[] alpha = { 0f, 1f, 1f };

            var verts = new Vector3[segments * radii.Length];
            var colors = new Color[verts.Length];
            for (int r = 0; r < radii.Length; r++)
            for (int s = 0; s < segments; s++)
            {
                float a = s * Mathf.PI * 2f / segments;
                int i = r * segments + s;
                verts[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radii[r];
                colors[i] = new Color(0f, 0f, 0f, alpha[r]);
            }

            var tris = new int[(radii.Length - 1) * segments * 6];
            int t = 0;
            for (int r = 0; r < radii.Length - 1; r++)
            for (int s = 0; s < segments; s++)
            {
                int a = r * segments + s;
                int b = r * segments + (s + 1) % segments;
                int c = a + segments;
                int d = b + segments;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }

            var mesh = new Mesh { name = "ComfortVignetteRing", vertices = verts, colors = colors, triangles = tris };
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(30f, 30f, 1f));
            return mesh;
        }
    }
}

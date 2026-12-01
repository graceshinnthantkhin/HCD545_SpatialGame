using TMPro;
using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// Makes hidden writing (the door code) visible only while a flashlight beam points at it.
    /// A dimmer flashlight reveals it less, so it ties in with shake-to-recharge.
    ///
    /// Put it on the object holding the writing: it fades every TextMeshPro text in its
    /// children, and any child renderer whose material uses a transparent _BaseColor.
    /// </summary>
    public class FlashlightReveal : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Flashlight intensity at which the writing is fully visible.")]
        [SerializeField, Min(0.01f)] float fullRevealIntensity = 1.5f;

        [Tooltip("Fraction of the cone (0-1) that reveals fully; it fades out towards the edge.")]
        [SerializeField, Range(0f, 1f)] float innerCone = 0.6f;

        [Tooltip("Seconds to fade in or out.")]
        [SerializeField, Min(0.01f)] float fadeTime = 0.25f;

        [Tooltip("Stays visible after it has been fully revealed once.")]
        [SerializeField] bool stayRevealed;

        [Tooltip("Also becomes clearly visible once the room lights are switched on via the breaker.")]
        [SerializeField] bool revealWhenLightsOn;

        [Tooltip("Randomizes the door passcode and places it at a random clear wall spot each run.")]
        [SerializeField] bool randomizeDoorCodeAndWallSpot = true;

        struct WallSpot
        {
            public string Name;
            public Vector3 LocalPos;
            public float RotY;
            public Vector3 HorizontalAxis;
            public float MaxJitter;
        }

        // Clear plaster areas of the 3 m x 3 m room (RoomHalf = 1.5 m), each checked for a clear line of
        // sight from where the player stands (the origin). Avoided: the fuse-box and keypad pillars
        // (they hid "left of door"), the picture frame (right wall, z 0.4-0.8), the clock and dragged
        // handprints (left wall, z -0.5 to -1.0), the tall shelf's corner, the corridor opening
        // (right wall, z -1.35 to -0.55), the window, and the "IT'S BEHIND YOU" text (front, right, y 1.88).
        static readonly WallSpot[] s_DoorCodeSpots =
        {
            new WallSpot { Name = "Front Wall (above door)",       LocalPos = new Vector3( 0.00f, 2.26f,  1.475f), RotY =   0f, HorizontalAxis = Vector3.right,   MaxJitter = 0.06f },
            new WallSpot { Name = "Front Wall (right of door, low)", LocalPos = new Vector3( 1.08f, 1.42f,  1.475f), RotY =   0f, HorizontalAxis = Vector3.right,   MaxJitter = 0.06f },
            new WallSpot { Name = "Front Wall (left, high)",       LocalPos = new Vector3(-1.15f, 1.78f,  1.475f), RotY =   0f, HorizontalAxis = Vector3.right,   MaxJitter = 0.05f },
            new WallSpot { Name = "Right Wall (above dresser)",    LocalPos = new Vector3( 1.475f, 1.88f, 0.08f), RotY =  90f, HorizontalAxis = Vector3.forward, MaxJitter = 0.12f },
            new WallSpot { Name = "Left Wall (above the shelf)",   LocalPos = new Vector3(-1.475f, 1.98f, 0.20f), RotY = -90f, HorizontalAxis = Vector3.forward, MaxJitter = 0.10f },
            new WallSpot { Name = "Left Wall (back corner, low)",  LocalPos = new Vector3(-1.475f, 1.30f, -1.22f), RotY = -90f, HorizontalAxis = Vector3.forward, MaxJitter = 0.06f },
            new WallSpot { Name = "Back Wall (left of window)",    LocalPos = new Vector3(-0.68f, 1.62f, -1.475f), RotY = 180f, HorizontalAxis = Vector3.right,   MaxJitter = 0.12f },
        };

        TMP_Text[] _texts;
        Renderer[] _renderers;
        Color[] _textColors;
        Color[] _rendererColors;
        MaterialPropertyBlock _block;
        RoomLightingController _roomLighting;
        float _visibility;
        bool _wasFullyRevealed;

        /// <summary>0 = hidden, 1 = fully visible.</summary>
        public float Visibility => _visibility;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _roomLighting = FindFirstObjectByType<RoomLightingController>();

            bool isDoorCode = name.IndexOf("DoorCode", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (isDoorCode)
            {
                stayRevealed = true;
                revealWhenLightsOn = true;
                fullRevealIntensity = Mathf.Min(fullRevealIntensity, 0.8f);
            }

            _texts = GetComponentsInChildren<TMP_Text>(true);

            // Generate a fresh random 4-digit passcode and place it at a random clear spot on the walls
            if (isDoorCode && randomizeDoorCodeAndWallSpot)
            {
                string code = PuzzleSettings.RandomizeDoorCode();
                for (int i = 0; i < _texts.Length; i++)
                    _texts[i].text = code;

                var spot = s_DoorCodeSpots[Random.Range(0, s_DoorCodeSpots.Length)];
                Vector3 jitter = spot.HorizontalAxis * Random.Range(-spot.MaxJitter, spot.MaxJitter)
                               + Vector3.up * Random.Range(-0.08f, 0.08f);
                transform.localPosition = spot.LocalPos + jitter;
                transform.localRotation = Quaternion.Euler(0f, spot.RotY, 0f);
                Debug.Log($"[FlashlightReveal] Door passcode '{code}' placed on {spot.Name} at {transform.localPosition}.");
            }

            _textColors = new Color[_texts.Length];
            for (int i = 0; i < _texts.Length; i++)
            {
                _textColors[i] = _texts[i].color;
                if (revealWhenLightsOn && _textColors[i].r < 0.8f)
                    _textColors[i] = new Color(0.9f, 0.12f, 0.09f, 1f);
            }

            // TextMeshPro has its own MeshRenderer; it is faded through its text colour instead.
            _renderers = System.Array.FindAll(GetComponentsInChildren<Renderer>(true),
                r => !r.TryGetComponent<TMP_Text>(out _));
            _rendererColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                var mat = _renderers[i].sharedMaterial;
                _rendererColors[i] = mat && mat.HasProperty(BaseColorId) ? mat.GetColor(BaseColorId) : Color.white;
            }

            Apply(0f);
        }

        void Update()
        {
            if (!_roomLighting && revealWhenLightsOn)
                _roomLighting = FindFirstObjectByType<RoomLightingController>();

            bool litReveal = revealWhenLightsOn && _roomLighting != null && _roomLighting.IsLit;
            float target = (_wasFullyRevealed || litReveal) ? 1f : BeamStrength();
            _visibility = Mathf.MoveTowards(_visibility, target, Time.deltaTime / fadeTime);
            if (stayRevealed && _visibility >= 0.85f) _wasFullyRevealed = true;
            Apply(_visibility);
        }

        float BeamStrength()
        {
            float best = 0f;
            Vector3 p = transform.position;

            foreach (var beam in FlashlightBeam.Active)
            {
                if (!beam.IsLit) continue;
                var light = beam.Light;
                Vector3 toTarget = p - light.transform.position;
                float distance = toTarget.magnitude;
                if (distance > light.range) continue;

                float halfAngle = light.spotAngle * 0.5f;
                float angle = Vector3.Angle(light.transform.forward, toTarget);
                if (angle > halfAngle) continue;

                float coneFactor = 1f - Mathf.InverseLerp(halfAngle * innerCone, halfAngle, angle);
                float distanceFactor = 1f - Mathf.Pow(distance / light.range, 2f);
                float brightness = Mathf.Clamp01(light.intensity / fullRevealIntensity);
                best = Mathf.Max(best, coneFactor * distanceFactor * brightness);
            }
            return Mathf.Clamp01(best);
        }

        void Apply(float alpha)
        {
            for (int i = 0; i < _texts.Length; i++)
            {
                var c = _textColors[i];
                c.a *= alpha;
                _texts[i].color = c;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                var c = _rendererColors[i];
                c.a *= alpha;
                _renderers[i].GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                _renderers[i].SetPropertyBlock(_block);
                _renderers[i].enabled = alpha > 0.001f;
            }
        }
    }
}

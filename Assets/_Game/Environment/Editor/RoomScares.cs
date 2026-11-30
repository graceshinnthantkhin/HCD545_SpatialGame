using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LightsOut.Environment.Editor
{
    /// <summary>
    /// Extra scares and things to explore:
    /// - the shelf fuse moved down to a middle shelf board (easier to see),
    /// - a shadow figure with red eyes that appears behind the player and flees the flashlight,
    /// - bloody handprints only visible in the flashlight beam,
    /// - hidden diary notes that tell what happened here,
    /// - a flickering candle that goes out when the figure appears.
    /// </summary>
    static class RoomScares
    {
        const string Folder = RoomBuilder.RootFolder;

        public static void Add(Transform room)
        {
            LowerShelfFuse(room);
            var candle = AddCandle(room);
            AddShadowFigure(room, candle);
            AddHandprints(room);
            AddStoryNotes(room);
            AddProceduralAudio(room);
        }

        // ------------------------------------------------------------ sound

        /// <summary>Generated horror sounds on every audio object that has no real clip yet.</summary>
        static void AddProceduralAudio(Transform room)
        {
            Fallback(Find(room, "Ambient"), ProceduralHorrorAudio.Kind.Drone);
            Fallback(Find(room, "RadioAudio"), ProceduralHorrorAudio.Kind.RadioStatic);
            Fallback(Find(room, "Whisper_Behind"), ProceduralHorrorAudio.Kind.Whisper);
            Fallback(Find(room, "DoorCreak"), ProceduralHorrorAudio.Kind.Creak);
            Fallback(Find(room, "Footsteps_Above"), ProceduralHorrorAudio.Kind.Footsteps);
            Fallback(Find(room, "DoorKnock"), ProceduralHorrorAudio.Kind.Knock);
            Fallback(Find(room, "RockingChair"), ProceduralHorrorAudio.Kind.ChairCreak);

            var ambient = Find(room, "Ambient");
            if (ambient)
            {
                var so = new SerializedObject(ambient.GetComponent<SpatialAudioEmitter>());
                so.FindProperty("volume").floatValue = 0.55f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Buzz of the failing ceiling light, for the power-up and the flicker.
            var lightT = Find(room, "CeilingLight");
            var lighting = room.GetComponent<RoomLightingController>();
            if (lightT && lighting)
            {
                var buzz = lightT.gameObject.AddComponent<AudioSource>();
                buzz.playOnAwake = false;
                buzz.spatialBlend = 1f;
                buzz.minDistance = 0.5f;
                buzz.maxDistance = 6f;
                buzz.volume = 0.6f;
                Fallback(lightT, ProceduralHorrorAudio.Kind.Buzz);
                var so = new SerializedObject(lighting);
                so.FindProperty("powerOnSound").objectReferenceValue = buzz;
                so.FindProperty("flickerSound").objectReferenceValue = buzz;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void Fallback(Transform t, ProceduralHorrorAudio.Kind kind)
        {
            if (!t || !t.GetComponent<AudioSource>()) return;
            var f = t.gameObject.AddComponent<ProceduralAudioFallback>();
            var so = new SerializedObject(f);
            so.FindProperty("kind").enumValueIndex = (int)kind;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------ shelf fuse

        /// <summary>Moves FuseSpawn_Shelf from the top of the tall shelf to the first board below 1.45 m.</summary>
        static void LowerShelfFuse(Transform room)
        {
            var shelf = Find(room, "TallShelf");
            var anchor = Find(room, "FuseSpawn_Shelf");
            if (!shelf || !anchor) return;

            var box = shelf.GetComponent<BoxCollider>();
            if (box) box.enabled = false;
            var temp = new List<MeshCollider>();
            foreach (var mf in shelf.GetComponentsInChildren<MeshFilter>())
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                temp.Add(mc);
            }
            Physics.SyncTransforms();

            var origin = new Vector3(-0.86f, 1.45f, 0.2f);
            if (Physics.Raycast(origin, Vector3.down, out var hit, 0.6f))
            {
                anchor.position = hit.point + Vector3.up * 0.03f;
                Debug.Log($"[RoomScares] Shelf fuse moved down to {anchor.position.y:0.00} m");
            }
            else Debug.LogWarning("[RoomScares] No shelf board found; shelf fuse stays on top.");

            foreach (var mc in temp) Object.DestroyImmediate(mc);
            if (box) box.enabled = true;
        }

        /// <summary>
        /// Batch/menu helper: moves the shelf fuse in VRMainScene (Member A's scene) to the new anchor.
        /// The fuse remembers its position on Awake, so its respawn point follows too.
        /// </summary>
        [MenuItem("Lights Out/Sync Shelf Fuse In VRMainScene", priority = 20)]
        public static void SyncShelfFuseInMainScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/VRMainScene.unity");
            Transform anchor = null, fuse = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                anchor = anchor ? anchor : Find(root.transform, "FuseSpawn_Shelf");
                fuse = fuse ? fuse : Find(root.transform, "Fuse_Shelf");
            }
            if (!anchor || !fuse)
            {
                Debug.LogWarning("[RoomScares] FuseSpawn_Shelf or Fuse_Shelf not found in VRMainScene.");
                return;
            }
            fuse.SetPositionAndRotation(anchor.position, anchor.rotation);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[RoomScares] Fuse_Shelf moved to {anchor.position} in VRMainScene");
        }

        // ------------------------------------------------------------ candle

        static CandleFlicker AddCandle(Transform room)
        {
            var stick = Find(room, "Candlestick");
            if (!stick) return null;
            float top = 0.8f + 0.22f; // nightstand top + candlestick height

            var root = new GameObject("CandleFlame").transform;
            root.SetParent(room, false);
            root.position = new Vector3(stick.position.x, top, stick.position.z);

            var flameMat = UnlitMaterial("M_CandleFlame", new Color(1f, 0.62f, 0.2f));
            var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            flame.transform.SetParent(root, false);
            flame.transform.localPosition = new Vector3(0, 0.02f, 0);
            flame.transform.localScale = new Vector3(0.014f, 0.032f, 0.014f);
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.GetComponent<Renderer>().sharedMaterial = flameMat;
            flame.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var lightGo = new GameObject("CandleLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0, 0.06f, 0);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 1.3f;
            light.intensity = 0.6f;
            light.color = new Color(1f, 0.6f, 0.25f);
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;

            var flicker = root.gameObject.AddComponent<CandleFlicker>();
            var so = new SerializedObject(flicker);
            so.FindProperty("flameLight").objectReferenceValue = light;
            so.FindProperty("flame").objectReferenceValue = flame.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            return flicker;
        }

        // ------------------------------------------------------------ shadow figure

        static void AddShadowFigure(Transform room, CandleFlicker candle)
        {
            var black = UnlitMaterial("M_Shadow", new Color(0.004f, 0.004f, 0.006f));
            var eyes = UnlitMaterial("M_ShadowEyes", new Color(0.9f, 0.05f, 0.02f));

            var figure = new GameObject("ShadowFigure").transform;
            figure.SetParent(room, false);

            Part(figure, PrimitiveType.Capsule, "Body", new Vector3(0, 0.82f, 0), new Vector3(0.36f, 0.82f, 0.22f), black);
            Part(figure, PrimitiveType.Sphere, "Head", new Vector3(0, 1.72f, 0), new Vector3(0.2f, 0.25f, 0.21f), black);
            var armL = Part(figure, PrimitiveType.Capsule, "Arm_L", new Vector3(-0.23f, 1.0f, 0), new Vector3(0.07f, 0.42f, 0.07f), black);
            var armR = Part(figure, PrimitiveType.Capsule, "Arm_R", new Vector3(0.23f, 1.0f, 0), new Vector3(0.07f, 0.42f, 0.07f), black);
            armL.transform.localRotation = Quaternion.Euler(0, 0, -4f);
            armR.transform.localRotation = Quaternion.Euler(0, 0, 4f);
            Part(figure, PrimitiveType.Sphere, "Eye_L", new Vector3(-0.045f, 1.75f, 0.098f), Vector3.one * 0.018f, eyes);
            Part(figure, PrimitiveType.Sphere, "Eye_R", new Vector3(0.045f, 1.75f, 0.098f), Vector3.one * 0.018f, eyes);

            // Places it can appear: in front of the moonlit window, back corners, beside the chair.
            var spotsRoot = new GameObject("ShadowFigureSpots").transform;
            spotsRoot.SetParent(room, false);
            var spots = new List<Transform>();
            foreach (var p in new[]
            {
                new Vector3(0.45f, 0f, -1.2f),   // in front of the boarded window (silhouette)
                new Vector3(1.15f, 0f, -1.1f),   // back-right corner
                new Vector3(-0.45f, 0f, -1.25f), // next to the rocking chair
                new Vector3(-1.2f, 0f, -0.2f),   // left, beside the shelf
                new Vector3(1.2f, 0f, 0.3f),     // right, beside the nightstand
            })
            {
                var t = new GameObject("Spot").transform;
                t.SetParent(spotsRoot, false);
                t.localPosition = p;
                spots.Add(t);
            }

            var sting = figure.gameObject.AddComponent<AudioSource>();
            sting.playOnAwake = false;
            sting.spatialBlend = 1f;
            sting.minDistance = 0.5f;
            sting.maxDistance = 8f;
            sting.dopplerLevel = 0f;

            sting.volume = 0.9f;
            Fallback(figure, ProceduralHorrorAudio.Kind.Stinger);

            // Heartbeat while it watches you (2D, inside your head).
            var heartGo = new GameObject("Heartbeat");
            heartGo.transform.SetParent(figure, false);
            var heart = heartGo.AddComponent<AudioSource>();
            heart.playOnAwake = false;
            heart.loop = true;
            heart.spatialBlend = 0f;
            heart.volume = 0.8f;
            Fallback(heartGo.transform, ProceduralHorrorAudio.Kind.Heartbeat);

            // Where it stands for the power-on jump scare: in the doorway, behind the table.
            var doorSpot = new GameObject("PowerOnScareSpot").transform;
            doorSpot.SetParent(spotsRoot, false);
            doorSpot.localPosition = new Vector3(0f, 0f, 1.2f);

            var sf = figure.gameObject.AddComponent<ShadowFigure>();
            var so = new SerializedObject(sf);
            var arr = so.FindProperty("spots");
            arr.arraySize = spots.Count;
            for (int i = 0; i < spots.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
            so.FindProperty("vanishSound").objectReferenceValue = sting;
            so.FindProperty("heartbeat").objectReferenceValue = heart;
            so.FindProperty("powerOnSpot").objectReferenceValue = doorSpot;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (candle) UnityEventTools.AddFloatPersistentListener(sf.onAppear, candle.Snuff, 4f);
            var lighting = room.GetComponent<RoomLightingController>();
            if (lighting) UnityEventTools.AddVoidPersistentListener(lighting.onLightsOn, sf.PowerOnScare);
        }

        static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ------------------------------------------------------------ handprints

        static void AddHandprints(Transform room)
        {
            var mat = HandprintMaterial();

            // On the inside of the door (moves with the door).
            var door = Find(room, "DoorPivot");
            if (door)
            {
                var g = RevealGroup(door, "Handprints_Door", new Vector3(0.45f, 1.3f, -0.03f), Quaternion.identity);
                Print(g, new Vector3(-0.12f, 0.05f, 0), 12f, 0.19f, mat);
                Print(g, new Vector3(0.1f, -0.08f, 0), -8f, 0.18f, mat);
            }

            // On the window glass, from the inside.
            var window = Find(room, "BoardedWindow");
            if (window)
            {
                var g = RevealGroup(window, "Handprint_Window", new Vector3(0.18f, -0.15f, 0.007f), Quaternion.Euler(0, 180f, 0));
                Print(g, Vector3.zero, 5f, 0.18f, mat);
            }

            // A trail of prints dragged down the left wall, near the rocking chair.
            var wall = RevealGroup(room, "Handprints_Drag", new Vector3(-1.495f, 0f, -0.75f), Quaternion.Euler(0, -90f, 0));
            Print(wall, new Vector3(0.0f, 1.45f, 0), 10f, 0.18f, mat);
            Print(wall, new Vector3(0.12f, 1.15f, 0), -15f, 0.18f, mat);
            Print(wall, new Vector3(0.05f, 0.85f, 0), 25f, 0.17f, mat);
            Print(wall, new Vector3(0.2f, 0.5f, 0), 70f, 0.17f, mat);
        }

        static Transform RevealGroup(Transform parent, string name, Vector3 localPos, Quaternion localRot)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            g.localPosition = localPos;
            g.localRotation = localRot;
            g.gameObject.AddComponent<FlashlightReveal>();
            return g;
        }

        static void Print(Transform parent, Vector3 pos, float roll, float size, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Handprint";
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.Euler(0, 0, roll);
            q.transform.localScale = Vector3.one * size;
            Object.DestroyImmediate(q.GetComponent<Collider>());
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Material HandprintMaterial()
        {
            string path = $"{Folder}/Materials/M_Handprint.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Handprint" };
            mat.SetTexture("_BaseMap", HandprintTexture());
            mat.SetColor("_BaseColor", new Color(0.42f, 0.02f, 0.02f, 0.92f));
            mat.SetFloat("_Smoothness", 0.55f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Draws a smeared hand shape (palm, four fingers, thumb) into a 128×128 alpha texture.</summary>
        static Texture2D HandprintTexture()
        {
            string dir = $"{Folder}/Textures/Generated";
            string path = $"{dir}/Handprint.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            RoomBuilder.EnsureFolder(dir);

            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var segments = new (Vector2 a, Vector2 b, float r)[]
            {
                (new Vector2(64, 40), new Vector2(64, 58), 24f),   // palm
                (new Vector2(46, 72), new Vector2(40, 108), 6.5f), // index
                (new Vector2(58, 76), new Vector2(57, 116), 7f),   // middle
                (new Vector2(70, 75), new Vector2(74, 112), 6.5f), // ring
                (new Vector2(81, 70), new Vector2(89, 100), 5.5f), // little
                (new Vector2(40, 46), new Vector2(18, 68), 7f),    // thumb
            };
            var rng = new System.Random(7);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(x, y);
                float best = float.MaxValue;
                foreach (var s in segments)
                    best = Mathf.Min(best, DistToSegment(p, s.a, s.b) - s.r);
                float a = Mathf.Clamp01(1f - best / 3f);                      // soft edge
                float grain = 0.75f + 0.25f * (float)rng.NextDouble();         // uneven blood
                float drip = y < 30 && Mathf.Abs(x - 58) < 2.5f ? Mathf.Clamp01((y - 8) / 22f) : 0f; // one drip
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Max(a * grain, drip * 0.8f)));
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + t * ab);
        }

        // ------------------------------------------------------------ story notes

        static void AddStoryNotes(Transform room)
        {
            var paper = RoomBuilder.GetOrCreateMaterial("M_Paper", new Color(0.78f, 0.72f, 0.58f), 0.1f, 0f);
            Note(room, paper, "Note_Crates", new Vector3(0.42f, 0.815f, -1.22f), 20f,
                "day 4\nthe chair moved again.\nnobody sits in it.");
            Note(room, paper, "Note_Floor", new Vector3(-0.55f, 0.004f, -0.7f), -35f,
                "it only moves\nwhen you\nlook away");
            Note(room, paper, "Note_TV", new Vector3(1.02f, 0.475f, 1.08f), 45f,
                "the radio plays\nat night.\nI unplugged it.");
            Note(room, paper, "Note_Nightstand", new Vector3(0.88f, 0.805f, 0.28f), -80f,
                "if the lights die\ndo NOT stay\nin the dark");
        }

        static void Note(Transform room, Material paper, string name, Vector3 pos, float yaw, string text)
        {
            var furniture = Find(room, "Furniture") ?? room;
            var sheet = RoomBuilder.Box(furniture, name, pos, new Vector3(0.15f, 0.002f, 0.2f), paper);
            sheet.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Object.DestroyImmediate(sheet.GetComponent<Collider>());

            var reveal = new GameObject(name + "_Text");
            reveal.transform.SetParent(furniture, false);
            reveal.transform.localPosition = pos + Vector3.up * 0.003f;
            reveal.transform.localRotation = Quaternion.Euler(90f, yaw, 0);
            var fr = reveal.AddComponent<FlashlightReveal>();
            var so = new SerializedObject(fr);
            so.FindProperty("stayRevealed").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            var tmp = new GameObject("Text").AddComponent<TextMeshPro>();
            tmp.transform.SetParent(reveal.transform, false);
            tmp.text = text;
            tmp.fontSize = 0.15f;
            tmp.fontStyle = FontStyles.Italic;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.12f, 0.08f, 0.06f);
            tmp.rectTransform.sizeDelta = new Vector2(0.14f, 0.18f);
        }

        // ------------------------------------------------------------ helpers

        static Material UnlitMaterial(string name, Color color)
        {
            string path = $"{Folder}/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}

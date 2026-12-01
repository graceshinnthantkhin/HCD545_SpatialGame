using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LightsOut.Environment.Editor
{
    /// <summary>
    /// Replaces the grey blockout boxes with the realistic Poly Haven (CC0) models.
    /// Each model is scaled to the size of the box it replaces and gets a box collider of its
    /// own size, so surfaces stay at the same height and Member A's anchors still fit.
    /// Called by <see cref="RoomBuilder.Build"/>; models that are missing are simply skipped.
    /// </summary>
    static class RoomDresser
    {
        const string ModelFolder = "Assets/_Game/Environment/Models";
        const string MaterialFolder = "Assets/_Game/Environment/Materials/Models";

        enum Fit { Height, Width }
        enum Pivot { Bottom, Top, Back }

        class Dressing
        {
            public string Name, Model;
            public string[] Replace = new string[0]; // boxes to replace (their size and place are used)
            public bool KeepBoxes;                  // keep the box (collider + children) but hide it
            public Vector3? Position;               // used when nothing is replaced
            public float Yaw;
            public Fit Fit = Fit.Height;
            public float Size;                      // height or width in metres (0 = use the box)
            public float MaxHeight;                 // optional cap
            public Pivot Pivot = Pivot.Bottom;
            public bool Collider = true;
            public bool Static = true;              // false for things that move (the haunted chair)
        }

        static readonly Dressing[] Dressings =
        {
            new Dressing { Name = "Table", Model = "WoodenTable_02",
                Replace = new[] { "Table_Top", "Table_Leg_0", "Table_Leg_1", "Table_Leg_2", "Table_Leg_3" } },
            new Dressing { Name = "Nightstand", Model = "ClassicNightstand_01",
                Replace = new[] { "DrawerUnit" }, Yaw = -90f },
            // Shelf_01 is a tall standing shelf: its top replaces the high shelf plank.
            new Dressing { Name = "TallShelf", Model = "Shelf_01",
                Replace = new[] { "Shelf", "Shelf_Post" }, Yaw = 90f },
            new Dressing { Name = "CassettePlayer", Model = "cassette_player",
                Replace = new[] { "Radio" }, KeepBoxes = true, Size = 0.25f, Yaw = -90f },
            new Dressing { Name = "RockingChair", Model = "Rockingchair_01",
                Position = new Vector3(-0.95f, 0f, -1.0f), Yaw = 135f, Size = 1.0f, Static = false },
            new Dressing { Name = "PictureFrame", Model = "hanging_picture_frame_01",
                Position = new Vector3(1.48f, 1.25f, 0.6f), Yaw = -90f, Fit = Fit.Width, Size = 0.45f,
                Pivot = Pivot.Back, Collider = false },
            // ---- clutter (CC0 Poly Haven): the room looks lived-in and abandoned
            new Dressing { Name = "OldTV", Model = "Television_01",
                Position = new Vector3(1.1f, 0f, 1.15f), Yaw = -135f, Size = 0.47f },
            new Dressing { Name = "Crate_Large", Model = "wooden_crate_02",
                Position = new Vector3(0.5f, 0f, -1.25f), Yaw = 0f, Size = 0.46f },
            new Dressing { Name = "Crate_Small", Model = "wooden_crate_01",
                Position = new Vector3(0.62f, 0.46f, -1.28f), Yaw = 8f, Size = 0.35f },
            new Dressing { Name = "Bucket", Model = "wooden_bucket_01",
                Position = new Vector3(-1.1f, 0f, 0.95f), Yaw = 20f, Size = 0.55f },
            new Dressing { Name = "Candlestick", Model = "wooden_candlestick",
                Position = new Vector3(0.7f, 0.8f, -0.12f), Size = 0.22f },
            new Dressing { Name = "StoppedClock", Model = "wall_clock",
                Position = new Vector3(-1.49f, 1.75f, -0.7f), Yaw = 90f, Fit = Fit.Width, Size = 0.32f,
                Pivot = Pivot.Back, Collider = false },
            new Dressing { Name = "RustedCan", Model = "can_rusted",
                Position = new Vector3(0.78f, 0f, 1.25f), Yaw = 30f, Size = 0.15f, Static = false },
            new Dressing { Name = "FoodCans", Model = "russian_food_cans_01",
                Position = new Vector3(0.85f, 0f, -0.48f), Yaw = 70f, Size = 0.085f },
            new Dressing { Name = "CeilingLamp", Model = "hanging_industrial_lamp",
                Position = new Vector3(0f, 2.6f, 0.3f), Fit = Fit.Width, Size = 0.35f, MaxHeight = 0.5f,
                Pivot = Pivot.Top, Collider = false },
        };

        public static void Dress(Transform room)
        {
            foreach (var d in Dressings)
            {
                var model = LoadModel(d.Model);
                if (model == null) continue;

                var boxes = new List<Transform>();
                foreach (var n in d.Replace)
                {
                    var t = FindDeep(room, n);
                    if (t) boxes.Add(t);
                }
                if (d.Replace.Length > 0 && boxes.Count == 0) continue;

                // Where the model goes: the bottom centre of the boxes, or the given position.
                Bounds target = default;
                Vector3 anchor;
                if (boxes.Count > 0)
                {
                    target = WorldBounds(boxes);
                    anchor = new Vector3(target.center.x, target.min.y, target.center.z);
                }
                else anchor = d.Position ?? Vector3.zero;

                var parent = boxes.Count > 0 ? boxes[0].parent : FindDeep(room, "Furniture") ?? room;
                var wrapper = new GameObject(d.Name).transform;
                wrapper.SetParent(parent, false);
                wrapper.position = anchor;
                wrapper.rotation = Quaternion.Euler(0f, d.Yaw, 0f);

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                instance.transform.SetParent(wrapper, false);
                ApplyMaterials(instance, d.Model);

                // Scale the model to the box (or the given size), then move its pivot to the anchor.
                var mb = LocalBounds(wrapper, instance);
                float scale;
                if (d.Fit == Fit.Height)
                    scale = (d.Size > 0 ? d.Size : target.size.y) / Mathf.Max(mb.size.y, 0.001f);
                else
                    scale = d.Size / Mathf.Max(Mathf.Max(mb.size.x, mb.size.z), 0.001f);
                if (d.MaxHeight > 0 && mb.size.y * scale > d.MaxHeight)
                    scale = d.MaxHeight / mb.size.y;

                Vector3 pivot = d.Pivot switch
                {
                    Pivot.Top => new Vector3(mb.center.x, mb.max.y, mb.center.z),
                    Pivot.Back => new Vector3(mb.center.x, mb.min.y, mb.min.z),
                    _ => new Vector3(mb.center.x, mb.min.y, mb.center.z),
                };
                instance.transform.localScale *= scale;
                instance.transform.localPosition = -pivot * scale;

                if (d.Collider)
                {
                    var col = wrapper.gameObject.AddComponent<BoxCollider>();
                    col.size = mb.size * scale;
                    col.center = (mb.center - pivot) * scale;
                }

                if (d.Static)
                    foreach (var t in wrapper.GetComponentsInChildren<Transform>(true))
                        GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                        StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI |
                        StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);

                foreach (var box in boxes)
                {
                    if (d.KeepBoxes)
                    {
                        var r = box.GetComponent<Renderer>();
                        if (r) r.enabled = false;
                    }
                    else Object.DestroyImmediate(box.gameObject);
                }

                if (d.Name == "CeilingLamp") HangBulbUnderLamp(room, wrapper, mb, scale, pivot);
            }
        }

        /// <summary>Moves the emissive bulb and the ceiling light to the bottom of the lamp shade.</summary>
        static void HangBulbUnderLamp(Transform room, Transform lamp, Bounds mb, float scale, Vector3 pivot)
        {
            float bottomY = lamp.position.y + (mb.min.y - pivot.y) * scale;
            var bulb = FindDeep(room, "CeilingBulb");
            var light = FindDeep(room, "CeilingLight");
            if (bulb)
            {
                bulb.position = new Vector3(lamp.position.x, bottomY + 0.04f, lamp.position.z);
                bulb.localScale = Vector3.one * 0.07f;
            }
            if (light) light.position = new Vector3(lamp.position.x, bottomY - 0.05f, lamp.position.z);
        }

        // ------------------------------------------------------------ materials

        /// <summary>
        /// Gives every part of the model a URP Lit material built from the Poly Haven textures
        /// (base colour + normal map), matched by the material slot's name.
        /// </summary>
        static void ApplyMaterials(GameObject instance, string modelName)
        {
            string texDir = $"{ModelFolder}/{modelName}/textures";
            if (!AssetDatabase.IsValidFolder(texDir)) return;

            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string slot = mats[i] ? mats[i].name : modelName;
                    mats[i] = GetModelMaterial(modelName, slot, texDir);
                }
                r.sharedMaterials = mats;
            }
        }

        static Material GetModelMaterial(string modelName, string slot, string texDir)
        {
            string safe = slot.Replace(" ", "_").Replace("(Instance)", "").Trim();
            string path = $"{MaterialFolder}/{safe}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;

            EnsureFolder(MaterialFolder);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = safe };
            mat.enableInstancing = true;
            mat.SetFloat("_Smoothness", 0.25f);

            var diff = FindTexture(texDir, safe, "_diff");
            var nor = FindTexture(texDir, safe, "_nor_gl");
            if (diff) mat.SetTexture("_BaseMap", diff);
            if (nor)
            {
                mat.SetTexture("_BumpMap", nor);
                mat.EnableKeyword("_NORMALMAP");
            }

            bool isGlass = safe.ToLowerInvariant().Contains("glass");
            if (isGlass)
            {
                // Simple see-through glass for the lamp shade.
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_Smoothness", 0.85f);
                mat.SetColor("_BaseColor", new Color(1f, 0.95f, 0.85f, 0.25f));
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>
        /// Finds the texture whose name best matches the material slot, e.g. slot
        /// "cassette_player_tape" → "cassette_player_tape_orangeblue_diff_1k.png".
        /// </summary>
        static Texture2D FindTexture(string dir, string slot, string kind)
        {
            Texture2D best = null;
            int bestScore = -1;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(p);
                if (!file.Contains(kind)) continue;
                string stem = file.Substring(0, file.IndexOf(kind));
                int score = CommonPrefix(stem.ToLowerInvariant(), slot.ToLowerInvariant());
                if (slot.ToLowerInvariant().Contains("glass") != stem.ToLowerInvariant().Contains("glass")) score -= 100;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                }
            }
            return best;
        }

        static int CommonPrefix(string a, string b)
        {
            int n = Mathf.Min(a.Length, b.Length), i = 0;
            while (i < n && a[i] == b[i]) i++;
            return i;
        }

        // ------------------------------------------------------------ helpers

        static GameObject LoadModel(string name)
        {
            string dir = $"{ModelFolder}/{name}";
            if (!AssetDatabase.IsValidFolder(dir)) return null;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { dir }))
                return AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            return null;
        }

        static Bounds WorldBounds(List<Transform> boxes)
        {
            var b = boxes[0].GetComponent<Renderer>().bounds;
            foreach (var t in boxes) b.Encapsulate(t.GetComponent<Renderer>().bounds);
            return b;
        }

        /// <summary>Bounds of all renderers of <paramref name="go"/>, in <paramref name="space"/>'s local space.</summary>
        static Bounds LocalBounds(Transform space, GameObject go)
        {
            bool any = false;
            var result = new Bounds();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = space.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!any) { result = new Bounds(p, Vector3.zero); any = true; }
                    else result.Encapsulate(p);
                }
            }
            return result;
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}

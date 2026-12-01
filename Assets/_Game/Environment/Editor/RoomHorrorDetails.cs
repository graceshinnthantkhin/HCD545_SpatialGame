using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;

namespace LightsOut.Environment.Editor
{
    /// <summary>
    /// Horror details that make the room feel like a place (presence):
    /// haunted rocking chair, dust in the air, boarded-up window with moonlight,
    /// writing in "blood" revealed by the flashlight, scratch marks, a hint note,
    /// footsteps above the ceiling and a knock on the door after the power returns.
    /// </summary>
    static class RoomHorrorDetails
    {
        const string Folder = RoomBuilder.RootFolder;

        public static void Add(Transform room)
        {
            AddHauntedChair(room);
            AddDust(room);
            AddBoardedWindow(room);
            AddWritings(room);
            AddScratches(room);
            AddHintNote(room);
            AddSoundEvents(room);
            AddLightProbes(room);
        }

        /// <summary>Light probes so moving things (fuses, flashlight, hands, the chair) get the baked light too.</summary>
        static void AddLightProbes(Transform room)
        {
            var go = new GameObject("LightProbes");
            go.transform.SetParent(room, false);
            var group = go.AddComponent<LightProbeGroup>();
            var positions = new System.Collections.Generic.List<Vector3>();
            foreach (float x in new[] { -1.2f, 0f, 1.2f })
            foreach (float y in new[] { 0.3f, 1.3f, 2.3f })
            foreach (float z in new[] { -1.2f, 0f, 1.2f })
                positions.Add(new Vector3(x, y, z));
            group.probePositions = positions.ToArray();
        }

        // ------------------------------------------------------------ chair

        static void AddHauntedChair(Transform room)
        {
            var chair = Find(room, "RockingChair");
            if (!chair) return;
            var creak = chair.gameObject.AddComponent<AudioSource>();
            creak.playOnAwake = false;
            creak.spatialBlend = 1f;
            creak.minDistance = 0.4f;
            creak.maxDistance = 6f;
            creak.dopplerLevel = 0f;
            creak.rolloffMode = AudioRolloffMode.Logarithmic;

            var haunted = chair.gameObject.AddComponent<HauntedRockingChair>();
            var so = new SerializedObject(haunted);
            so.FindProperty("creak").objectReferenceValue = creak;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------ dust

        static void AddDust(Transform room)
        {
            var go = new GameObject("DustInTheAir");
            go.transform.SetParent(room, false);
            go.transform.localPosition = new Vector3(0f, 1.3f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.01f);
            main.startColor = new Color(1f, 1f, 1f, 0.7f);
            main.maxParticles = 350;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = -0.002f;

            var emission = ps.emission;
            emission.rateOverTime = 30f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.8f, 2.4f, 2.8f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.04f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.05f;

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f),
                              new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = DustMaterial();
        }

        /// <summary>Lit particle material: the dust is only visible where a light (the flashlight) hits it.</summary>
        static Material DustMaterial()
        {
            string path = $"{Folder}/Materials/M_Dust.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;

            var shader = Shader.Find("Universal Render Pipeline/Particles/Simple Lit");
            mat = new Material(shader) { name = "M_Dust" };
            mat.SetTexture("_BaseMap", SoftDotTexture());
            mat.SetColor("_BaseColor", new Color(0.85f, 0.85f, 0.8f, 0.55f));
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

        static Texture2D SoftDotTexture()
        {
            string dir = $"{Folder}/Textures/Generated";
            string path = $"{dir}/SoftDot.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;

            RoomBuilder.EnsureFolder(dir);
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size / 2f) / (size / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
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

        // ------------------------------------------------------------ window

        static void AddBoardedWindow(Transform room)
        {
            var wood = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/Materials/M_Wood.mat");
            var night = RoomBuilder.GetOrCreateMaterial("M_NightGlass", new Color(0.01f, 0.015f, 0.03f), 0.15f, 0f, emissive: true);
            night.SetColor("_EmissionColor", new Color(0.015f, 0.025f, 0.06f));
            night.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(night);

            var w = RoomBuilder.Group(room, "BoardedWindow");
            w.localPosition = new Vector3(0.55f, 1.55f, -1.5f); // on the back wall's inner face

            RoomBuilder.StaticBox(w, "NightSky", new Vector3(0, 0, 0.003f), new Vector3(0.7f, 0.9f, 0.005f), night);
            RoomBuilder.StaticBox(w, "Frame_Top", new Vector3(0, 0.48f, 0.03f), new Vector3(0.82f, 0.06f, 0.06f), wood);
            RoomBuilder.StaticBox(w, "Frame_Bottom", new Vector3(0, -0.48f, 0.03f), new Vector3(0.82f, 0.06f, 0.06f), wood);
            RoomBuilder.StaticBox(w, "Frame_Left", new Vector3(-0.38f, 0, 0.03f), new Vector3(0.06f, 0.9f, 0.06f), wood);
            RoomBuilder.StaticBox(w, "Frame_Right", new Vector3(0.38f, 0, 0.03f), new Vector3(0.06f, 0.9f, 0.06f), wood);

            // Planks nailed across, with gaps for the moonlight.
            var p1 = RoomBuilder.StaticBox(w, "Plank_1", new Vector3(0, 0.3f, 0.075f), new Vector3(0.9f, 0.12f, 0.025f), wood);
            var p2 = RoomBuilder.StaticBox(w, "Plank_2", new Vector3(0.02f, 0.02f, 0.075f), new Vector3(0.92f, 0.11f, 0.025f), wood);
            var p3 = RoomBuilder.StaticBox(w, "Plank_3", new Vector3(-0.01f, -0.29f, 0.075f), new Vector3(0.9f, 0.12f, 0.025f), wood);
            p1.transform.localRotation = Quaternion.Euler(0, 0, 4f);
            p2.transform.localRotation = Quaternion.Euler(0, 0, -9f);
            p3.transform.localRotation = Quaternion.Euler(0, 0, 3f);

            // Cold moonlight from behind the planks; their shadows make streaks across the room.
            var moon = new GameObject("MoonLight");
            moon.transform.SetParent(w, false);
            moon.transform.localPosition = new Vector3(0, 0.05f, 0.035f);
            Vector3 target = new Vector3(0f, 0.4f, 0.2f);
            moon.transform.rotation = Quaternion.LookRotation(target - (w.position + moon.transform.localPosition));
            var light = moon.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(0.55f, 0.66f, 1f);
            light.intensity = 5f;
            light.range = 6f;
            light.spotAngle = 75f;
            light.innerSpotAngle = 35f;
            light.shadows = LightShadows.Hard;
            light.shadowResolution = UnityEngine.Rendering.LightShadowResolution.Low;
            // Mixed so it works before baking; switch to Baked after baking lighting (cheaper on Quest).
            light.lightmapBakeType = LightmapBakeType.Mixed;
        }

        // ------------------------------------------------------------ writing

        static void AddWritings(Transform room)
        {
            // The door code, scrawled on the front wall above the door.
            var codeAnchor = Find(room, "DoorCodeReveal");
            if (codeAnchor)
            {
                var code = BloodText(codeAnchor, "Code", PuzzleSettings.DoorCode, 2.2f, new Vector2(0.9f, 0.35f));
                code.color = new Color(0.9f, 0.12f, 0.09f, 1f);
                code.transform.localRotation = Quaternion.Euler(0, 0, -7f);

                // Teammates' fix (PR #5): the code stays readable once found, and when the lights are on.
                var reveal = codeAnchor.GetComponent<FlashlightReveal>();
                if (reveal)
                {
                    var so = new SerializedObject(reveal);
                    so.FindProperty("stayRevealed").boolValue = true;
                    so.FindProperty("revealWhenLightsOn").boolValue = true;
                    so.FindProperty("fullRevealIntensity").floatValue = 0.8f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // A warning on the right wall, near the window side of the room.
            var warn = new GameObject("WarningReveal");
            warn.transform.SetParent(room, false);
            warn.transform.localPosition = new Vector3(0.98f, 1.88f, 1.49f); // front wall, right of the door
            warn.transform.localRotation = Quaternion.identity;
            warn.AddComponent<FlashlightReveal>();
            var w = BloodText(warn.transform, "Text", "IT'S BEHIND YOU", 1.1f, new Vector2(1.0f, 0.25f));
            w.transform.localRotation = Quaternion.Euler(0, 0, 4f);
        }

        static TextMeshPro BloodText(Transform parent, string name, string text, float size, Vector2 area)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold | FontStyles.Italic;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.5f, 0.03f, 0.02f, 0.95f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = area;
            return tmp;
        }

        // ------------------------------------------------------------ scratches

        static void AddScratches(Transform room)
        {
            var door = Find(room, "DoorPivot");
            if (!door) return;
            var mat = RoomBuilder.GetOrCreateMaterial("M_Scratch", new Color(0.06f, 0.035f, 0.03f), 0.05f, 0f);
            var group = RoomBuilder.Group(door, "Scratches");
            group.localPosition = new Vector3(0.62f, 1.05f, -0.03f); // inside face of the door, near the handle side
            for (int i = 0; i < 5; i++)
            {
                var s = RoomBuilder.Box(group, $"Scratch_{i}", new Vector3(i * 0.025f, Random.Range(-0.03f, 0.03f), 0),
                    new Vector3(0.006f, Random.Range(0.22f, 0.34f), 0.003f), mat);
                s.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-12f, -4f));
                Object.DestroyImmediate(s.GetComponent<Collider>());
            }
        }

        // ------------------------------------------------------------ note

        static void AddHintNote(Transform room)
        {
            var paper = RoomBuilder.GetOrCreateMaterial("M_Paper", new Color(0.78f, 0.72f, 0.58f), 0.1f, 0f);
            var furniture = Find(room, "Furniture") ?? room;
            var note = RoomBuilder.Box(furniture, "HintNote", new Vector3(0.02f, 0.752f, 0.42f),
                new Vector3(0.15f, 0.002f, 0.2f), paper);
            note.transform.localRotation = Quaternion.Euler(0, 12f, 0);

            var reveal = new GameObject("HintNoteText");
            reveal.transform.SetParent(furniture, false);
            reveal.transform.localPosition = new Vector3(0.02f, 0.755f, 0.42f);
            reveal.transform.localRotation = Quaternion.Euler(90f, 12f, 0); // lying flat, readable from above
            var r = reveal.AddComponent<FlashlightReveal>();
            var so = new SerializedObject(r);
            so.FindProperty("stayRevealed").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            var tmp = new GameObject("Text").AddComponent<TextMeshPro>();
            tmp.transform.SetParent(reveal.transform, false);
            tmp.text = "the power is out\nfind the 3 fuses\nbefore it finds you";
            tmp.fontSize = 0.16f;
            tmp.fontStyle = FontStyles.Italic;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.12f, 0.08f, 0.06f);
            tmp.rectTransform.sizeDelta = new Vector2(0.14f, 0.18f);
        }

        // ------------------------------------------------------------ sound events

        static void AddSoundEvents(Transform room)
        {
            var audio = Find(room, "Audio") ?? room;

            var steps = RoomBuilder.AudioObject(audio, "Footsteps_Above", new Vector3(0.4f, 2.75f, -0.3f));
            RoomBuilder.Configure(steps, positional: true, SpatialAudioEmitter.PlayMode.RandomInterval, 0.6f, 0.8f, 8f);
            var so = new SerializedObject(steps);
            so.FindProperty("intervalRange").vector2Value = new Vector2(35f, 80f);
            so.ApplyModifiedPropertiesWithoutUndo();

            var knock = RoomBuilder.AudioObject(audio, "DoorKnock", new Vector3(0f, 1.3f, RoomBuilderDoorZ));
            RoomBuilder.Configure(knock, positional: true, SpatialAudioEmitter.PlayMode.Manual, 1f, 0.5f, 8f);
            var delayed = knock.gameObject.AddComponent<DelayedSound>();
            var dso = new SerializedObject(delayed);
            dso.FindProperty("emitter").objectReferenceValue = knock;
            dso.ApplyModifiedPropertiesWithoutUndo();

            var lighting = room.GetComponent<RoomLightingController>();
            if (lighting) UnityEventTools.AddVoidPersistentListener(lighting.onLightsOn, delayed.PlayDelayed);
        }

        const float RoomBuilderDoorZ = 1.6f; // just outside the door

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}

namespace LightsOut.Environment.Editor
{
    static class TmpSetup
    {
        /// <summary>Batch-mode helper: imports TextMeshPro's essential resources (fonts, shaders).</summary>
        public static void ImportEssentials()
        {
            string path = System.IO.Path.GetFullPath(
                "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            AssetDatabase.importPackageCompleted += _ => EditorApplication.Exit(0);
            AssetDatabase.importPackageFailed += (_, error) => { Debug.LogError(error); EditorApplication.Exit(1); };
            Debug.Log("[TmpSetup] Importing " + path);
            AssetDatabase.ImportPackage(path, false);
        }
    }
}

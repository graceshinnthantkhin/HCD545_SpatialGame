using UnityEditor;
using UnityEngine;

namespace LightsOut.Environment.Editor
{
    /// <summary>
    /// Builds the "Lights Out" room blockout as a prefab (Member B: environment).
    /// Menu: Lights Out > Build Room Blockout Prefab.
    ///
    /// Layout (player stands at the origin facing +Z, inside a 3 m x 3 m room):
    /// table in front, drawer unit on the right, high shelf on the left (ray grab),
    /// fuse box front-left, keypad front-right, door in the front wall.
    /// Everything the core loop needs is within about 0.85 m of the origin, so it
    /// can be played with hands and without travel.
    ///
    /// Empty "...Anchor" / "...Spawn" objects mark where Member A's interactables go.
    /// Primitive boxes are placeholders: swap them for Kenney (CC0) models later.
    /// </summary>
    public static class RoomBuilder
    {
        internal const string RootFolder = "Assets/_Game/Environment";
        const string MaterialFolder = RootFolder + "/Materials";
        const string PrefabFolder = RootFolder + "/Prefabs";
        const string PrefabPath = PrefabFolder + "/Room_Blockout.prefab";

        const float RoomHalf = 1.5f;   // room is 3 m x 3 m
        const float RoomHeight = 2.6f;
        const float WallThickness = 0.1f;
        const float DoorWidth = 0.9f;
        const float DoorHeight = 2.0f;

        [MenuItem("Lights Out/Build Room Blockout Prefab")]
        static void BuildFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null &&
                !EditorUtility.DisplayDialog("Rebuild room?",
                    $"{PrefabPath} already exists. Rebuilding overwrites any manual changes to it.",
                    "Rebuild", "Cancel"))
                return;

            var prefab = Build();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }

        /// <summary>Entry point for Unity -batchmode -executeMethod.</summary>
        public static void BuildFromCommandLine() => Build();

        public static GameObject Build()
        {
            EnsureFolder(RootFolder);
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);

            var wallMat = GetOrCreateMaterial("M_Wall", new Color(0.26f, 0.29f, 0.25f), 0.15f, 0f);
            var floorMat = GetOrCreateMaterial("M_Floor", new Color(0.20f, 0.13f, 0.09f), 0.2f, 0f);
            var ceilingMat = GetOrCreateMaterial("M_Ceiling", new Color(0.5f, 0.5f, 0.48f), 0.1f, 0f);
            var woodMat = GetOrCreateMaterial("M_Wood", new Color(0.34f, 0.21f, 0.12f), 0.25f, 0f);
            var metalMat = GetOrCreateMaterial("M_Metal", new Color(0.33f, 0.34f, 0.36f), 0.45f, 0.6f);
            var bulbMat = GetOrCreateMaterial("M_Bulb", new Color(1f, 0.92f, 0.75f), 0.6f, 0f, emissive: true);

            // Realistic Poly Haven (CC0) surfaces, used when the textures are in the project.
            ApplySurface(wallMat, "decrepit_wallpaper", new Vector2(2f, 1.7f), new Color(0.75f, 0.72f, 0.68f));
            ApplySurface(floorMat, "dark_wooden_planks", new Vector2(2f, 2f), Color.white);
            ApplySurface(ceilingMat, "damaged_plaster", new Vector2(2f, 2f), new Color(0.7f, 0.7f, 0.68f));
            ApplySurface(woodMat, "distressed_painted_planks", new Vector2(1f, 2f), new Color(0.8f, 0.78f, 0.75f));
            ApplySurface(metalMat, "rusty_metal_02", new Vector2(0.5f, 0.5f), new Color(0.45f, 0.45f, 0.45f));
            var beamMat = GetOrCreateMaterial("M_Beam", new Color(0.2f, 0.13f, 0.09f), 0.2f, 0f);
            ApplySurface(beamMat, "dark_wooden_planks", new Vector2(0.15f, 1.5f), new Color(0.6f, 0.55f, 0.5f));

            var root = new GameObject("Room");
            try
            {
                BuildStructure(root.transform, wallMat, floorMat, ceilingMat);
                BuildFurniture(root.transform, woodMat, metalMat, beamMat, out var radio);
                BuildDoor(root.transform, woodMat);
                BuildAnchors(root.transform);
                BuildCodeReveal(root.transform);
                BuildAudio(root.transform, radio);
                BuildLighting(root.transform, bulbMat);
                RoomDresser.Dress(root.transform);
                BuildAtmosphere(root.transform);
                RoomHorrorDetails.Add(root.transform);
                RoomScares.Add(root.transform);

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[RoomBuilder] Saved {PrefabPath}");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ---------------------------------------------------------------- structure

        static void BuildStructure(Transform root, Material wallMat, Material floorMat, Material ceilingMat)
        {
            var s = Group(root, "Structure");
            float w = WallThickness, h = RoomHeight, r = RoomHalf;

            StaticBox(s, "Floor", new Vector3(0, -w / 2, 0), new Vector3(2 * r, w, 2 * r), floorMat);
            StaticBox(s, "Ceiling", new Vector3(0, h + w / 2, 0), new Vector3(2 * r, w, 2 * r), ceilingMat);
            StaticBox(s, "Wall_Back", new Vector3(0, h / 2, -r - w / 2), new Vector3(2 * r + 2 * w, h, w), wallMat);
            StaticBox(s, "Wall_Left", new Vector3(-r - w / 2, h / 2, 0), new Vector3(w, h, 2 * r), wallMat);
            // Right wall with an opening at the back into a long dark corridor (CorridorZ1..CorridorZ2).
            float frontLen = r - CorridorZ2;                 // from the opening to the front wall
            StaticBox(s, "Wall_Right_Front", new Vector3(r + w / 2, h / 2, CorridorZ2 + frontLen / 2), new Vector3(w, h, frontLen), wallMat);
            float backLen = CorridorZ1 + r;                  // from the back wall to the opening
            StaticBox(s, "Wall_Right_Back", new Vector3(r + w / 2, h / 2, -r + backLen / 2), new Vector3(w, h, backLen), wallMat);
            StaticBox(s, "Wall_Right_Header", new Vector3(r + w / 2, CorridorHeight + (h - CorridorHeight) / 2, (CorridorZ1 + CorridorZ2) / 2),
                new Vector3(w, h - CorridorHeight, CorridorZ2 - CorridorZ1), wallMat);
            BuildCorridor(s, wallMat, floorMat, ceilingMat);

            // Front wall with a door opening in the middle.
            float side = r + w - DoorWidth / 2;            // width of each side segment
            float sideX = DoorWidth / 2 + side / 2;
            StaticBox(s, "Wall_Front_L", new Vector3(-sideX, h / 2, r + w / 2), new Vector3(side, h, w), wallMat);
            StaticBox(s, "Wall_Front_R", new Vector3(sideX, h / 2, r + w / 2), new Vector3(side, h, w), wallMat);
            StaticBox(s, "Wall_Front_Header",
                new Vector3(0, DoorHeight + (h - DoorHeight) / 2, r + w / 2),
                new Vector3(DoorWidth, h - DoorHeight, w), wallMat);

            BuildTrim(s);
        }

        // Corridor behind the nightstand, through the right wall: 0.8 m wide, 5 m long, fading into fog.
        internal const float CorridorZ1 = -1.35f, CorridorZ2 = -0.55f;
        internal const float CorridorHeight = 2.1f, CorridorLength = 5.5f;

        /// <summary>
        /// A long, narrow, dark hallway leading away from the room. The puzzle stays in the room
        /// (everything within reach), but the darkness behind the player suddenly has depth:
        /// footsteps come down this corridor and the creature can stand at the far end.
        /// </summary>
        static void BuildCorridor(Transform s, Material wallMat, Material floorMat, Material ceilingMat)
        {
            float r = RoomHalf, w = WallThickness, len = CorridorLength, hh = CorridorHeight + 0.25f;
            float x0 = r + w, xc = x0 + len / 2, zc = (CorridorZ1 + CorridorZ2) / 2, width = CorridorZ2 - CorridorZ1;
            var c = Group(s, "Corridor");
            StaticBox(c, "Corridor_Floor", new Vector3(xc, -w / 2, zc), new Vector3(len + w, w, width), floorMat);
            StaticBox(c, "Corridor_Ceiling", new Vector3(xc, hh + w / 2, zc), new Vector3(len + w, w, width), ceilingMat);
            StaticBox(c, "Corridor_Wall_Front", new Vector3(xc, hh / 2, CorridorZ2 + w / 2), new Vector3(len + w, hh, w), wallMat);
            StaticBox(c, "Corridor_Wall_Back", new Vector3(xc, hh / 2, CorridorZ1 - w / 2), new Vector3(len + w, hh, w), wallMat);
            StaticBox(c, "Corridor_End", new Vector3(x0 + len + w / 2, hh / 2, zc), new Vector3(w, hh, width + 2 * w), wallMat);
            // A closed door far down the hall, barely visible: something came from there.
            var wood = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/M_Wood.mat");
            if (wood) StaticBox(c, "Corridor_FarDoor", new Vector3(x0 + len - 0.01f, 1.0f, zc), new Vector3(0.04f, 2.0f, width - 0.1f), wood);

            // Points for sounds and the creature to use.
            var marks = Group(c, "CorridorMarks");
            for (int i = 0; i <= 5; i++)
            {
                var m = new GameObject($"Step_{i}").transform;
                m.SetParent(marks, false);
                m.localPosition = new Vector3(x0 + len - 0.4f - i * (len - 0.6f) / 5f, 0f, zc + (i % 2 == 0 ? -0.08f : 0.08f));
            }
        }

        /// <summary>
        /// Architectural details that stop the room looking like a box: skirting boards,
        /// a door frame and two ceiling beams resting on the pillars.
        /// </summary>
        static void BuildTrim(Transform s)
        {
            var trimMat = GetOrCreateMaterial("M_Trim", new Color(0.18f, 0.12f, 0.08f), 0.2f, 0f);
            ApplySurface(trimMat, "distressed_painted_planks", new Vector2(2f, 0.2f), new Color(0.45f, 0.4f, 0.36f));
            var beamMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/M_Beam.mat") ?? trimMat;

            float r = RoomHalf, bh = 0.12f, bd = 0.02f;
            var t = Group(s, "Trim");

            // Skirting boards along the bottom of each wall (front wall split around the door).
            StaticBox(t, "Skirting_Back", new Vector3(0, bh / 2, -r + bd / 2), new Vector3(2 * r, bh, bd), trimMat);
            StaticBox(t, "Skirting_Left", new Vector3(-r + bd / 2, bh / 2, 0), new Vector3(bd, bh, 2 * r), trimMat);
            float rf = r - CorridorZ2, rb = CorridorZ1 + r;
            StaticBox(t, "Skirting_Right_Front", new Vector3(r - bd / 2, bh / 2, CorridorZ2 + rf / 2), new Vector3(bd, bh, rf), trimMat);
            StaticBox(t, "Skirting_Right_Back", new Vector3(r - bd / 2, bh / 2, -r + rb / 2), new Vector3(bd, bh, rb), trimMat);
            // Frame around the corridor opening.
            StaticBox(t, "CorridorFrame_Front", new Vector3(r - 0.015f, CorridorHeight / 2, CorridorZ2 + 0.04f), new Vector3(0.03f, CorridorHeight, 0.08f), trimMat);
            StaticBox(t, "CorridorFrame_Back", new Vector3(r - 0.015f, CorridorHeight / 2, CorridorZ1 - 0.04f), new Vector3(0.03f, CorridorHeight, 0.08f), trimMat);
            StaticBox(t, "CorridorFrame_Top", new Vector3(r - 0.015f, CorridorHeight + 0.04f, (CorridorZ1 + CorridorZ2) / 2),
                new Vector3(0.03f, 0.08f, CorridorZ2 - CorridorZ1 + 0.16f), trimMat);
            float side = r - DoorWidth / 2 - 0.08f;
            StaticBox(t, "Skirting_Front_L", new Vector3(-(r - side / 2), bh / 2, r - bd / 2), new Vector3(side, bh, bd), trimMat);
            StaticBox(t, "Skirting_Front_R", new Vector3(r - side / 2, bh / 2, r - bd / 2), new Vector3(side, bh, bd), trimMat);

            // Door frame (casing) around the opening.
            float cw = 0.08f, cd = 0.03f;
            StaticBox(t, "DoorFrame_L", new Vector3(-(DoorWidth / 2 + cw / 2), (DoorHeight + cw) / 2, r - cd / 2),
                new Vector3(cw, DoorHeight + cw, cd), trimMat);
            StaticBox(t, "DoorFrame_R", new Vector3(DoorWidth / 2 + cw / 2, (DoorHeight + cw) / 2, r - cd / 2),
                new Vector3(cw, DoorHeight + cw, cd), trimMat);
            StaticBox(t, "DoorFrame_Top", new Vector3(0, DoorHeight + cw / 2, r - cd / 2),
                new Vector3(DoorWidth + 2 * cw, cw, cd), trimMat);

            // Ceiling beams; the front one rests on the fuse-box and keypad pillars.
            StaticBox(t, "CeilingBeam_Front", new Vector3(0, RoomHeight - 0.09f, 0.86f), new Vector3(2 * r, 0.18f, 0.15f), beamMat);
            StaticBox(t, "CeilingBeam_Back", new Vector3(0, RoomHeight - 0.09f, -0.6f), new Vector3(2 * r, 0.18f, 0.15f), beamMat);
        }

        static void BuildFurniture(Transform root, Material wood, Material metal, Material beam, out Transform radio)
        {
            var f = Group(root, "Furniture");

            // Table in front of the player (top at 0.75 m).
            StaticBox(f, "Table_Top", new Vector3(0, 0.73f, 0.6f), new Vector3(0.9f, 0.04f, 0.45f), wood);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * 0.4f;
                float z = 0.6f + (i < 2 ? -1 : 1) * 0.18f;
                StaticBox(f, $"Table_Leg_{i}", new Vector3(x, 0.355f, z), new Vector3(0.05f, 0.71f, 0.05f), wood);
            }

            // Drawer unit on the right; its front faces the player (-X).
            StaticBox(f, "DrawerUnit", new Vector3(0.75f, 0.4f, 0.05f), new Vector3(0.45f, 0.8f, 0.45f), wood);

            // High shelf on the left (fuse here is picked up with a ray).
            StaticBox(f, "Shelf", new Vector3(-0.9f, 1.7f, 0.2f), new Vector3(0.3f, 0.03f, 0.7f), wood);
            StaticBox(f, "Shelf_Post", new Vector3(-1.02f, 0.85f, 0.2f), new Vector3(0.04f, 1.7f, 0.04f), wood);

            // Fuse box mounted on a floor-to-ceiling wooden support pillar, front-left.
            StaticBox(f, "FuseBox_Pillar", new Vector3(-0.55f, RoomHeight / 2, 0.875f), new Vector3(0.14f, RoomHeight, 0.12f), beam);
            StaticBox(f, "FuseBox", new Vector3(-0.55f, 1.3f, 0.74f), new Vector3(0.4f, 0.45f, 0.15f), metal);

            // Keypad mounted on a second pillar, front-right.
            StaticBox(f, "Keypad_Pillar", new Vector3(0.45f, RoomHeight / 2, 0.84f), new Vector3(0.14f, RoomHeight, 0.12f), beam);
            StaticBox(f, "Keypad_Plate", new Vector3(0.45f, 1.2f, 0.76f), new Vector3(0.2f, 0.26f, 0.04f), metal);

            // Radio on the drawer unit (positioned audio source).
            radio = StaticBox(f, "Radio", new Vector3(0.75f, 0.875f, 0.12f), new Vector3(0.25f, 0.15f, 0.12f), metal).transform;
        }

        static void BuildDoor(Transform root, Material wood)
        {
            // Pivot sits on the hinge side so rotating DoorPivot around Y swings the door.
            var pivot = new GameObject("DoorPivot").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = new Vector3(-DoorWidth / 2, 0, RoomHalf + WallThickness / 2);

            var door = Box(pivot, "Door", new Vector3(DoorWidth / 2, DoorHeight / 2, 0),
                new Vector3(DoorWidth - 0.02f, DoorHeight - 0.01f, 0.05f), wood);
            door.isStatic = false; // the door moves, so it is not static
        }

        static void BuildAnchors(Transform root)
        {
            // Empty markers for Member A's interactables. Forward (+Z) points the way the item faces.
            var a = Group(root, "Anchors");
            var facePlayer = Quaternion.Euler(0, 180, 0);
            Anchor(a, "PlayerStart", Vector3.zero, Quaternion.identity);
            Anchor(a, "FlashlightSpawn", new Vector3(-0.25f, 0.76f, 0.55f), Quaternion.identity);
            Anchor(a, "FuseSpawn_Table", new Vector3(0.25f, 0.76f, 0.6f), Quaternion.identity);
            Anchor(a, "FuseSpawn_Drawer", new Vector3(0.62f, 0.62f, 0.05f), Quaternion.identity);
            Anchor(a, "FuseSpawn_Shelf", new Vector3(-0.9f, 1.74f, 0.2f), Quaternion.identity);
            Anchor(a, "DrawerAnchor", new Vector3(0.52f, 0.62f, 0.05f), Quaternion.Euler(0, -90, 0));
            Anchor(a, "FuseBoxAnchor", new Vector3(-0.55f, 1.3f, 0.66f), facePlayer);
            Anchor(a, "BreakerAnchor", new Vector3(-0.55f, 0.98f, 0.66f), facePlayer);
            Anchor(a, "KeypadAnchor", new Vector3(0.45f, 1.2f, 0.73f), facePlayer);
        }

        static void BuildCodeReveal(Transform root)
        {
            // Add a "TextMeshPro - Text" child here with the door code (see Environment/README.md).
            var go = new GameObject("DoorCodeReveal");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 2.28f, RoomHalf - 0.01f); // above the door
            go.AddComponent<FlashlightReveal>();
        }

        static void BuildAudio(Transform root, Transform radio)
        {
            var a = Group(root, "Audio");

            var ambient = AudioObject(a, "Ambient", new Vector3(0, 1.5f, 0));
            Configure(ambient, positional: false, SpatialAudioEmitter.PlayMode.Loop, 0.35f, 1f, 10f);

            var whisper = AudioObject(a, "Whisper_Behind", new Vector3(0.2f, 1.6f, -1.3f));
            Configure(whisper, positional: true, SpatialAudioEmitter.PlayMode.RandomInterval, 0.7f, 0.3f, 5f);

            var creak = AudioObject(a, "DoorCreak", new Vector3(0, 1.0f, RoomHalf - 0.05f));
            Configure(creak, positional: true, SpatialAudioEmitter.PlayMode.Manual, 0.9f, 0.5f, 8f);

            var radioAudio = AudioObject(radio, "RadioAudio", Vector3.zero);
            Configure(radioAudio, positional: true, SpatialAudioEmitter.PlayMode.Loop, 0.5f, 0.3f, 4f);
        }

        static void BuildLighting(Transform root, Material bulbMat)
        {
            var l = Group(root, "Lighting");

            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "CeilingBulb";
            bulb.transform.SetParent(l, false);
            bulb.transform.localPosition = new Vector3(0, RoomHeight - 0.15f, 0.3f);
            bulb.transform.localScale = Vector3.one * 0.12f;
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            var bulbRenderer = bulb.GetComponent<Renderer>();
            bulbRenderer.sharedMaterial = bulbMat;

            var lightGo = new GameObject("CeilingLight");
            lightGo.transform.SetParent(l, false);
            lightGo.transform.localPosition = new Vector3(0, RoomHeight - 0.25f, 0.3f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 4.5f;
            light.intensity = 1.5f;
            light.color = new Color(1f, 0.85f, 0.65f);
            light.shadows = LightShadows.None;   // no realtime shadows: cheaper on Quest
            light.lightmapBakeType = LightmapBakeType.Realtime; // it is switched on at runtime
            light.enabled = false;

            var controller = root.gameObject.AddComponent<RoomLightingController>();
            var so = new SerializedObject(controller);
            SetArray(so.FindProperty("roomLights"), light);
            SetArray(so.FindProperty("emissiveRenderers"), bulbRenderer);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Fog plus a global post-processing volume for a found-footage horror look:
        /// desaturated, slightly green, high contrast, dark vignette and film grain.
        /// The camera needs Post Processing ticked (Member A's XR camera) for the volume to show.
        /// </summary>
        static void BuildAtmosphere(Transform root)
        {
            root.gameObject.AddComponent<RoomAtmosphere>();

            string path = $"{RootFolder}/Settings/Room_HorrorPostFX.asset";
            EnsureFolder($"{RootFolder}/Settings");
            var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);

                var tone = profile.Add<UnityEngine.Rendering.Universal.Tonemapping>(true);
                tone.mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.ACES);

                var color = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
                color.postExposure.Override(0.3f);
                color.contrast.Override(20f);
                color.saturation.Override(-40f);
                color.colorFilter.Override(new Color(0.92f, 1f, 0.95f));

                var vignette = profile.Add<UnityEngine.Rendering.Universal.Vignette>(true);
                vignette.intensity.Override(0.42f);
                vignette.smoothness.Override(0.55f);

                var grain = profile.Add<UnityEngine.Rendering.Universal.FilmGrain>(true);
                grain.type.Override(UnityEngine.Rendering.Universal.FilmGrainLookup.Medium3);
                grain.intensity.Override(0.35f);

                foreach (var component in profile.components)
                    AssetDatabase.AddObjectToAsset(component, profile);
                AssetDatabase.SaveAssets();
            }

            var go = new GameObject("HorrorPostFX");
            go.transform.SetParent(root, false);
            var volume = go.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = profile;
        }

        // ---------------------------------------------------------------- helpers

        internal static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        internal static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        internal static GameObject StaticBox(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = Box(parent, name, pos, size, mat);
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI |
                StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic |
                StaticEditorFlags.ReflectionProbeStatic);
            return go;
        }

        static void Anchor(Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = rot;
        }

        internal static SpatialAudioEmitter AudioObject(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<AudioSource>().playOnAwake = false;
            return go.AddComponent<SpatialAudioEmitter>();
        }

        internal static void Configure(SpatialAudioEmitter emitter, bool positional, SpatialAudioEmitter.PlayMode mode,
            float volume, float minDistance, float maxDistance)
        {
            var so = new SerializedObject(emitter);
            so.FindProperty("positional").boolValue = positional;
            so.FindProperty("playMode").enumValueIndex = (int)mode;
            so.FindProperty("volume").floatValue = volume;
            so.FindProperty("minDistance").floatValue = minDistance;
            so.FindProperty("maxDistance").floatValue = maxDistance;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(SerializedProperty array, Object value)
        {
            array.arraySize = 1;
            array.GetArrayElementAtIndex(0).objectReferenceValue = value;
        }

        internal static Material GetOrCreateMaterial(string name, Color color, float smoothness, float metallic,
            bool emissive = false)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat; // keep any tweaks made in the editor

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = name };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.enableInstancing = true;
            if (emissive)
            {
                // Emission starts black; RoomLightingController raises it when the power comes on.
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Puts a Poly Haven texture set (base colour + normal map) on a material, if present.</summary>
        internal static void ApplySurface(Material mat, string textureSet, Vector2 tiling, Color tint)
        {
            string dir = $"{RootFolder}/Textures/{textureSet}";
            var diff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{textureSet}_diff_1k.jpg");
            if (!diff) return;
            var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{textureSet}_nor_gl_1k.jpg");

            mat.SetTexture("_BaseMap", diff);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", 0f);
            if (nor)
            {
                mat.SetTexture("_BumpMap", nor);
                mat.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
        }

        // ---------------------------------------------------------------- preview

        /// <summary>
        /// Batch-mode helper: builds the room, then renders two preview images with the lights on
        /// (-previewDir &lt;folder&gt; on the command line). Used to check the room without a headset.
        /// </summary>
        public static void BuildAndPreview()
        {
            var prefab = Build();
            string dir = "Temp/RoomPreview";
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-previewDir") dir = args[i + 1];
            System.IO.Directory.CreateDirectory(dir);

            UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
            var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            room.GetComponent<RoomAtmosphere>().Apply();
            foreach (var ps in room.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(10f, true, true);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            var roomLights = System.Array.FindAll(room.GetComponentsInChildren<Light>(true), l => l.type != LightType.Spot);

            var camGo = new GameObject("PreviewCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 80f;
            cam.nearClipPlane = 0.02f;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;

            // Stand-in flashlight held a little below and right of the eyes, with shadows.
            var torchGo = new GameObject("PreviewFlashlight");
            torchGo.transform.SetParent(camGo.transform, false);
            torchGo.transform.localPosition = new Vector3(0.18f, -0.25f, 0.1f);
            torchGo.transform.localRotation = Quaternion.Euler(-4f, -6f, 0f);
            var torch = torchGo.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.range = 8f;
            torch.spotAngle = 48f;
            torch.innerSpotAngle = 18f;
            torch.intensity = 12f;
            torch.color = new Color(1f, 0.93f, 0.8f);
            torch.shadows = LightShadows.Soft;

            (Vector3 pos, Vector3 rot, string name)[] views =
            {
                (new Vector3(0f, 1.6f, -0.9f), new Vector3(12f, 0f, 0f), "front"),
                (new Vector3(0.3f, 1.6f, 1.0f), new Vector3(12f, 200f, 0f), "back"),
                (new Vector3(-0.2f, 1.5f, -0.6f), new Vector3(18f, 60f, 0f), "right"),
                (new Vector3(0.3f, 1.5f, -0.4f), new Vector3(8f, -55f, 0f), "left"),
            };

            // Power off: the real start of the game, only the flashlight.
            foreach (var l in roomLights) l.enabled = false;
            torch.enabled = true;
            RenderSettings.ambientLight = new Color(0.03f, 0.03f, 0.04f);
            foreach (var v in views) Shot(cam, v.pos, v.rot, $"{dir}/dark_{v.name}.png");

            // Power on: dim, flickering bulb.
            foreach (var l in roomLights) { l.enabled = true; l.intensity = 1.2f; }
            torch.enabled = false;
            RenderSettings.ambientLight = new Color(0.08f, 0.075f, 0.07f);
            Shot(cam, views[0].pos, views[0].rot, $"{dir}/lit_front.png");
            Shot(cam, views[1].pos, views[1].rot, $"{dir}/lit_back.png");
            Debug.Log($"[RoomBuilder] Preview images saved to {dir}");
        }

        /// <summary>
        /// Batch-mode helper: rebuilds the room, bakes lighting (bounce light, ambient occlusion,
        /// moonlight shadows) into the Environment Test scene, then renders previews from it.
        /// Member A repeats the bake in VRMainScene with the same settings asset.
        /// </summary>
        public static void BakeTestSceneAndPreview()
        {
            // Re-import the models so they get lightmap UVs.
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { $"{RootFolder}/Models" }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);

            Build();
            EnvironmentTestScene.Open();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();

            string settingsPath = $"{RootFolder}/Settings/Room_Lighting.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(settingsPath);
            if (settings == null)
            {
                settings = new LightingSettings
                {
                    bakedGI = true,
                    realtimeGI = false,
                    lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                    lightmapResolution = 14f,   // texels per metre: small room, keeps lightmaps tiny for Quest
                    lightmapPadding = 2,
                    lightmapMaxSize = 1024,
                    directSampleCount = 32,
                    indirectSampleCount = 256,
                    maxBounces = 2,
                    ao = true,
                    aoMaxDistance = 0.6f,
                    mixedBakeMode = MixedLightingMode.IndirectOnly,
                    lightmapCompression = LightmapCompression.NormalQuality,
                };
                AssetDatabase.CreateAsset(settings, settingsPath);
            }
            UnityEditor.Lightmapping.lightingSettings = settings;

            // Moonlight is fully baked here: its streaks cost nothing at runtime.
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.name == "MoonLight") l.lightmapBakeType = LightmapBakeType.Baked;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.03f, 0.03f, 0.04f);
            Object.FindAnyObjectByType<RoomAtmosphere>()?.Apply();

            var timer = System.Diagnostics.Stopwatch.StartNew();
            bool ok = UnityEditor.Lightmapping.Bake();
            Debug.Log($"[RoomBuilder] Bake {(ok ? "finished" : "FAILED")} in {timer.Elapsed.TotalSeconds:0}s");
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);

            // Previews from the baked scene.
            string dir = "Temp/RoomPreview";
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-previewDir") dir = args[i + 1];
            System.IO.Directory.CreateDirectory(dir);

            var cam = Camera.main;
            var torch = cam.GetComponentInChildren<Light>();
            var roomLights = System.Array.FindAll(Object.FindObjectsByType<Light>(FindObjectsSortMode.None),
                l => l.name == "CeilingLight");
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(10f, true, true);

            (Vector3 pos, Vector3 rot, string name)[] views =
            {
                (new Vector3(0f, 1.6f, -0.9f), new Vector3(12f, 0f, 0f), "front"),
                (new Vector3(0.3f, 1.6f, 1.0f), new Vector3(12f, 200f, 0f), "back"),
                (new Vector3(-0.2f, 1.5f, -0.6f), new Vector3(18f, 60f, 0f), "right"),
                (new Vector3(0.3f, 1.5f, -0.4f), new Vector3(8f, -55f, 0f), "left"),
            };
            foreach (var l in roomLights) l.enabled = false;
            torch.enabled = true;
            foreach (var v in views) Shot(cam, v.pos, v.rot, $"{dir}/baked_dark_{v.name}.png");

            foreach (var l in roomLights) { l.enabled = true; l.intensity = 1.2f; }
            torch.enabled = false;
            foreach (var v in views) Shot(cam, v.pos, v.rot, $"{dir}/baked_lit_{v.name}.png");
            Debug.Log($"[RoomBuilder] Baked preview images saved to {dir}");
        }

        static void Shot(Camera cam, Vector3 pos, Vector3 euler, string file)
        {
            cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, request))
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
            else
            {
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
            }

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}

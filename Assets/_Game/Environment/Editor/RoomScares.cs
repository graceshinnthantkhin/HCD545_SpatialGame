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
            AddChairGhost(room);
            AddHauntedTV(room);
            AddPoltergeistCan(room);
            AddFootprints(room);
            AddMusicBox(room);
            AddHauntingDirector(room);
            RedesignSound(room);
        }

        // ------------------------------------------------------------ recorded sound (CC0)

        const string AudioFolder = Folder + "/Audio";

        static AudioClip[] Clips(string sub, string contains = null)
        {
            var list = new List<AudioClip>();
            string dir = $"{AudioFolder}/{sub}";
            if (!AssetDatabase.IsValidFolder(dir)) return list.ToArray();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { dir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (contains != null && !Path.GetFileName(p).Contains(contains)) continue;
                list.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(p));
            }
            return list.ToArray();
        }

        static void SetClips(SerializedObject so, string prop, AudioClip[] clips)
        {
            var arr = so.FindProperty(prop);
            arr.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        }

        /// <summary>
        /// Mostly silence with real recorded sounds breaking it: the constant drone and radio hiss are
        /// turned almost off, knocks/creaks/footsteps are real recordings, footsteps walk down the
        /// corridor toward the player, creaks cross the ceiling, and every grabbable object gets
        /// realistic pick-up and drop sounds.
        /// </summary>
        static void RedesignSound(Transform room)
        {
            if (!AssetDatabase.IsValidFolder(AudioFolder)) return;

            // Quiet: a faint room tone instead of a drone, the radio silent until the music box.
            Emitter(room, "Ambient", so => so.FindProperty("volume").floatValue = 0.12f);
            Emitter(room, "RadioAudio", so => so.FindProperty("playMode").enumValueIndex = (int)SpatialAudioEmitter.PlayMode.Manual);
            RemoveFallback(room, "RadioAudio");
            Emitter(room, "Whisper_Behind", so =>
            {
                so.FindProperty("volume").floatValue = 0.3f;
                so.FindProperty("intervalRange").vector2Value = new Vector2(40f, 90f);
            });
            Emitter(room, "Footsteps_Above", so => so.FindProperty("playMode").enumValueIndex = (int)SpatialAudioEmitter.PlayMode.Manual);
            RemoveFallback(room, "Footsteps_Above");

            // Real knocks (3 in a row) and a real creaking door.
            Emitter(room, "DoorKnock", so =>
            {
                SetClips(so, "clips", Clips("Knock"));
                so.FindProperty("repeat").intValue = 3;
            });
            RemoveFallback(room, "DoorKnock");
            Emitter(room, "DoorCreak", so => SetClips(so, "clips", Clips("Creak", "creaky_door")));
            RemoveFallback(room, "DoorCreak");

            var chair = Find(room, "RockingChair")?.GetComponent<AudioSource>();
            var chairCreaks = Clips("Creak", "creak2");
            if (chair && chairCreaks.Length > 0) chair.clip = chairCreaks[0];
            var can = Find(room, "RustedCan")?.GetComponent<AudioSource>();
            var falls = Clips("Foley", "metal_falling");
            if (can && falls.Length > 0) can.clip = falls[0];
            var buzz = Find(room, "CeilingLight")?.GetComponent<AudioSource>();
            if (buzz) buzz.volume = 0.3f;

            // Recorded stingers for the creature, and a spot at the far end of the corridor.
            var figure = Find(room, "ShadowFigure")?.GetComponent<ShadowFigure>();
            if (figure)
            {
                var so = new SerializedObject(figure);
                SetClips(so, "stingers", Clips("Stingers"));
                var spots = so.FindProperty("spots");
                foreach (var p in new[] { new Vector3(6.6f, 0f, -0.95f), new Vector3(2.0f, 0f, -0.95f) })
                {
                    var t = new GameObject("CorridorSpot").transform;
                    t.SetParent(Find(room, "ShadowFigureSpots") ?? room, false);
                    t.localPosition = p;
                    spots.arraySize++;
                    spots.GetArrayElementAtIndex(spots.arraySize - 1).objectReferenceValue = t;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Footsteps that walk down the corridor toward the room, then stop.
            var marks = Find(room, "CorridorMarks");
            MovingSoundPath steps = null;
            if (marks)
            {
                var go = new GameObject("CorridorFootsteps");
                go.transform.SetParent(room, false);
                go.AddComponent<AudioSource>();
                steps = go.AddComponent<MovingSoundPath>();
                var so = new SerializedObject(steps);
                var path = so.FindProperty("path");
                path.arraySize = marks.childCount;
                for (int i = 0; i < marks.childCount; i++) path.GetArrayElementAtIndex(i).objectReferenceValue = marks.GetChild(i);
                SetClips(so, "clips", Clips("Footsteps"));
                so.FindProperty("volume").vector2Value = new Vector2(0.35f, 1f);
                so.FindProperty("auto").boolValue = true;
                so.FindProperty("firstDelay").floatValue = 60f;
                so.FindProperty("interval").vector2Value = new Vector2(90f, 150f);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Creaks that cross the ceiling above the player, as if someone walks upstairs.
            {
                var creakRoot = new GameObject("CeilingCreakPath").transform;
                creakRoot.SetParent(room, false);
                var pts = new List<Transform>();
                foreach (var p in new[] { new Vector3(-1.2f, 2.8f, -1.1f), new Vector3(-0.4f, 2.8f, -0.4f), new Vector3(0.3f, 2.8f, 0.2f), new Vector3(1.0f, 2.8f, 0.9f) })
                {
                    var t = new GameObject("P").transform;
                    t.SetParent(creakRoot, false);
                    t.localPosition = p;
                    pts.Add(t);
                }
                var go = new GameObject("CeilingCreaks");
                go.transform.SetParent(room, false);
                go.AddComponent<AudioSource>();
                var creaks = go.AddComponent<MovingSoundPath>();
                var so = new SerializedObject(creaks);
                var path = so.FindProperty("path");
                path.arraySize = pts.Count;
                for (int i = 0; i < pts.Count; i++) path.GetArrayElementAtIndex(i).objectReferenceValue = pts[i];
                SetClips(so, "clips", Clips("Creak", "wood_"));
                so.FindProperty("stepInterval").vector2Value = new Vector2(0.9f, 1.4f);
                so.FindProperty("volume").vector2Value = new Vector2(0.5f, 0.8f);
                so.FindProperty("auto").boolValue = true;
                so.FindProperty("firstDelay").floatValue = 30f;
                so.FindProperty("interval").vector2Value = new Vector2(50f, 100f);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // The haunting uses the corridor footsteps and real slams on the door.
            var director = room.GetComponent<HauntingDirector>();
            if (director)
            {
                var so = new SerializedObject(director);
                so.FindProperty("corridorSteps").objectReferenceValue = steps;
                SetClips(so, "bangClips", Clips("Bang"));
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Realistic pick-up and drop sounds on every grabbable object.
            var foley = room.gameObject.AddComponent<InteractionFoley>();
            {
                var so = new SerializedObject(foley);
                var metalPick = new List<AudioClip>(Clips("Foley", "metalClick"));
                metalPick.AddRange(Clips("Foley", "keys_"));
                SetClips(so, "metalPickup", metalPick.ToArray());
                var cloth = new List<AudioClip>(Clips("Foley", "cloth"));
                cloth.AddRange(Clips("Foley", "handleSmallLeather"));
                SetClips(so, "clothPickup", cloth.ToArray());
                SetClips(so, "woodPickup", Clips("Foley", "wood_misc"));
                SetClips(so, "metalHit", Clips("Foley", "metal_hit"));
                SetClips(so, "woodHit", Clips("Foley", "wood_hit"));
                var latch = Clips("Foley", "metalLatch");
                if (latch.Length > 0) so.FindProperty("fuseLatch").objectReferenceValue = latch[0];
                var slam = Clips("Foley", "metal_slam");
                if (slam.Length > 0) so.FindProperty("breakerSlam").objectReferenceValue = slam[0];
                so.FindProperty("lighting").objectReferenceValue = room.GetComponent<RoomLightingController>();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void Emitter(Transform room, string name, System.Action<SerializedObject> edit)
        {
            var e = Find(room, name)?.GetComponent<SpatialAudioEmitter>();
            if (!e) return;
            var so = new SerializedObject(e);
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void RemoveFallback(Transform room, string name)
        {
            var f = Find(room, name)?.GetComponent<ProceduralAudioFallback>();
            if (f) Object.DestroyImmediate(f);
        }

        /// <summary>Escalating haunting (gets worse with every fuse) and the Normal/Extreme switch.</summary>
        static void AddHauntingDirector(Transform room)
        {
            room.gameObject.AddComponent<ScareLevelSwitch>();
            var director = room.gameObject.AddComponent<HauntingDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("figure").objectReferenceValue = Find(room, "ShadowFigure")?.GetComponent<ShadowFigure>();
            so.FindProperty("candle").objectReferenceValue = Find(room, "CandleFlame")?.GetComponent<CandleFlicker>();
            so.FindProperty("lighting").objectReferenceValue = room.GetComponent<RoomLightingController>();
            so.FindProperty("tv").objectReferenceValue = Find(room, "OldTV")?.GetComponent<HauntedTV>();
            so.FindProperty("knock").objectReferenceValue = Find(room, "DoorKnock")?.GetComponent<SpatialAudioEmitter>();
            so.FindProperty("door").objectReferenceValue = Find(room, "Door");
            so.ApplyModifiedPropertiesWithoutUndo();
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
            var eyeShader = Shader.Find("LightsOut/GlowEyes");
            if (eyeShader && eyes.shader != eyeShader)
            {
                eyes.shader = eyeShader;
                eyes.SetColor("_Color", new Color(1f, 0.06f, 0.03f));
                EditorUtility.SetDirty(eyes);
            }

            var figure = new GameObject("ShadowFigure").transform;
            figure.SetParent(room, false);

            // A real creature body (CC0 "3D Horror Game Monster"), pitch black with glowing eyes.
            var head = MonsterBody(figure, black, 1.95f);
            if (head)
            {
                Vector3 eyeBase = head.position + figure.forward * 0.06f + Vector3.up * 0.05f;
                var eyeL = Part(figure, PrimitiveType.Sphere, "Eye_L", Vector3.zero, Vector3.one * 0.026f, eyes);
                var eyeR = Part(figure, PrimitiveType.Sphere, "Eye_R", Vector3.zero, Vector3.one * 0.026f, eyes);
                eyeL.transform.position = eyeBase - figure.right * 0.04f;
                eyeR.transform.position = eyeBase + figure.right * 0.04f;
                Debug.Log($"[RoomScares] head bone {head.name} at {head.position}, eyes at {eyeBase}, figure top {WorldBounds(figure.gameObject).max.y:0.00}");
                eyeL.transform.SetParent(head, true); // eyes follow the head as it breathes
                eyeR.transform.SetParent(head, true);
            }
            else
            {
                // Fallback if the model is missing: simple silhouette.
                Part(figure, PrimitiveType.Capsule, "Body", new Vector3(0, 0.82f, 0), new Vector3(0.36f, 0.82f, 0.22f), black);
                Part(figure, PrimitiveType.Sphere, "Head", new Vector3(0, 1.72f, 0), new Vector3(0.2f, 0.25f, 0.21f), black);
                Part(figure, PrimitiveType.Sphere, "Eye_L", new Vector3(-0.045f, 1.75f, 0.098f), Vector3.one * 0.018f, eyes);
                Part(figure, PrimitiveType.Sphere, "Eye_R", new Vector3(0.045f, 1.75f, 0.098f), Vector3.one * 0.018f, eyes);
            }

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

        // ------------------------------------------------------------ ghost in the chair

        static void AddChairGhost(Transform room)
        {
            var chair = Find(room, "RockingChair");
            if (!chair) return;
            var mat = TransparentUnlit("M_Ghost", new Color(0.8f, 0.88f, 1f, 0.38f));
            var skin = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Models/HorrorMonster/textures/HorrorMonster_diff.png");
            if (skin && mat.GetTexture("_BaseMap") != skin)
            {
                mat.SetTexture("_BaseMap", skin); // faint veins and skin detail through the glow
                EditorUtility.SetDirty(mat);
            }

            // A pale, see-through creature standing right behind the chair, rocking it.
            var g = new GameObject("GhostBehindChair").transform;
            g.SetParent(chair.parent, false);
            g.rotation = chair.rotation;                      // faces the same way as the chair (toward the room)
            g.position = chair.position - chair.forward * 0.38f;
            MonsterBody(g, mat, 1.9f);

            var ghost = g.gameObject.AddComponent<GhostSitter>();
            var so = new SerializedObject(ghost);
            so.FindProperty("chair").objectReferenceValue = chair.GetComponent<HauntedRockingChair>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        const string MonsterPath = Folder + "/Models/HorrorMonster/HorrorMonster_Idle.fbx";

        /// <summary>
        /// Adds the CC0 horror creature under <paramref name="parent"/>, scaled to <paramref name="height"/>,
        /// standing on the parent's origin and facing its +Z, with its idle animation looping.
        /// Returns the head bone (for the eyes), or null if the model is not in the project.
        /// </summary>
        static Transform MonsterBody(Transform parent, Material mat, float height)
        {
            // Make sure the creature was imported with its (legacy) idle animation.
            if (AssetImporter.GetAtPath(MonsterPath) is ModelImporter mi &&
                (mi.animationType != ModelImporterAnimationType.Legacy || !mi.importAnimation))
            {
                mi.importAnimation = true;
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.SaveAndReimport();
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MonsterPath);
            if (!model) return null;

            var body = (GameObject)PrefabUtility.InstantiatePrefab(model);
            body.name = "Creature";
            body.transform.SetParent(parent, false);

            // Idle animation: loop it, and pose the prefab mid-idle so it never shows a T-pose.
            AnimationClip idle = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(MonsterPath))
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) { idle = c; break; }
            if (idle)
            {
                idle.SampleAnimation(body, idle.length * 0.5f);
                var anim = body.GetComponent<Animation>();
                if (!anim) anim = body.AddComponent<Animation>();
                anim.clip = idle;
                anim.AddClip(idle, idle.name);
                anim.wrapMode = WrapMode.Loop;
                anim.playAutomatically = true;
                anim.cullingType = AnimationCullingType.BasedOnRenderers;
            }

            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            }

            // Scale to the wanted height and stand it on the floor at the parent's origin.
            var bounds = WorldBounds(body);
            float scale = height / Mathf.Max(bounds.size.y, 0.01f);
            body.transform.localScale *= scale;
            bounds = WorldBounds(body);
            body.transform.position += parent.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            // Head = the highest joint of the skeleton (or its parent if that is a leaf "top of head" joint).
            Transform head = null;
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin && skin.bones != null)
                foreach (var b in skin.bones)
                    if (b && (!head || b.position.y > head.position.y)) head = b;
            if (head && head.childCount == 0 && head.parent) head = head.parent;
            if (head) Debug.Log($"[RoomScares] creature head joint: {head.name} at {head.position.y:0.00} m");
            return head ? head : body.transform;
        }

        /// <summary>
        /// Finds a point on the front of the creature's face at eye height, from its posed mesh,
        /// so the glowing eyes sit on the surface instead of inside the head.
        /// </summary>
        static Vector3? FaceEyeCentre(Transform figure)
        {
            var smr = figure.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!smr) return null;
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var verts = baked.vertices;
            Object.DestroyImmediate(baked);
            if (verts.Length == 0) return null;

            float top = float.MinValue;
            var world = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                world[i] = smr.transform.position + smr.transform.rotation * verts[i];
                top = Mathf.Max(top, world[i].y);
            }
            float eyeY = top - 0.11f;
            float front = float.MinValue, sumX = 0f; int n = 0;
            Vector3 fwd = figure.forward;
            foreach (var p in world)
            {
                if (Mathf.Abs(p.y - eyeY) > 0.035f) continue;
                if (Mathf.Abs(Vector3.Dot(p - figure.position, figure.right)) > 0.12f) continue; // head only, not hands
                front = Mathf.Max(front, Vector3.Dot(p - figure.position, fwd));
                sumX += Vector3.Dot(p - figure.position, figure.right); n++;
            }
            if (n == 0) return null;
            return figure.position + fwd * (front + 0.004f) + figure.right * (sumX / n) + Vector3.up * eyeY - Vector3.up * figure.position.y;
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static Material TransparentUnlit(string name, Color color)
        {
            string path = $"{Folder}/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            mat.SetColor("_BaseColor", color);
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

        // ------------------------------------------------------------ TV

        static void AddHauntedTV(Transform room)
        {
            var tv = Find(room, "OldTV");
            if (!tv) return;

            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "StaticScreen";
            screen.transform.SetParent(tv, false);
            screen.transform.localPosition = new Vector3(0f, 0.26f, 0.236f);
            screen.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            screen.transform.localScale = new Vector3(0.42f, 0.31f, 1f);
            Object.DestroyImmediate(screen.GetComponent<Collider>());
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/Materials/M_TVStatic.mat");
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_TVStatic" };
                mat.SetTexture("_BaseMap", NoiseTexture());
                mat.SetColor("_BaseColor", new Color(0.75f, 0.85f, 1f));
                AssetDatabase.CreateAsset(mat, $"{Folder}/Materials/M_TVStatic.mat");
            }
            var sr = screen.GetComponent<Renderer>();
            sr.sharedMaterial = mat;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var glowGo = new GameObject("TVGlow");
            glowGo.transform.SetParent(tv, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.28f, 0.5f);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.6f, 0.75f, 1f);
            glow.range = 1.8f;
            glow.intensity = 0.8f;
            glow.shadows = LightShadows.None;
            glow.lightmapBakeType = LightmapBakeType.Realtime;

            var hiss = tv.gameObject.AddComponent<AudioSource>();
            hiss.playOnAwake = false;
            hiss.loop = true;
            hiss.spatialBlend = 1f;
            hiss.minDistance = 0.4f;
            hiss.maxDistance = 6f;
            hiss.volume = 0.7f;
            hiss.dopplerLevel = 0f;
            Fallback(tv, ProceduralHorrorAudio.Kind.RadioStatic);

            var haunted = tv.gameObject.AddComponent<HauntedTV>();
            var so = new SerializedObject(haunted);
            so.FindProperty("screen").objectReferenceValue = sr;
            so.FindProperty("glow").objectReferenceValue = glow;
            so.FindProperty("hiss").objectReferenceValue = hiss;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Texture2D NoiseTexture()
        {
            string dir = $"{Folder}/Textures/Generated";
            string path = $"{dir}/TVNoise.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            RoomBuilder.EnsureFolder(dir);
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var rng = new System.Random(3);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float v = (float)rng.NextDouble();
                float scan = (y % 3 == 0) ? 0.7f : 1f;
                tex.SetPixel(x, y, new Color(v * scan, v * scan, v * scan, 1f));
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------ rolling can

        static void AddPoltergeistCan(Transform room)
        {
            var can = Find(room, "RustedCan");
            if (!can) return;
            var rb = can.gameObject.AddComponent<Rigidbody>();
            rb.mass = 0.3f;
            rb.linearDamping = 0.4f;
            rb.angularDamping = 0.3f;
            var clatter = can.gameObject.AddComponent<AudioSource>();
            clatter.playOnAwake = false;
            clatter.spatialBlend = 1f;
            clatter.minDistance = 0.4f;
            clatter.maxDistance = 7f;
            clatter.dopplerLevel = 0f;
            Fallback(can, ProceduralHorrorAudio.Kind.Clatter);
            var p = can.gameObject.AddComponent<Poltergeist>();
            var so = new SerializedObject(p);
            so.FindProperty("clatter").objectReferenceValue = clatter;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------ footprints

        /// <summary>Bloody bare footprints from the door to the rocking chair, visible only in the beam.</summary>
        static void AddFootprints(Transform room)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/Materials/M_Footprint.mat");
            if (!mat)
            {
                mat = new Material(HandprintMaterial()) { name = "M_Footprint" };
                mat.SetTexture("_BaseMap", FootprintTexture());
                AssetDatabase.CreateAsset(mat, $"{Folder}/Materials/M_Footprint.mat");
            }
            var group = new GameObject("Footprints").transform;
            group.SetParent(room, false);
            group.gameObject.AddComponent<FlashlightReveal>();

            Vector3[] path =
            {
                new Vector3(0.1f, 0, 1.3f), new Vector3(-0.3f, 0, 1.0f), new Vector3(-0.45f, 0, 0.35f),
                new Vector3(-0.55f, 0, -0.25f), new Vector3(-0.8f, 0, -0.75f),
            };
            bool left = true;
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector3 a = path[i], b = path[i + 1];
                Vector3 dir = (b - a).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                for (float d = 0f; d < Vector3.Distance(a, b); d += 0.3f)
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    q.name = left ? "Foot_L" : "Foot_R";
                    q.transform.SetParent(group, false);
                    q.transform.localPosition = a + dir * d + side * (left ? -0.07f : 0.07f) + Vector3.up * 0.003f;
                    q.transform.localRotation = Quaternion.Euler(90f, yaw, 0);
                    q.transform.localScale = new Vector3(left ? -0.11f : 0.11f, 0.26f, 1f);
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    var r = q.GetComponent<Renderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    left = !left;
                }
            }
        }

        static Texture2D FootprintTexture()
        {
            string dir = $"{Folder}/Textures/Generated";
            string path = $"{dir}/Footprint.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            RoomBuilder.EnsureFolder(dir);
            const int w = 64, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var segs = new (Vector2 a, Vector2 b, float r)[]
            {
                (new Vector2(32, 18), new Vector2(30, 40), 11f),  // heel
                (new Vector2(30, 40), new Vector2(36, 78), 12f),  // arch and ball
                (new Vector2(20, 100), new Vector2(20, 100), 6f), // toes
                (new Vector2(30, 104), new Vector2(30, 104), 5f),
                (new Vector2(39, 103), new Vector2(39, 103), 4.5f),
                (new Vector2(46, 99), new Vector2(46, 99), 4f),
                (new Vector2(51, 92), new Vector2(51, 92), 3.5f),
            };
            var rng = new System.Random(11);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x, y);
                float best = float.MaxValue;
                foreach (var s in segs) best = Mathf.Min(best, DistToSegment(p, s.a, s.b) - s.r);
                float a = Mathf.Clamp01(1f - best / 2.5f) * (0.7f + 0.3f * (float)rng.NextDouble());
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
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

        // ------------------------------------------------------------ music box

        /// <summary>Touch the cassette player: the static stops and an old lullaby plays.</summary>
        static void AddMusicBox(Transform room)
        {
            var player = Find(room, "CassettePlayer");
            var radio = Find(room, "RadioAudio");
            if (!player) return;

            // Emission on so the hover/select highlight can glow.
            foreach (var r in player.GetComponentsInChildren<Renderer>())
                foreach (var m in r.sharedMaterials)
                    if (m && !m.IsKeywordEnabled("_EMISSION"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", Color.black);
                        EditorUtility.SetDirty(m);
                    }

            player.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
            player.gameObject.AddComponent<LightsOut.Interactions.InteractableFeedback>();

            var lullaby = player.gameObject.AddComponent<AudioSource>();
            lullaby.playOnAwake = false;
            lullaby.spatialBlend = 1f;
            lullaby.minDistance = 0.4f;
            lullaby.maxDistance = 6f;
            lullaby.volume = 0.8f;
            lullaby.dopplerLevel = 0f;
            Fallback(player, ProceduralHorrorAudio.Kind.MusicBox);

            var box = player.gameObject.AddComponent<MusicBoxPlayer>();
            var so = new SerializedObject(box);
            so.FindProperty("lullaby").objectReferenceValue = lullaby;
            if (radio) so.FindProperty("radio").objectReferenceValue = radio.GetComponent<AudioSource>();
            var whisper = Find(room, "Whisper_Behind");
            if (whisper) so.FindProperty("whisperAfter").objectReferenceValue = whisper.GetComponent<SpatialAudioEmitter>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}

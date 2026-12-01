using System.IO;
using System.Linq;
using LightsOut.Environment;
using LightsOut.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LightsOut.Interactions.Editor
{
    /// <summary>
    /// Member A's reproducible prefab builder, full VRMainScene assembler, and Quest 3 APK build tool.
    ///
    /// Menus:
    /// - Lights Out/Build Member A Prefabs
    /// - Lights Out/Assemble VRMainScene (Full Game)
    /// - Lights Out/Build Quest 3 APK
    /// </summary>
    public static class InteractionsBuilder
    {
        public const string RootFolder = "Assets/_Game/Interactions";
        private const string MaterialFolder = RootFolder + "/Materials";
        private const string PrefabFolder = RootFolder + "/Prefabs";

        private const string FlashlightPrefabPath = PrefabFolder + "/Flashlight.prefab";
        private const string FusePrefabPath = PrefabFolder + "/Fuse.prefab";
        private const string DrawerPrefabPath = PrefabFolder + "/SlidingDrawer.prefab";
        private const string FuseBoxPrefabPath = PrefabFolder + "/FuseBox.prefab";
        private const string BreakerPrefabPath = PrefabFolder + "/BreakerLever.prefab";
        private const string KeypadPrefabPath = PrefabFolder + "/DoorKeypad.prefab";
        private const string WinPanelPrefabPath = PrefabFolder + "/WinPanel.prefab";

        private const string RoomPrefabPath = "Assets/_Game/Environment/Prefabs/Room_Blockout.prefab";
        private const string GameUIPrefabPath = "Assets/_Game/UI/Prefabs/GameUI.prefab";
        private const string HandsRigPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/Hands Interaction Demo/Prefabs/XR Origin Hands (XR Rig).prefab";
        private const string StarterRigPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        private const string SimulatorPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/XR Interaction Simulator/XR Interaction Simulator.prefab";
        private const string MainScenePath = "Assets/Scenes/VRMainScene.unity";

        [MenuItem("Lights Out/Build Member A Prefabs", priority = 30)]
        public static void BuildAllPrefabs()
        {
            EnsureFolder(MaterialFolder);
            EnsureFolder(PrefabFolder);

            BuildFlashlightPrefab();
            BuildFusePrefab();
            BuildSlidingDrawerPrefab();
            BuildFuseBoxPrefab();
            BuildBreakerLeverPrefab();
            BuildDoorKeypadPrefab();
            BuildWinPanelPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[InteractionsBuilder] Built all 7 Member A prefabs under " + PrefabFolder);
        }

        [MenuItem("Lights Out/Assemble VRMainScene (Full Game)", priority = 31)]
        public static void BuildAllAndAssembleScene()
        {
            BuildAllPrefabs();
            AssembleVRMainScene();
        }

        public static void ConfigureQuest3AndBuildAll()
        {
            HCD545.Editor.MetaQuest3Setup.ConfigureProject();
            BuildAllAndAssembleScene();
        }

        [MenuItem("Lights Out/Build Quest 3 APK", priority = 35)]
        public static void BuildQuest3Apk()
        {
            if (!File.Exists(MainScenePath))
                BuildAllAndAssembleScene();

            Directory.CreateDirectory("Builds");
            string apkPath = "Builds/LightsOut_Quest3.apk";

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[InteractionsBuilder] Quest 3 APK build succeeded: {apkPath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
            }
            else
            {
                Debug.LogError($"[InteractionsBuilder] Quest 3 APK build failed: {report.summary.result}");
            }
        }

        // ------------------------------------------------------------------ Prefabs

        private static void BuildFlashlightPrefab()
        {
            var bodyMat = GetOrCreateMat("M_Flashlight_Body", new Color(0.14f, 0.15f, 0.17f), 0.55f, 0.45f);
            var metalMat = GetOrCreateMat("M_Metal_Steel", new Color(0.45f, 0.48f, 0.52f), 0.85f, 0.65f);
            var lensMat = GetOrCreateMat("M_Flashlight_Lens", new Color(0.95f, 0.92f, 0.82f), 0.0f, 0.9f, emissive: true);
            var ledMat = GetOrCreateMat("M_LED_Indicator", new Color(0.1f, 0.1f, 0.1f), 0.1f, 0.6f, emissive: true);

            var root = new GameObject("Flashlight");
            try
            {
                // Grip body aligned along local +Z so pointing forward shines the beam naturally
                var grip = CreatePart(root.transform, "Grip", PrimitiveType.Cylinder,
                    new Vector3(0f, 0f, -0.02f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.036f, 0.095f, 0.036f), bodyMat, keepCollider: false);
                var collar = CreatePart(root.transform, "Bezel", PrimitiveType.Cylinder,
                    new Vector3(0f, 0f, 0.09f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.056f, 0.024f, 0.056f), metalMat, keepCollider: false);
                var tailCap = CreatePart(root.transform, "TailCap", PrimitiveType.Cylinder,
                    new Vector3(0f, 0f, -0.118f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.038f, 0.01f, 0.038f), metalMat, keepCollider: false);
                var lens = CreatePart(root.transform, "Lens", PrimitiveType.Cylinder,
                    new Vector3(0f, 0f, 0.112f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.048f, 0.003f, 0.048f), lensMat, keepCollider: false);

                // 4 battery charge indicator LED bars along top of grip
                var leds = new Renderer[4];
                for (int i = 0; i < 4; i++)
                {
                    float z = -0.07f + i * 0.028f;
                    var ledGo = CreatePart(root.transform, $"LED_Battery_{i}", PrimitiveType.Cube,
                        new Vector3(0f, 0.02f, z), Quaternion.identity, new Vector3(0.012f, 0.004f, 0.018f), ledMat, keepCollider: false);
                    leds[i] = ledGo.GetComponent<Renderer>();
                }

                // Single clean CapsuleCollider for reliable hand + controller grab
                var col = root.AddComponent<CapsuleCollider>();
                col.direction = 2; // Z axis
                col.radius = 0.032f;
                col.height = 0.25f;
                col.center = new Vector3(0f, 0f, 0f);

                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 0.35f;
                rb.linearDamping = 0.5f;
                rb.angularDamping = 1.0f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                // Attach point sits cleanly in the palm pointing forward (+Z)
                var attach = new GameObject("AttachPoint").transform;
                attach.SetParent(root.transform, false);
                attach.localPosition = new Vector3(0f, 0f, -0.02f);
                attach.localRotation = Quaternion.identity;

                var grab = root.AddComponent<XRGrabInteractable>();
                grab.attachTransform = attach;
                grab.useDynamicAttach = false;
                grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
                grab.throwOnDetach = false; // TASK_SPLIT: no fast throws so hands & controllers match

                // Spot Light + Member B's FlashlightBeam
                var lightGo = new GameObject("SpotLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0f, 0.12f);
                lightGo.transform.localRotation = Quaternion.identity;

                var spot = lightGo.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.intensity = 12f;
                spot.range = 8f;
                spot.spotAngle = 48f;
                spot.innerSpotAngle = 18f;
                spot.color = new Color(1f, 0.94f, 0.82f);
                spot.shadows = LightShadows.Soft;
                spot.shadowStrength = 0.9f;
                spot.shadowBias = 0.02f;
                spot.shadowNormalBias = 0.2f;

                var beam = lightGo.AddComponent<FlashlightBeam>();

                var audioSrc = root.AddComponent<AudioSource>();
                audioSrc.spatialBlend = 1f;
                audioSrc.playOnAwake = false;
                audioSrc.minDistance = 0.2f;
                audioSrc.maxDistance = 4f;

                root.AddComponent<InteractableFeedback>();
                var flashlight = root.AddComponent<ShakeFlashlight>();

                var so = new SerializedObject(flashlight);
                so.FindProperty("spotLight").objectReferenceValue = spot;
                so.FindProperty("flashlightBeam").objectReferenceValue = beam;
                so.FindProperty("lensRenderer").objectReferenceValue = lens.GetComponent<Renderer>();
                SetObjectArray(so.FindProperty("batteryLedBars"), leds);
                so.FindProperty("audioSource").objectReferenceValue = audioSrc;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, FlashlightPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildFusePrefab()
        {
            var copperMat = GetOrCreateMat("M_Fuse_Copper", new Color(0.76f, 0.45f, 0.22f), 0.88f, 0.62f);
            var glassMat = GetOrCreateMat("M_Fuse_Core", new Color(0.95f, 0.72f, 0.28f), 0.1f, 0.85f, emissive: true);
            glassMat.SetColor("_EmissionColor", new Color(0.45f, 0.28f, 0.06f));

            var root = new GameObject("Fuse");
            try
            {
                // Cartridge fuse oriented along local Y (fits vertically into fuse box bays)
                CreatePart(root.transform, "GlassCore", PrimitiveType.Cylinder,
                    Vector3.zero, Quaternion.identity, new Vector3(0.032f, 0.036f, 0.032f), glassMat, keepCollider: false);
                CreatePart(root.transform, "CapTop", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.044f, 0f), Quaternion.identity, new Vector3(0.038f, 0.016f, 0.038f), copperMat, keepCollider: false);
                CreatePart(root.transform, "CapBottom", PrimitiveType.Cylinder,
                    new Vector3(0f, -0.044f, 0f), Quaternion.identity, new Vector3(0.038f, 0.016f, 0.038f), copperMat, keepCollider: false);

                // Generous collider for easy hand pinch & ray grab on high shelf
                var col = root.AddComponent<CapsuleCollider>();
                col.direction = 1; // Y axis
                col.radius = 0.028f;
                col.height = 0.135f;

                var rb = root.AddComponent<Rigidbody>();
                rb.mass = 0.15f;
                rb.linearDamping = 0.8f;
                rb.angularDamping = 1.2f;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                var grab = root.AddComponent<XRGrabInteractable>();
                grab.useDynamicAttach = true;
                grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
                grab.throwOnDetach = false;

                // 3D spatial electric hum (Member B's SpatialAudioEmitter + procedural fallback in FuseItem)
                var audioSrc = root.AddComponent<AudioSource>();
                audioSrc.playOnAwake = false;
                audioSrc.loop = true;
                audioSrc.spatialBlend = 1f;
                var emitter = root.AddComponent<SpatialAudioEmitter>();
                var emitterSo = new SerializedObject(emitter);
                emitterSo.FindProperty("playMode").enumValueIndex = (int)SpatialAudioEmitter.PlayMode.Loop;
                emitterSo.FindProperty("positional").boolValue = true;
                emitterSo.FindProperty("volume").floatValue = 0.42f;
                emitterSo.FindProperty("minDistance").floatValue = 0.25f;
                emitterSo.FindProperty("maxDistance").floatValue = 4.5f;
                emitterSo.ApplyModifiedPropertiesWithoutUndo();

                root.AddComponent<InteractableFeedback>();
                var fuse = root.AddComponent<FuseItem>();
                var fuseSo = new SerializedObject(fuse);
                fuseSo.FindProperty("humAudioSource").objectReferenceValue = audioSrc;
                fuseSo.FindProperty("spatialEmitter").objectReferenceValue = emitter;
                fuseSo.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, FusePrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildSlidingDrawerPrefab()
        {
            var woodMat = GetOrCreateMat("M_Drawer_Wood", new Color(0.28f, 0.19f, 0.12f), 0.05f, 0.25f);
            var brassMat = GetOrCreateMat("M_Drawer_Brass", new Color(0.68f, 0.54f, 0.24f), 0.85f, 0.58f);

            var root = new GameObject("SlidingDrawer");
            try
            {
                // Tray slides along local +Z (toward the player from DrawerAnchor)
                var tray = new GameObject("DrawerTray").transform;
                tray.SetParent(root.transform, false);

                // Open-top wooden drawer box recessed behind the front face (z <= 0)
                CreatePart(tray, "FrontPanel", PrimitiveType.Cube,
                    new Vector3(0f, 0f, 0.005f), Quaternion.identity, new Vector3(0.36f, 0.14f, 0.022f), woodMat, keepCollider: true);
                CreatePart(tray, "BottomPanel", PrimitiveType.Cube,
                    new Vector3(0f, -0.06f, -0.15f), Quaternion.identity, new Vector3(0.32f, 0.016f, 0.30f), woodMat, keepCollider: true);
                CreatePart(tray, "LeftWall", PrimitiveType.Cube,
                    new Vector3(-0.155f, -0.005f, -0.15f), Quaternion.identity, new Vector3(0.016f, 0.11f, 0.30f), woodMat, keepCollider: true);
                CreatePart(tray, "RightWall", PrimitiveType.Cube,
                    new Vector3(0.155f, -0.005f, -0.15f), Quaternion.identity, new Vector3(0.016f, 0.11f, 0.30f), woodMat, keepCollider: true);
                CreatePart(tray, "BackWall", PrimitiveType.Cube,
                    new Vector3(0f, -0.005f, -0.295f), Quaternion.identity, new Vector3(0.32f, 0.11f, 0.016f), woodMat, keepCollider: true);

                // Grabbable brass pull handle on the front (+Z)
                var handleRoot = new GameObject("DrawerHandle");
                handleRoot.transform.SetParent(tray, false);
                handleRoot.transform.localPosition = new Vector3(0f, 0f, 0.042f);

                CreatePart(handleRoot.transform, "Bar", PrimitiveType.Cube,
                    Vector3.zero, Quaternion.identity, new Vector3(0.14f, 0.018f, 0.018f), brassMat, keepCollider: false);
                CreatePart(handleRoot.transform, "PostL", PrimitiveType.Cube,
                    new Vector3(-0.06f, 0f, -0.015f), Quaternion.identity, new Vector3(0.016f, 0.016f, 0.03f), brassMat, keepCollider: false);
                CreatePart(handleRoot.transform, "PostR", PrimitiveType.Cube,
                    new Vector3(0.06f, 0f, -0.015f), Quaternion.identity, new Vector3(0.016f, 0.016f, 0.03f), brassMat, keepCollider: false);

                var handleCol = handleRoot.AddComponent<BoxCollider>();
                handleCol.size = new Vector3(0.18f, 0.065f, 0.065f);

                var handleInteractable = handleRoot.AddComponent<XRSimpleInteractable>();
                handleRoot.AddComponent<InteractableFeedback>();

                // Marker inside the drawer tray where Fuse_Drawer sits
                var fuseSlot = new GameObject("FuseSlot").transform;
                fuseSlot.SetParent(tray, false);
                fuseSlot.localPosition = new Vector3(0f, -0.02f, -0.12f);
                fuseSlot.localRotation = Quaternion.Euler(0f, 0f, 90f);

                var drawer = root.AddComponent<SlidingDrawer>();
                var so = new SerializedObject(drawer);
                so.FindProperty("drawerTray").objectReferenceValue = tray;
                so.FindProperty("handleInteractable").objectReferenceValue = handleInteractable;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, DrawerPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildFuseBoxPrefab()
        {
            var boxMat = GetOrCreateMat("M_FuseBox_Metal", new Color(0.16f, 0.17f, 0.19f), 0.7f, 0.4f);
            var bayMat = GetOrCreateMat("M_FuseBox_Bay", new Color(0.08f, 0.085f, 0.095f), 0.4f, 0.3f);
            var ledMat = GetOrCreateMat("M_LED_Indicator", new Color(0.1f, 0.1f, 0.1f), 0.1f, 0.6f, emissive: true);

            var root = new GameObject("FuseBox");
            try
            {
                // Front mounting plate aligned to FuseBoxAnchor (+Z faces player)
                CreatePart(root.transform, "FacePlate", PrimitiveType.Cube,
                    new Vector3(0f, 0f, -0.005f), Quaternion.identity, new Vector3(0.38f, 0.36f, 0.02f), boxMat, keepCollider: true);

                var sockets = new FuseSocketInteractor[3];
                var leds = new Renderer[3];

                for (int i = 0; i < 3; i++)
                {
                    float x = (i - 1) * 0.11f;

                    // Visual recessed bay
                    CreatePart(root.transform, $"Bay_{i + 1}", PrimitiveType.Cube,
                        new Vector3(x, -0.02f, 0.01f), Quaternion.identity, new Vector3(0.075f, 0.15f, 0.02f), bayMat, keepCollider: false);

                    // Top LED per slot
                    var ledGo = CreatePart(root.transform, $"LED_Slot_{i + 1}", PrimitiveType.Sphere,
                        new Vector3(x, 0.08f, 0.015f), Quaternion.identity, Vector3.one * 0.022f, ledMat, keepCollider: false);
                    leds[i] = ledGo.GetComponent<Renderer>();

                    // Socket interactor
                    var socketGo = new GameObject($"FuseSocket_{i + 1}");
                    socketGo.transform.SetParent(root.transform, false);
                    socketGo.transform.localPosition = new Vector3(x, -0.02f, 0.032f);

                    var trigger = socketGo.AddComponent<SphereCollider>();
                    trigger.isTrigger = true;
                    trigger.radius = 0.072f;

                    var attach = new GameObject("Attach").transform;
                    attach.SetParent(socketGo.transform, false);
                    attach.localPosition = Vector3.zero;
                    attach.localRotation = Quaternion.identity;

                    var socket = socketGo.AddComponent<FuseSocketInteractor>();
                    socket.attachTransform = attach;
                    socket.showInteractableHoverMeshes = true;
                    sockets[i] = socket;
                }

                // Status TMP readout at top of fuse box
                var label = CreateWorldText(root.transform, "StatusLabel", "FUSES 0/3",
                    new Vector3(0f, 0.135f, 0.012f), new Vector2(0.34f, 0.07f), 0.36f, new Color(1f, 0.8f, 0.45f));

                var controller = root.AddComponent<FuseBoxController>();
                var so = new SerializedObject(controller);
                SetObjectArray(so.FindProperty("sockets"), sockets);
                SetObjectArray(so.FindProperty("slotLeds"), leds);
                so.FindProperty("statusLabel").objectReferenceValue = label;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, FuseBoxPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildBreakerLeverPrefab()
        {
            var boxMat = GetOrCreateMat("M_FuseBox_Metal", new Color(0.16f, 0.17f, 0.19f), 0.7f, 0.4f);
            var steelMat = GetOrCreateMat("M_Metal_Steel", new Color(0.45f, 0.48f, 0.52f), 0.85f, 0.65f);
            var gripMat = GetOrCreateMat("M_Breaker_RedGrip", new Color(0.72f, 0.14f, 0.12f), 0.15f, 0.45f);
            var ledMat = GetOrCreateMat("M_LED_Indicator", new Color(0.1f, 0.1f, 0.1f), 0.1f, 0.6f, emissive: true);

            var root = new GameObject("BreakerLever");
            try
            {
                // Switch housing mounted at BreakerAnchor (+Z faces player)
                CreatePart(root.transform, "Housing", PrimitiveType.Cube,
                    new Vector3(0f, 0f, -0.01f), Quaternion.identity, new Vector3(0.26f, 0.22f, 0.05f), boxMat, keepCollider: true);

                var ledGo = CreatePart(root.transform, "LED_Power", PrimitiveType.Sphere,
                    new Vector3(0.095f, 0.075f, 0.02f), Quaternion.identity, Vector3.one * 0.022f, ledMat, keepCollider: false);

                var label = CreateWorldText(root.transform, "StatusLabel", "LOCKED\n0-2 FUSES",
                    new Vector3(-0.02f, 0.072f, 0.018f), new Vector2(0.19f, 0.065f), 0.24f, new Color(0.95f, 0.45f, 0.4f));

                // Rotating pivot for the heavy two-handed T-bar lever
                var pivot = new GameObject("LeverPivot").transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = new Vector3(0f, -0.02f, 0.015f);

                // Side arms extending toward +Z (toward the player)
                CreatePart(pivot, "ArmLeft", PrimitiveType.Cube,
                    new Vector3(-0.095f, 0f, 0.085f), Quaternion.identity, new Vector3(0.018f, 0.02f, 0.17f), steelMat, keepCollider: false);
                CreatePart(pivot, "ArmRight", PrimitiveType.Cube,
                    new Vector3(0.095f, 0f, 0.085f), Quaternion.identity, new Vector3(0.018f, 0.02f, 0.17f), steelMat, keepCollider: false);
                CreatePart(pivot, "CrossBar", PrimitiveType.Cylinder,
                    new Vector3(0f, 0f, 0.17f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.022f, 0.105f, 0.022f), steelMat, keepCollider: false);

                // Two distinct grabbable red insulated grips for TWO-HANDED pull
                var leftHandle = BuildBreakerGrip(pivot, "LeftHandle", new Vector3(-0.095f, 0f, 0.17f), gripMat);
                var rightHandle = BuildBreakerGrip(pivot, "RightHandle", new Vector3(0.095f, 0f, 0.17f), gripMat);

                var lever = root.AddComponent<BreakerLever>();
                var so = new SerializedObject(lever);
                so.FindProperty("leverPivot").objectReferenceValue = pivot;
                so.FindProperty("leftHandle").objectReferenceValue = leftHandle;
                so.FindProperty("rightHandle").objectReferenceValue = rightHandle;
                so.FindProperty("statusLed").objectReferenceValue = ledGo.GetComponent<Renderer>();
                so.FindProperty("statusLabel").objectReferenceValue = label;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, BreakerPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static XRSimpleInteractable BuildBreakerGrip(Transform parent, string name, Vector3 localPos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            CreatePart(go.transform, "GripMesh", PrimitiveType.Cylinder,
                Vector3.zero, Quaternion.Euler(0f, 0f, 90f), new Vector3(0.034f, 0.045f, 0.034f), mat, keepCollider: false);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.11f, 0.085f, 0.085f);

            var interactable = go.AddComponent<XRSimpleInteractable>();
            go.AddComponent<InteractableFeedback>();
            return interactable;
        }

        private static void BuildDoorKeypadPrefab()
        {
            var plateMat = GetOrCreateMat("M_Keypad_Housing", new Color(0.13f, 0.14f, 0.16f), 0.65f, 0.45f);
            var keyMat = GetOrCreateMat("M_Keypad_Key", new Color(0.24f, 0.26f, 0.30f), 0.3f, 0.5f);
            var okMat = GetOrCreateMat("M_Keypad_Ok", new Color(0.16f, 0.42f, 0.22f), 0.25f, 0.5f);
            var clrMat = GetOrCreateMat("M_Keypad_Clr", new Color(0.48f, 0.18f, 0.16f), 0.25f, 0.5f);
            var screenMat = GetOrCreateMat("M_Keypad_Screen", new Color(0.03f, 0.05f, 0.06f), 0.1f, 0.85f);
            var ledMat = GetOrCreateMat("M_LED_Indicator", new Color(0.1f, 0.1f, 0.1f), 0.1f, 0.6f, emissive: true);

            var root = new GameObject("DoorKeypad");
            try
            {
                // Housing mounted at KeypadAnchor (+Z faces player)
                CreatePart(root.transform, "Housing", PrimitiveType.Cube,
                    new Vector3(0f, 0f, -0.006f), Quaternion.identity, new Vector3(0.16f, 0.24f, 0.024f), plateMat, keepCollider: true);

                // Top OLED display
                CreatePart(root.transform, "DisplayBack", PrimitiveType.Cube,
                    new Vector3(0f, 0.084f, 0.008f), Quaternion.identity, new Vector3(0.132f, 0.042f, 0.004f), screenMat, keepCollider: false);
                var display = CreateWorldText(root.transform, "DisplayLabel", "NO POWER",
                    new Vector3(0f, 0.084f, 0.0115f), new Vector2(0.124f, 0.034f), 0.20f, new Color(0.75f, 0.25f, 0.25f));
                display.textWrappingMode = TextWrappingModes.NoWrap;
                display.enableAutoSizing = true;
                display.fontSizeMin = 0.06f;
                display.fontSizeMax = 0.20f;
                display.margin = Vector4.zero;

                var ledGo = CreatePart(root.transform, "LED_Status", PrimitiveType.Sphere,
                    new Vector3(0.062f, 0.108f, 0.012f), Quaternion.identity, Vector3.one * 0.014f, ledMat, keepCollider: false);

                var keypad = root.AddComponent<DoorKeypad>();

                // 3x4 grid of 25 mm x 25 mm physical poke buttons with 38 mm pitch (13 mm clear gap >= rubric spec!)
                string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "CLR", "0", "OK" };
                const float pitchX = 0.038f;
                const float pitchY = 0.038f;
                const float startY = 0.034f;

                for (int idx = 0; idx < keys.Length; idx++)
                {
                    int row = idx / 3;
                    int colIdx = idx % 3;
                    string keyVal = keys[idx];

                    float x = (colIdx - 1) * pitchX;
                    float y = startY - row * pitchY;

                    var btnRoot = new GameObject($"Key_{keyVal}");
                    btnRoot.transform.SetParent(root.transform, false);
                    btnRoot.transform.localPosition = new Vector3(x, y, 0.014f);

                    // Unscaled visual pivot so Cap and Label depress together without squishing the text
                    var visualPivot = new GameObject("ButtonVisual").transform;
                    visualPivot.SetParent(btnRoot.transform, false);

                    Material mat = keyVal == "OK" ? okMat : (keyVal == "CLR" ? clrMat : keyMat);
                    CreatePart(visualPivot, "Cap", PrimitiveType.Cube,
                        Vector3.zero, Quaternion.identity, new Vector3(0.025f, 0.025f, 0.014f), mat, keepCollider: false);

                    var keyLabel = CreateWorldText(visualPivot, "Label", keyVal,
                        new Vector3(0f, 0f, 0.0085f), new Vector2(0.023f, 0.023f),
                        keyVal.Length > 1 ? 0.085f : 0.16f, Color.white);
                    keyLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    keyLabel.enableAutoSizing = true;
                    keyLabel.fontSizeMin = 0.045f;
                    keyLabel.fontSizeMax = keyVal.Length > 1 ? 0.085f : 0.16f;
                    keyLabel.margin = Vector4.zero;

                    var boxCol = btnRoot.AddComponent<BoxCollider>();
                    boxCol.size = new Vector3(0.026f, 0.026f, 0.018f);

                    var simple = btnRoot.AddComponent<XRSimpleInteractable>();

                    // XRPokeFilter enables reliable finger poke inward along local -Z
                    var pokeFilter = btnRoot.AddComponent<XRPokeFilter>();
                    pokeFilter.pokeInteractable = simple;
                    pokeFilter.pokeCollider = boxCol;
                    var pokeSo = new SerializedObject(pokeFilter);
                    var cfg = pokeSo.FindProperty("m_PokeConfiguration");
                    if (cfg != null)
                    {
                        var constVal = cfg.FindPropertyRelative("m_ConstantValue");
                        if (constVal != null)
                        {
                            constVal.FindPropertyRelative("m_PokeDirection").enumValueIndex = (int)PokeAxis.NegativeZ;
                            constVal.FindPropertyRelative("m_InteractionDepthOffset").floatValue = 0.002f;
                            constVal.FindPropertyRelative("m_EnablePokeAngleThreshold").boolValue = true;
                            constVal.FindPropertyRelative("m_PokeAngleThreshold").floatValue = 50f;
                        }
                    }
                    pokeSo.ApplyModifiedPropertiesWithoutUndo();

                    btnRoot.AddComponent<InteractableFeedback>();
                    var btn = btnRoot.AddComponent<DoorKeypadButton>();
                    btn.Configure(keypad, keyVal, visualPivot);
                }

                var kpSo = new SerializedObject(keypad);
                kpSo.FindProperty("displayLabel").objectReferenceValue = display;
                kpSo.FindProperty("statusLed").objectReferenceValue = ledGo.GetComponent<Renderer>();
                kpSo.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, KeypadPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildWinPanelPrefab()
        {
            var root = new GameObject("WinPanel");
            try
            {
                var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
                canvasGo.transform.SetParent(root.transform, false);

                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                var rt = canvasGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(560f, 300f);
                rt.localScale = Vector3.one * 0.001f; // 1 unit = 1 mm (matches Member C's UI convention)

                // Dark background card
                var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
                bgGo.transform.SetParent(canvasGo.transform, false);
                var bgRt = bgGo.GetComponent<RectTransform>();
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = Vector2.zero;
                bgRt.offsetMax = Vector2.zero;
                bgGo.GetComponent<Image>().color = new Color(0.06f, 0.09f, 0.08f, 0.94f);

                // Title
                var titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
                titleGo.transform.SetParent(bgGo.transform, false);
                var titleRt = titleGo.GetComponent<RectTransform>();
                titleRt.anchoredPosition = new Vector2(0f, 88f);
                titleRt.sizeDelta = new Vector2(500f, 65f);
                var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
                titleTmp.text = "YOU ESCAPED!";
                titleTmp.fontSize = 44f;
                titleTmp.fontStyle = FontStyles.Bold;
                titleTmp.alignment = TextAlignmentOptions.Center;
                titleTmp.color = new Color(0.45f, 0.96f, 0.58f);

                // Summary text
                var summaryGo = new GameObject("Summary", typeof(RectTransform), typeof(TextMeshProUGUI));
                summaryGo.transform.SetParent(bgGo.transform, false);
                var summaryRt = summaryGo.GetComponent<RectTransform>();
                summaryRt.anchoredPosition = new Vector2(0f, 10f);
                summaryRt.sizeDelta = new Vector2(490f, 85f);
                var summaryTmp = summaryGo.GetComponent<TextMeshProUGUI>();
                summaryTmp.text = "You restored the power and escaped!\nTime: 00:00";
                summaryTmp.fontSize = 24f;
                summaryTmp.alignment = TextAlignmentOptions.Center;
                summaryTmp.color = new Color(0.92f, 0.95f, 0.92f);

                // Play Again button (220 x 64 mm — large, easy to poke or ray-click)
                var btnGo = new GameObject("PlayAgainButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(bgGo.transform, false);
                var btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchoredPosition = new Vector2(0f, -86f);
                btnRt.sizeDelta = new Vector2(220f, 64f);
                var btnImg = btnGo.GetComponent<Image>();
                btnImg.color = new Color(0.18f, 0.56f, 0.30f, 1f);

                var btnLabelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                btnLabelGo.transform.SetParent(btnGo.transform, false);
                var btnLabelRt = btnLabelGo.GetComponent<RectTransform>();
                btnLabelRt.anchorMin = Vector2.zero;
                btnLabelRt.anchorMax = Vector2.one;
                btnLabelRt.offsetMin = Vector2.zero;
                btnLabelRt.offsetMax = Vector2.zero;
                var btnLabel = btnLabelGo.GetComponent<TextMeshProUGUI>();
                btnLabel.text = "PLAY AGAIN";
                btnLabel.fontSize = 26f;
                btnLabel.fontStyle = FontStyles.Bold;
                btnLabel.alignment = TextAlignmentOptions.Center;
                btnLabel.color = Color.white;

                PrefabUtility.SaveAsPrefabAsset(root, WinPanelPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------------ Full Scene Assembly

        public static void AssembleVRMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Fog settings (matches Member B's README so Unity keeps fog shaders in Quest 3 builds)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.16f;
            RenderSettings.fogColor = new Color(0.015f, 0.015f, 0.02f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.03f, 0.03f, 0.04f);
            RenderSettings.skybox = null;

            // 1. Member B's Room Prefab
            var roomAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RoomPrefabPath);
            GameObject roomInstance = null;
            if (roomAsset)
            {
                roomInstance = (GameObject)PrefabUtility.InstantiatePrefab(roomAsset, scene);
                roomInstance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            else
            {
                Debug.LogError($"[InteractionsBuilder] Missing Member B room prefab at {RoomPrefabPath}");
            }

            // 2. XR Interaction Manager
            var managerGo = new GameObject("XR Interaction Manager");
            managerGo.AddComponent<XRInteractionManager>();

            // 3. XR Origin with BOTH Controllers AND Hands (runtime switching via XRInputModalityManager)
            var rigAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HandsRigPrefabPath)
                        ?? AssetDatabase.LoadAssetAtPath<GameObject>(StarterRigPrefabPath);
            GameObject rigInstance = null;
            if (rigAsset)
            {
                rigInstance = (GameObject)PrefabUtility.InstantiatePrefab(rigAsset, scene);
                Transform playerStart = FindAnchor(roomInstance, "PlayerStart");
                if (playerStart)
                    rigInstance.transform.SetPositionAndRotation(playerStart.position, playerStart.rotation);

                // Enable URP Post Processing on Main Camera (required by Member B's HorrorPostFX volume)
                var mainCam = rigInstance.GetComponentInChildren<Camera>(true);
                if (mainCam)
                {
                    var camData = mainCam.GetUniversalAdditionalCameraData();
                    if (camData) camData.renderPostProcessing = true;
                }
            }
            else
            {
                Debug.LogError("[InteractionsBuilder] Missing XR Origin prefab.");
            }

            // 4. EventSystem for VR UI poke & ray interaction
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<XRUIInputModule>();

            // 5. Invisible floor TeleportationArea inside the 3m x 3m room for comfort teleportation
            var teleportFloor = GameObject.CreatePrimitive(PrimitiveType.Quad);
            teleportFloor.name = "RoomTeleportArea";
            teleportFloor.transform.position = new Vector3(0f, 0.004f, 0f);
            teleportFloor.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            teleportFloor.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
            var mr = teleportFloor.GetComponent<MeshRenderer>();
            if (mr) Object.DestroyImmediate(mr);
            var teleportArea = teleportFloor.AddComponent<TeleportationArea>();
            teleportArea.colliders.Add(teleportFloor.GetComponent<Collider>());

            // 6. Member C's GameUI Prefab
            GameObject gameUIInstance = null;
            var uiAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GameUIPrefabPath);
            if (uiAsset)
            {
                gameUIInstance = (GameObject)PrefabUtility.InstantiatePrefab(uiAsset, scene);
            }
            else
            {
                Debug.LogWarning($"[InteractionsBuilder] Missing Member C UI prefab at {GameUIPrefabPath}");
            }

            // 7. Member A's Interactables positioned at Member B's Anchors
            var gameplayRoot = new GameObject("Gameplay_Interactions").transform;

            var flashlightGo = InstantiateAtAnchor(FlashlightPrefabPath, "Flashlight", FindAnchor(roomInstance, "FlashlightSpawn"), gameplayRoot, scene);
            if (flashlightGo)
            {
                // Rest slightly above table top so it doesn't intersect Table_Top
                flashlightGo.transform.position += new Vector3(0f, 0.035f, 0f);
            }

            var drawerGo = InstantiateAtAnchor(DrawerPrefabPath, "SlidingDrawer", FindAnchor(roomInstance, "DrawerAnchor"), gameplayRoot, scene);
            var drawer = drawerGo ? drawerGo.GetComponent<SlidingDrawer>() : null;

            // 3 Fuses: Table, hidden inside SlidingDrawer, and High Shelf (ray grab)
            var fuseTable = InstantiateAtAnchor(FusePrefabPath, "Fuse_Table", FindAnchor(roomInstance, "FuseSpawn_Table"), gameplayRoot, scene);
            if (fuseTable)
            {
                fuseTable.transform.position += new Vector3(0f, 0.03f, 0f);
                fuseTable.transform.rotation = Quaternion.Euler(0f, 25f, 90f);
            }

            var fuseShelf = InstantiateAtAnchor(FusePrefabPath, "Fuse_Shelf", FindAnchor(roomInstance, "FuseSpawn_Shelf"), gameplayRoot, scene);
            if (fuseShelf)
            {
                fuseShelf.transform.position += new Vector3(0f, 0.03f, 0f);
                fuseShelf.transform.rotation = Quaternion.Euler(0f, -15f, 90f);
            }

            GameObject fuseDrawerGo = null;
            if (drawerGo)
            {
                var fuseSlot = FindDeepChild(drawerGo.transform, "FuseSlot");
                var fuseAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FusePrefabPath);
                if (fuseAsset && fuseSlot)
                {
                    fuseDrawerGo = (GameObject)PrefabUtility.InstantiatePrefab(fuseAsset, scene);
                    fuseDrawerGo.name = "Fuse_Drawer";
                    fuseDrawerGo.transform.SetParent(fuseSlot, false);
                    fuseDrawerGo.transform.localPosition = Vector3.zero;
                    fuseDrawerGo.transform.localRotation = Quaternion.identity;

                    var drawerFuseItem = fuseDrawerGo.GetComponent<FuseItem>();
                    if (drawer && drawerFuseItem)
                    {
                        var dSo = new SerializedObject(drawer);
                        dSo.FindProperty("hiddenFuse").objectReferenceValue = drawerFuseItem;
                        dSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }

            var fuseBoxGo = InstantiateAtAnchor(FuseBoxPrefabPath, "FuseBox_Interactable", FindAnchor(roomInstance, "FuseBoxAnchor"), gameplayRoot, scene);
            var breakerGo = InstantiateAtAnchor(BreakerPrefabPath, "BreakerLever", FindAnchor(roomInstance, "BreakerAnchor"), gameplayRoot, scene);
            var keypadGo = InstantiateAtAnchor(KeypadPrefabPath, "DoorKeypad", FindAnchor(roomInstance, "KeypadAnchor"), gameplayRoot, scene);

            // Win Panel + EscapeDoorController
            var winPanelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(WinPanelPrefabPath);
            GameObject winPanelGo = winPanelAsset ? (GameObject)PrefabUtility.InstantiatePrefab(winPanelAsset, scene) : null;
            if (winPanelGo)
            {
                winPanelGo.transform.SetParent(gameplayRoot, false);
                winPanelGo.SetActive(false);
            }

            var doorCtrlGo = new GameObject("EscapeDoorController");
            doorCtrlGo.transform.SetParent(gameplayRoot, false);
            var doorCtrl = doorCtrlGo.AddComponent<EscapeDoorController>();

            // Wire cross-references across Member A, B, and C
            var roomLighting = roomInstance ? roomInstance.GetComponent<RoomLightingController>() : null;
            var doorPivot = roomInstance ? FindDeepChild(roomInstance.transform, "DoorPivot") : null;
            var doorCreak = roomInstance ? FindDeepChild(roomInstance.transform, "DoorCreak")?.GetComponent<SpatialAudioEmitter>() : null;

            var fuseBox = fuseBoxGo ? fuseBoxGo.GetComponent<FuseBoxController>() : null;
            var breaker = breakerGo ? breakerGo.GetComponent<BreakerLever>() : null;
            var keypad = keypadGo ? keypadGo.GetComponent<DoorKeypad>() : null;

            if (fuseBox && breaker)
            {
                var fbSo = new SerializedObject(fuseBox);
                fbSo.FindProperty("breakerLever").objectReferenceValue = breaker;
                fbSo.ApplyModifiedPropertiesWithoutUndo();
            }

            if (breaker)
            {
                var bSo = new SerializedObject(breaker);
                bSo.FindProperty("roomLighting").objectReferenceValue = roomLighting;
                bSo.FindProperty("fuseBox").objectReferenceValue = fuseBox;
                bSo.FindProperty("doorKeypad").objectReferenceValue = keypad;
                bSo.ApplyModifiedPropertiesWithoutUndo();
            }

            if (keypad)
            {
                var kSo = new SerializedObject(keypad);
                kSo.FindProperty("escapeDoor").objectReferenceValue = doorCtrl;
                kSo.FindProperty("roomLighting").objectReferenceValue = roomLighting;
                kSo.ApplyModifiedPropertiesWithoutUndo();
            }

            if (doorCtrl)
            {
                var dSo = new SerializedObject(doorCtrl);
                dSo.FindProperty("doorPivot").objectReferenceValue = doorPivot;
                dSo.FindProperty("doorCreakAudio").objectReferenceValue = doorCreak;
                dSo.FindProperty("winPanelRoot").objectReferenceValue = winPanelGo;
                if (winPanelGo)
                {
                    dSo.FindProperty("winSummaryLabel").objectReferenceValue =
                        FindDeepChild(winPanelGo.transform, "Summary")?.GetComponent<TMP_Text>();
                    dSo.FindProperty("playAgainButton").objectReferenceValue =
                        FindDeepChild(winPanelGo.transform, "PlayAgainButton")?.GetComponent<Button>();
                }
                dSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Link Flashlight directly into Member C's StartPanel
            if (gameUIInstance && flashlightGo)
            {
                var startPanel = gameUIInstance.GetComponentInChildren<StartPanel>(true);
                var torchGrab = flashlightGo.GetComponent<XRGrabInteractable>();
                if (startPanel && torchGrab)
                {
                    var spSo = new SerializedObject(startPanel);
                    spSo.FindProperty("m_Flashlight").objectReferenceValue = torchGrab;
                    spSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 8. Editor-only XR Interaction Simulator (stripped automatically from Quest 3 Android builds)
            var simAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefabPath);
            if (simAsset)
            {
                var simGo = (GameObject)PrefabUtility.InstantiatePrefab(simAsset, scene);
                simGo.tag = "EditorOnly";
            }

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, MainScenePath);

            // Set VRMainScene as scene index 0 in Build Settings
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.RemoveAll(s => s.path == MainScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(MainScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            Debug.Log("[InteractionsBuilder] Assembled full VRMainScene.unity with Room, GameUI, Hands+Controllers XR Rig, and all Member A interactables.");
        }

        // ------------------------------------------------------------------ Helpers

        private static GameObject InstantiateAtAnchor(string prefabPath, string name, Transform anchor, Transform parent, UnityEngine.SceneManagement.Scene scene)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!asset)
            {
                Debug.LogError($"[InteractionsBuilder] Missing prefab {prefabPath}");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (anchor)
                go.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            return go;
        }

        private static Transform FindAnchor(GameObject room, string anchorName)
        {
            if (!room) return null;
            var anchors = room.transform.Find("Anchors");
            if (anchors)
            {
                var found = anchors.Find(anchorName);
                if (found) return found;
            }
            return FindDeepChild(room.transform, anchorName);
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (!parent) return null;
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static GameObject CreatePart(Transform parent, string name, PrimitiveType type, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;

            if (!keepCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c) Object.DestroyImmediate(c);
            }

            if (mat)
            {
                var r = go.GetComponent<Renderer>();
                if (r) r.sharedMaterial = mat;
            }

            return go;
        }

        private static TextMeshPro CreateWorldText(Transform parent, string name, string text, Vector3 localPos, Vector2 size, float fontSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            // TextMeshPro faces -Z by default; flip 180° around Y so it faces +Z (toward player)
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.rectTransform.sizeDelta = size;
            return tmp;
        }

        private static Material GetOrCreateMat(string name, Color color, float metallic, float smoothness, bool emissive = false)
        {
            EnsureFolder(MaterialFolder);
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.EnableKeyword("_EMISSION");
            if (!emissive)
                mat.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetObjectArray<T>(SerializedProperty arrayProp, T[] items) where T : Object
        {
            if (arrayProp == null) return;
            arrayProp.arraySize = items != null ? items.Length : 0;
            for (int i = 0; i < arrayProp.arraySize; i++)
                arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            var parts = assetPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace HCD545.Editor
{
    public static class MetaQuest3Setup
    {
        private const string MainScenePath = "Assets/Scenes/VRMainScene.unity";
        private const string XrOriginPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.2/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        private const string DefaultVolumeProfilePath = "Assets/Settings/SampleSceneProfile.asset";

        [MenuItem("Tools/VR Setup/Apply Meta Quest 3 Settings")]
        public static void ConfigureProject()
        {
            Debug.Log("[MetaQuest3Setup] Starting Meta Quest 3 VR project configuration...");

            ConfigurePlayerAndAndroidSettings();
            ConfigureXRManagementAndOpenXR();
            CreateStarterVRScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MetaQuest3Setup] Completed Meta Quest 3 VR project configuration successfully.");
        }

        private static void ConfigurePlayerAndAndroidSettings()
        {
            PlayerSettings.companyName = "HCD545";
            PlayerSettings.productName = "HCD545_SpatialGame";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.HCD545.SpatialGame");
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // Android / Meta Quest 3 settings
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Use Vulkan for Quest 3 URP performance
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });

            // Enable multithreaded rendering on Android
            PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android, true);

            // Keep landscape orientation for VR
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            Debug.Log("[MetaQuest3Setup] Player & Android (Quest 3 ARM64 / IL2CPP / API 32 / Vulkan / Linear) configured.");
        }

        private static void ConfigureXRManagementAndOpenXR()
        {
            EnsureFolderExists("Assets/XR");

            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perBuildTarget) || perBuildTarget == null)
            {
                const string assetPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
                perBuildTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(assetPath);
                if (perBuildTarget == null)
                {
                    perBuildTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(perBuildTarget, assetPath);
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perBuildTarget, true);
            }

            ConfigureBuildTargetXR(perBuildTarget, BuildTargetGroup.Android, isAndroid: true);
            ConfigureBuildTargetXR(perBuildTarget, BuildTargetGroup.Standalone, isAndroid: false);

            EditorUtility.SetDirty(perBuildTarget);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureBuildTargetXR(XRGeneralSettingsPerBuildTarget perBuildTarget, BuildTargetGroup group, bool isAndroid)
        {
            if (!perBuildTarget.HasSettingsForBuildTarget(group))
                perBuildTarget.CreateDefaultSettingsForBuildTarget(group);

            var generalSettings = perBuildTarget.SettingsForBuildTarget(group);
            if (generalSettings != null)
            {
                generalSettings.InitManagerOnStart = true;
                EditorUtility.SetDirty(generalSettings);
            }

            if (!perBuildTarget.HasManagerSettingsForBuildTarget(group))
                perBuildTarget.CreateDefaultManagerSettingsForBuildTarget(group);

            var managerSettings = perBuildTarget.ManagerSettingsForBuildTarget(group);
            if (managerSettings != null)
            {
                EnsureFolderExists("Assets/XR/Loaders");
                const string loaderAssetPath = "Assets/XR/Loaders/Open XR Loader.asset";
                var openXrLoader = AssetDatabase.LoadAssetAtPath<OpenXRLoader>(loaderAssetPath);
                if (openXrLoader == null)
                {
                    openXrLoader = ScriptableObject.CreateInstance<OpenXRLoader>();
                    AssetDatabase.CreateAsset(openXrLoader, loaderAssetPath);
                    AssetDatabase.SaveAssets();
                }

                if (!managerSettings.activeLoaders.Contains(openXrLoader))
                {
                    bool added = managerSettings.TryAddLoader(openXrLoader);
                    if (added)
                    {
                        (openXrLoader as XRLoaderHelper)?.WasAssignedToBuildTarget(group);
                    }
                    Debug.Log($"[MetaQuest3Setup] Added OpenXRLoader for {group}: {added}");
                }
                else
                {
                    Debug.Log($"[MetaQuest3Setup] OpenXRLoader already assigned for {group}.");
                }
                EditorUtility.SetDirty(managerSettings);
            }

            // Refresh and configure OpenXR features for this target group
            FeatureHelpers.RefreshFeatures(group);

            var openXrSettings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (openXrSettings != null)
            {
                openXrSettings.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
                EditorUtility.SetDirty(openXrSettings);
            }

            // Enable Quest 3 Touch Plus, Quest Pro, and Oculus Touch controller interaction profiles
            EnableOpenXRFeature(group, MetaQuestTouchPlusControllerProfile.featureId);
            EnableOpenXRFeature(group, MetaQuestTouchProControllerProfile.featureId);
            EnableOpenXRFeature(group, OculusTouchControllerProfile.featureId);

            // Enable OpenXR Hand Tracking Subsystem (by exact type to avoid duplicate featureId collision
            // with Microsoft Hand Interaction Profile) + Meta Hand Tracking Aim + Hand Interaction Profiles
            // so controllers and bare hands both work and switch automatically at runtime on Quest 3.
            if (openXrSettings != null)
            {
                var handTracking = openXrSettings.GetFeature<UnityEngine.XR.Hands.OpenXR.HandTracking>();
                if (handTracking != null)
                {
                    handTracking.enabled = true;
                    EditorUtility.SetDirty(handTracking);
                    Debug.Log($"[MetaQuest3Setup] Enabled HandTracking Subsystem for {group}.");
                }
            }
            EnableOpenXRFeature(group, "com.unity.openxr.feature.input.metahandtrackingaim");
            EnableOpenXRFeature(group, "com.unity.openxr.feature.input.handinteraction");
            EnableOpenXRFeature(group, "com.unity.openxr.feature.input.handinteractionposes");

            if (isAndroid)
            {
                var metaQuestFeature = EnableOpenXRFeature(group, MetaQuestFeature.featureId);
                if (metaQuestFeature != null)
                {
                    var so = new SerializedObject(metaQuestFeature);
                    var targetDevicesProp = so.FindProperty("targetDevices");
                    if (targetDevicesProp != null && targetDevicesProp.isArray)
                    {
                        for (int i = 0; i < targetDevicesProp.arraySize; i++)
                        {
                            var elem = targetDevicesProp.GetArrayElementAtIndex(i);
                            var manifestName = elem.FindPropertyRelative("manifestName")?.stringValue;
                            var enabledProp = elem.FindPropertyRelative("enabled");
                            if (enabledProp != null && (manifestName == "eureka" || manifestName == "quest3s" || manifestName == "quest2"))
                            {
                                enabledProp.boolValue = true;
                            }
                        }
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    EditorUtility.SetDirty(metaQuestFeature);
                }
            }

            Debug.Log($"[MetaQuest3Setup] OpenXR configured for {group}.");
        }

        private static OpenXRFeature EnableOpenXRFeature(BuildTargetGroup group, string featureId)
        {
            var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, featureId);
            if (feature != null)
            {
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
                Debug.Log($"[MetaQuest3Setup] Enabled OpenXR feature '{featureId}' for {group}.");
            }
            else
            {
                Debug.LogWarning($"[MetaQuest3Setup] OpenXR feature '{featureId}' not found for {group}.");
            }
            return feature;
        }

        private static void CreateStarterVRScene()
        {
            EnsureFolderExists("Assets/Scenes");
            EnsureFolderExists("Assets/Materials");

            if (File.Exists(MainScenePath))
            {
                Debug.Log($"[MetaQuest3Setup] Scene already exists at {MainScenePath}, skipping recreation.");
                EnsureSceneInBuildSettings(MainScenePath);
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Remove default Main Camera since XR Origin brings its own VR Main Camera
            var existingCamera = Camera.main;
            if (existingCamera != null)
            {
                UnityEngine.Object.DestroyImmediate(existingCamera.gameObject);
            }

            // Global URP Volume
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultVolumeProfilePath);
            if (volumeProfile != null)
            {
                var volGo = new GameObject("Global Volume");
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = volumeProfile;
            }

            // URP Lit shader materials
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var floorMat = CreateOrLoadMaterial("Assets/Materials/Floor_Mat.mat", urpLit, new Color(0.22f, 0.24f, 0.28f));
            var tableMat = CreateOrLoadMaterial("Assets/Materials/Table_Mat.mat", urpLit, new Color(0.45f, 0.34f, 0.25f));
            var cubeMat = CreateOrLoadMaterial("Assets/Materials/Interactable_Mat.mat", urpLit, new Color(0.18f, 0.62f, 0.92f));

            // XR Interaction Manager
            var managerGo = new GameObject("XR Interaction Manager");
            managerGo.AddComponent<XRInteractionManager>();

            // XR Origin (XR Rig) from XRI Starter Assets
            var xrOriginPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefabPath);
            if (xrOriginPrefab != null)
            {
                var rigInstance = (GameObject)PrefabUtility.InstantiatePrefab(xrOriginPrefab);
                rigInstance.transform.position = Vector3.zero;
                Debug.Log("[MetaQuest3Setup] Instantiated XRI Starter Assets XR Origin (XR Rig).");
            }
            else
            {
                Debug.LogWarning($"[MetaQuest3Setup] Could not find XR Origin prefab at {XrOriginPrefabPath}.");
            }

            // EventSystem for VR UI interaction
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<XRUIInputModule>();
            }

            // Floor with TeleportationArea
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Ground (Teleport Area)";
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(2.5f, 1f, 2.5f);
            if (floorMat != null) floor.GetComponent<Renderer>().sharedMaterial = floorMat;
            var teleportArea = floor.AddComponent<TeleportationArea>();
            teleportArea.colliders.Add(floor.GetComponent<Collider>());

            // Simple table in front of the player
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "Demo Table";
            table.transform.position = new Vector3(0f, 0.45f, 1.4f);
            table.transform.localScale = new Vector3(1.6f, 0.9f, 0.7f);
            if (tableMat != null) table.GetComponent<Renderer>().sharedMaterial = tableMat;

            // Grabbable test cubes on the table
            for (int i = -1; i <= 1; i++)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"Grabbable Cube {i + 2}";
                cube.transform.position = new Vector3(i * 0.35f, 1.02f, 1.4f);
                cube.transform.localScale = Vector3.one * 0.18f;
                if (cubeMat != null) cube.GetComponent<Renderer>().sharedMaterial = cubeMat;

                var rb = cube.AddComponent<Rigidbody>();
                rb.mass = 0.5f;
                cube.AddComponent<XRGrabInteractable>();
            }

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EnsureSceneInBuildSettings(MainScenePath);
            Debug.Log($"[MetaQuest3Setup] Created starter VR scene at {MainScenePath}.");
        }

        private static Material CreateOrLoadMaterial(string path, Shader shader, Color color)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            if (shader == null) return null;

            mat = new Material(shader);
            mat.color = color;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            scenes.RemoveAll(s => s.path == scenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            var parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}

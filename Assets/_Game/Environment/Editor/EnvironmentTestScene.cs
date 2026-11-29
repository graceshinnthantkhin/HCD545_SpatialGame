using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LightsOut.Environment.Editor
{
    /// <summary>
    /// Member B's own test scene for the room, so VRMainScene (Member A's) is never touched.
    /// Menu: Lights Out > Open Environment Test Scene / Open Room Prefab.
    /// The first time this script loads and the scene doesn't exist yet, it creates and opens it.
    /// </summary>
    [InitializeOnLoad]
    static class EnvironmentTestScene
    {
        const string SceneFolder = "Assets/_Game/Environment/Scenes";
        const string ScenePath = SceneFolder + "/EnvironmentTest.unity";
        const string PrefabPath = "Assets/_Game/Environment/Prefabs/Room_Blockout.prefab";

        static EnvironmentTestScene()
        {
            if (Application.isBatchMode || File.Exists(ScenePath)) return;
            EditorApplication.delayCall += Open;
        }

        [MenuItem("Lights Out/Open Environment Test Scene", priority = 0)]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else Create();

            var room = GameObject.Find("Room");
            if (room)
            {
                Selection.activeGameObject = room;
                SceneView.lastActiveSceneView?.FrameSelected();
            }
        }

        [MenuItem("Lights Out/Open Room Prefab", priority = 1)]
        static void OpenRoomPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) ?? RoomBuilder.Build();
            AssetDatabase.OpenAsset(prefab);
        }

        static void Create()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) ?? RoomBuilder.Build();
            PrefabUtility.InstantiatePrefab(prefab, scene);

            // Desktop camera at standing eye height, looking at the table.
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            cam.transform.position = new Vector3(0f, 1.6f, -0.2f);
            cam.transform.rotation = Quaternion.Euler(15f, 0f, 0f);
            cam.AddComponent<Camera>().nearClipPlane = 0.05f;
            cam.AddComponent<AudioListener>();

            // Stand-in flashlight that follows the camera.
            var torch = new GameObject("TestFlashlight");
            torch.transform.SetParent(cam.transform, false);
            torch.transform.localPosition = new Vector3(0.15f, -0.15f, 0f);
            var light = torch.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = 6f;
            light.spotAngle = 40f;
            light.innerSpotAngle = 20f;
            light.intensity = 2f;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.shadows = LightShadows.None;
            torch.AddComponent<FlashlightBeam>();

            var tester = cam.AddComponent<DesktopRoomTester>();
            var so = new SerializedObject(tester);
            so.FindProperty("flashlight").objectReferenceValue = light;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (!AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.CreateFolder("Assets/_Game/Environment", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[EnvironmentTestScene] Created {ScenePath}. Press Play: mouse to look, L = lights, F = flashlight.");
        }
    }
}

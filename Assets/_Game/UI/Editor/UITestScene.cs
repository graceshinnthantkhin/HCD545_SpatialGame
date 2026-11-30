using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LightsOut.UI.Editor
{
    /// <summary>
    /// Member C's own test scene (VRMainScene belongs to Member A): XRI Starter rig, a placeholder
    /// flashlight, GameUI and the poke test board. In the editor the XR Interaction Simulator lets
    /// you try it without a headset. Menu: Lights Out > Open UI Test Scene.
    /// </summary>
    static class UITestScene
    {
        const string SceneFolder = UIBuilder.RootFolder + "/Scenes";
        const string ScenePath = SceneFolder + "/UITest.unity";
        const string SamplesRoot = "Assets/Samples/XR Interaction Toolkit/3.3.2";
        const string RigPath = SamplesRoot + "/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const string SimulatorPath = SamplesRoot + "/XR Interaction Simulator/XR Interaction Simulator.prefab";

        [MenuItem("Lights Out/Open UI Test Scene", priority = 20)]
        static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else Create();
        }

        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(UIBuilder.GameUIPath) == null) UIBuilder.BuildAll();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Dim Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.35f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor (Teleport Area)";
            floor.transform.localScale = new Vector3(0.4f, 1f, 0.4f);
            var area = floor.AddComponent<TeleportationArea>();
            area.colliders.Add(floor.GetComponent<Collider>());

            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "Table";
            table.transform.position = new Vector3(0f, 0.375f, 0.6f);
            table.transform.localScale = new Vector3(0.8f, 0.75f, 0.5f);

            // Named so StartPanel finds it the same way it will find Member A's flashlight.
            var torch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            torch.name = "Flashlight (test placeholder)";
            torch.transform.position = new Vector3(0f, 0.8f, 0.5f);
            torch.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            torch.transform.localScale = new Vector3(0.04f, 0.09f, 0.04f);
            torch.AddComponent<Rigidbody>();
            torch.AddComponent<XRGrabInteractable>();

            var rig = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            if (rig) PrefabUtility.InstantiatePrefab(rig, scene);
            else Debug.LogError($"[UITestScene] Missing {RigPath}");

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<XRUIInputModule>();

            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(UIBuilder.GameUIPath), scene);

            var poke = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(UIBuilder.PokeTestPath), scene);
            poke.transform.position = new Vector3(0.55f, 1.15f, 0.35f);
            poke.transform.rotation = Quaternion.LookRotation(new Vector3(0.55f, -0.1f, 0.35f));

            var sim = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPath);
            if (sim)
            {
                var simGo = (GameObject)PrefabUtility.InstantiatePrefab(sim, scene);
                simGo.tag = "EditorOnly"; // stripped from device builds
            }

            UIBuilder.EnsureFolder(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[UITestScene] Saved {ScenePath}");
        }
    }
}

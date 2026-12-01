using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LightsOut.Environment.Editor
{
    /// <summary>Batch-mode check: renders close-ups of the shadow figure and the ghost behind the chair.</summary>
    static class CreaturePreview
    {
        public static void Render()
        {
            string dir = "Temp/CreaturePreview";
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-previewDir") dir = args[i + 1];
            System.IO.Directory.CreateDirectory(dir);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Environment/Prefabs/Room_Blockout.prefab");
            var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.33f, 0.3f);
            RenderSettings.fog = false;
            foreach (var l in room.GetComponentsInChildren<Light>(true)) { l.enabled = true; }

            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.02f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.2f, 0.2f, 0.2f);

            var figure = room.transform.Find("ShadowFigure");
            if (figure)
            {
                figure.position = new Vector3(0f, 0f, -0.6f);
                figure.rotation = Quaternion.identity; // faces +Z
                Shot(cam, new Vector3(0f, 1.6f, 0.9f), new Vector3(10f, 180f, 0f), $"{dir}/figure_front.png");
                Shot(cam, new Vector3(1.3f, 1.4f, -0.6f), new Vector3(5f, -90f, 0f), $"{dir}/figure_side.png");
                figure.gameObject.SetActive(false);
            }

            Transform ghost = null;
            foreach (var t in room.GetComponentsInChildren<Transform>(true)) if (t.name == "GhostBehindChair") ghost = t;
            if (ghost)
            {
                Vector3 p = ghost.position + ghost.forward * 2.0f + Vector3.up * 1.4f;
                cam.transform.position = p;
                cam.transform.LookAt(ghost.position + Vector3.up * 1.0f);
                Shot(cam, cam.transform.position, cam.transform.eulerAngles, $"{dir}/chair_ghost.png");
            }
            // The corridor seen from the middle of the room (geometry check), then as in the game (dark + fog).
            if (figure) figure.gameObject.SetActive(false);
            Shot(cam, new Vector3(0.2f, 1.6f, -0.95f), new Vector3(5f, 90f, 0f), $"{dir}/corridor_lit.png");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.16f;
            RenderSettings.fogColor = new Color(0.015f, 0.016f, 0.02f);
            RenderSettings.ambientLight = new Color(0.03f, 0.03f, 0.04f);
            foreach (var l in room.GetComponentsInChildren<Light>(true)) l.enabled = l.name == "MoonLight";
            cam.backgroundColor = Color.black;
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing = true;
            var torch = new GameObject("Torch").AddComponent<Light>();
            torch.type = LightType.Spot; torch.range = 8f; torch.spotAngle = 48f; torch.intensity = 12f; torch.shadows = LightShadows.Soft;
            torch.transform.SetParent(cam.transform, false);
            torch.transform.localPosition = new Vector3(0.15f, -0.25f, 0.1f);
            Shot(cam, new Vector3(0.2f, 1.6f, -0.95f), new Vector3(5f, 90f, 0f), $"{dir}/corridor_dark.png");
            Debug.Log($"[CreaturePreview] saved to {dir}");
        }

        static void Shot(Camera cam, Vector3 pos, Vector3 euler, string file)
        {
            cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            var rt = new RenderTexture(960, 720, 24, RenderTextureFormat.ARGB32);
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, request);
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
    }
}

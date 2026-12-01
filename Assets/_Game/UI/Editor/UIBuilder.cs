using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LightsOut.UI.Editor
{
    /// <summary>
    /// Builds Member C's UI prefabs (Menu: Lights Out > Build UI Prefabs):
    ///   Assets/_Game/UI/Prefabs/GameUI.prefab              wrist menu, start panel, notices, comfort  (drop into VRMainScene)
    ///   Assets/_Game/UI/Prefabs/PokeReliabilityTest.prefab 20-trial poke test board (test scenes only)
    ///
    /// Canvas units are millimetres (canvas scale 0.001), so the sizes below can be checked
    /// directly against the brief: poke targets >= 22 mm across and >= 12 mm apart.
    /// </summary>
    public static class UIBuilder
    {
        internal const string RootFolder = "Assets/_Game/UI";
        const string PrefabFolder = RootFolder + "/Prefabs";
        const string MaterialFolder = RootFolder + "/Materials";
        internal const string GameUIPath = PrefabFolder + "/GameUI.prefab";
        internal const string PokeTestPath = PrefabFolder + "/PokeReliabilityTest.prefab";
        const string VignetteMaterialPath = MaterialFolder + "/M_ComfortVignette.mat";

        // Wrist-menu button grid (mm). Gap is the clear space between neighbouring buttons.
        internal const float ButtonWidth = 56f;
        internal const float ButtonHeight = 30f;
        internal const float ButtonGap = 14f;

        static readonly Color PanelColor = new(0.04f, 0.045f, 0.06f, 0.94f);
        static readonly Color ButtonColor = new(0.17f, 0.19f, 0.23f, 1f);
        static readonly Color DangerColor = new(0.38f, 0.12f, 0.11f, 1f);
        static readonly Color PrimaryColor = new(0.85f, 0.62f, 0.2f, 1f);
        static readonly Color TextColor = new(1f, 0.95f, 0.86f, 1f);
        static readonly Color MutedTextColor = new(0.78f, 0.76f, 0.72f, 1f);

        [MenuItem("Lights Out/Build UI Prefabs")]
        static void BuildFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GameUIPath) != null &&
                !EditorUtility.DisplayDialog("Rebuild UI prefabs?",
                    "This overwrites GameUI.prefab and PokeReliabilityTest.prefab, including manual changes.",
                    "Rebuild", "Cancel"))
                return;

            BuildAll();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameUIPath);
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }

        /// <summary>Entry point for Unity -batchmode -executeMethod LightsOut.UI.Editor.UIBuilder.BuildFromCommandLine</summary>
        public static void BuildFromCommandLine()
        {
            BuildAll();
            UITestScene.Create();
        }

        public static void BuildAll()
        {
            EnsureFolder(RootFolder);
            EnsureFolder(PrefabFolder);
            EnsureFolder(MaterialFolder);

            if (TMP_Settings.defaultFontAsset == null)
                Debug.LogError("[UIBuilder] TextMesh Pro Essentials are missing (Window > TextMeshPro > Import TMP Essential Resources).");

            SavePrefab(BuildGameUI(GetVignetteMaterial()), GameUIPath);
            SavePrefab(BuildPokeTest(), PokeTestPath);
            AssetDatabase.SaveAssets();
        }

        // ================================================================== GameUI

        static GameObject BuildGameUI(Material vignette)
        {
            var root = new GameObject("GameUI");
            var flow = root.AddComponent<GameFlowController>();
            var hints = root.AddComponent<HintSystem>();
            var comfort = root.AddComponent<ComfortSettings>();
            Set(comfort, "m_VignetteMaterial", vignette);

            var notice = BuildNotice(root.transform);
            var lost = root.AddComponent<HandTrackingLostNotice>();
            Set(lost, "m_Notice", notice);

            BuildWristMenu(root.transform, flow, hints, comfort);
            BuildStartPanel(root.transform, comfort, notice);
            return root;
        }

        static void BuildWristMenu(Transform parent, GameFlowController flow, HintSystem hints, ComfortSettings comfort)
        {
            var go = new GameObject("WristMenu");
            go.transform.SetParent(parent, false);
            var follower = go.AddComponent<WristAnchorFollower>();
            var palm = go.AddComponent<PalmUpDetector>();
            var menu = go.AddComponent<WristMenu>();
            Set(menu, "m_Flow", flow);
            Set(menu, "m_Hints", hints);
            Set(menu, "m_Comfort", comfort);
            Set(menu, "m_PalmUp", palm);
            Set(menu, "m_Follower", follower);

            // 150 x 220 mm, pivot at the bottom so the panel sits above the wrist.
            var canvas = Canvas(go.transform, "Canvas", new Vector2(150f, 220f), new Vector2(0.5f, 0f));
            var panel = Panel(canvas, "Panel");

            Label(panel, "Title", "LIGHTS OUT", 10f, new Vector2(0, 98), new Vector2(134, 14), TextColor, FontStyles.Bold);
            var status = Label(panel, "Status", "Find your flashlight", 8.5f, new Vector2(0, 84), new Vector2(134, 12), PrimaryColor);
            var hint = Label(panel, "Hint", "Need help? Tap Hint.", 8f, new Vector2(0, 55), new Vector2(134, 40), MutedTextColor);
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 6.5f;
            hint.fontSizeMax = 8f;

            float x = (ButtonWidth + ButtonGap) / 2f;           // 35 mm: inner edges 14 mm apart
            float row = ButtonHeight + ButtonGap;               // 44 mm between row centres
            float y1 = 10f, y2 = y1 - row, y3 = y2 - row;
            float wide = ButtonWidth * 2f + ButtonGap;

            var pause = Button(panel, "Pause", "Pause", new Vector2(-x, y1), new Vector2(ButtonWidth, ButtonHeight), ButtonColor, 10f);
            var hintBtn = Button(panel, "Hint", "Hint", new Vector2(x, y1), new Vector2(ButtonWidth, ButtonHeight), ButtonColor, 10f);
            var seated = Button(panel, "Seated", "Standing", new Vector2(0, y2), new Vector2(wide, ButtonHeight), ButtonColor, 10f);
            var restart = Button(panel, "Restart", "Restart", new Vector2(-x, y3), new Vector2(ButtonWidth, ButtonHeight), DangerColor, 10f);
            var quit = Button(panel, "Quit", "Quit", new Vector2(x, y3), new Vector2(ButtonWidth, ButtonHeight), DangerColor, 10f);

            Set(menu, "m_Panel", panel.gameObject);
            Set(menu, "m_PauseButton", pause.button);
            Set(menu, "m_HintButton", hintBtn.button);
            Set(menu, "m_SeatedButton", seated.button);
            Set(menu, "m_RestartButton", restart.button);
            Set(menu, "m_QuitButton", quit.button);
            Set(menu, "m_PauseLabel", pause.label);
            Set(menu, "m_SeatedLabel", seated.label);
            Set(menu, "m_RestartLabel", restart.label);
            Set(menu, "m_QuitLabel", quit.label);
            Set(menu, "m_StatusText", status);
            Set(menu, "m_HintText", hint);
        }

        static void BuildStartPanel(Transform parent, ComfortSettings comfort, NoticePanel notice)
        {
            var go = new GameObject("StartPanel");
            go.transform.SetParent(parent, false);
            var follow = go.AddComponent<LazyHeadFollow>();
            SetFloat(follow, "m_Distance", 0.85f);
            SetFloat(follow, "m_Drop", 0.1f);
            SetFloat(follow, "m_FollowAngle", 40f);
            var start = go.AddComponent<StartPanel>();

            // 460 x 400 mm read at ~0.85 m: goal and controls on top, then the two onboarding steps.
            // GameUI.prefab already matches this layout. Rebuilding the prefab may give its objects new
            // IDs and lose the scene's StartPanel.m_Flashlight link; StartPanel then finds the flashlight by name.
            var canvas = Canvas(go.transform, "Canvas", new Vector2(460f, 400f), new Vector2(0.5f, 0.5f));
            var panel = Panel(canvas, "Panel");

            Label(panel, "Title", "LIGHTS OUT", 30f, new Vector2(0, 172), new Vector2(430, 40), TextColor, FontStyles.Bold);
            var howTo = Label(panel, "Story", StartPanel.HowToPlay, 12f, new Vector2(0, 76), new Vector2(420, 146), MutedTextColor);
            howTo.alignment = TextAlignmentOptions.TopLeft;
            howTo.enableAutoSizing = true; // shrinks (never below 9 mm) rather than spill onto the steps
            howTo.fontSizeMin = 9f;
            howTo.fontSizeMax = 12f;
            var step1 = Label(panel, "Step1", "1. Grab the flashlight on the table", 16f, new Vector2(0, -10), new Vector2(380, 26), TextColor);
            var step2 = Label(panel, "Step2", "2. Poke START with your finger\n(or point at it and pull the trigger)", 14f,
                new Vector2(0, -44), new Vector2(380, 40), TextColor);
            var startBtn = Button(panel, "Start", "...", new Vector2(0, -104), new Vector2(160f, 60f), PrimaryColor, 22f);
            startBtn.label.color = new Color(0.08f, 0.06f, 0.04f);
            var seated = Button(panel, "Seated", "Playing standing", new Vector2(0, -160), new Vector2(160f, 36f), ButtonColor, 12f);

            Set(start, "m_Panel", panel.gameObject);
            Set(start, "m_Step1Text", step1);
            Set(start, "m_Step2Text", step2);
            Set(start, "m_StartButton", startBtn.button);
            Set(start, "m_StartLabel", startBtn.label);
            Set(start, "m_SeatedButton", seated.button);
            Set(start, "m_SeatedLabel", seated.label);
            Set(start, "m_Comfort", comfort);
            Set(start, "m_Notice", notice);
        }

        static NoticePanel BuildNotice(Transform parent)
        {
            var go = new GameObject("Notice");
            go.transform.SetParent(parent, false);
            var follow = go.AddComponent<LazyHeadFollow>();
            SetFloat(follow, "m_Distance", 0.7f);
            SetFloat(follow, "m_Drop", 0.12f);
            SetFloat(follow, "m_FollowAngle", 15f);
            var notice = go.AddComponent<NoticePanel>();

            var canvas = Canvas(go.transform, "Canvas", new Vector2(300f, 110f), new Vector2(0.5f, 0.5f));
            canvas.GetComponent<Canvas>().sortingOrder = 10;
            var panel = Panel(canvas, "Panel");
            var title = Label(panel, "Title", "", 16f, new Vector2(0, 32), new Vector2(280, 24), PrimaryColor, FontStyles.Bold);
            var body = Label(panel, "Body", "", 11f, new Vector2(0, -14), new Vector2(280, 66), TextColor);

            Set(notice, "m_Panel", panel.gameObject);
            Set(notice, "m_Title", title);
            Set(notice, "m_Body", body);
            return notice;
        }

        // ================================================================== Poke test

        static GameObject BuildPokeTest()
        {
            var root = new GameObject("PokeReliabilityTest");
            var test = root.AddComponent<PokeReliabilityTest>();

            var canvas = Canvas(root.transform, "Canvas", new Vector2(300f, 260f), new Vector2(0.5f, 0.5f));
            var panel = Panel(canvas, "Panel");
            var status = Label(panel, "Status", "", 11f, new Vector2(0, 100), new Vector2(280, 50), TextColor);

            // The board is a button too: pokes that land on it but not on the target count as misses.
            var board = Button(panel, "Board", "", new Vector2(0, -25), new Vector2(270f, 190f), new Color(0.1f, 0.11f, 0.14f, 1f), 1f);
            Object.DestroyImmediate(board.label.gameObject);
            var target = Button(board.button.transform, "Target", "", Vector2.zero, new Vector2(22f, 22f), PrimaryColor, 1f);
            Object.DestroyImmediate(target.label.gameObject);
            var begin = Button(panel, "Begin", "Begin", new Vector2(0, -25), new Vector2(100f, 40f), ButtonColor, 14f);

            Set(test, "m_Board", board.button.GetComponent<RectTransform>());
            Set(test, "m_BoardButton", board.button);
            Set(test, "m_Target", target.button);
            Set(test, "m_BeginButton", begin.button);
            Set(test, "m_Status", status);
            return root;
        }

        // ================================================================== helpers

        static RectTransform Canvas(Transform parent, string name, Vector2 sizeMm, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = sizeMm;
            rt.pivot = pivot;
            rt.localScale = Vector3.one * 0.001f; // 1 canvas unit = 1 mm

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;
            go.AddComponent<TrackedDeviceGraphicRaycaster>(); // ray + poke from XRI interactors
            return rt;
        }

        static RectTransform Panel(RectTransform canvas, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = RoundedSprite();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.25f;
            img.color = PanelColor;
            return rt;
        }

        static TextMeshProUGUI Label(Transform parent, string name, string text, float sizeMm, Vector2 pos, Vector2 size,
            Color color, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = sizeMm;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        static (Button button, TextMeshProUGUI label) Button(Transform parent, string name, string text, Vector2 pos,
            Vector2 size, Color color, float fontMm)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = RoundedSprite();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.5f;
            img.color = Color.white;

            // Strong, clearly different hover and press states: in a dark room this is the main affordance.
            var button = go.GetComponent<Button>();
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, new Color(0.45f, 0.7f, 1f), 0.6f);
            colors.selectedColor = color;
            colors.pressedColor = new Color(0.55f, 0.85f, 1f);
            colors.disabledColor = new Color(0.25f, 0.25f, 0.25f, 0.6f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.targetGraphic = img;
            // Poke "selects" the button; keep navigation off so a selected look never sticks.
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            var label = Label(go.transform, "Label", text, fontMm, Vector2.zero, size - new Vector2(6f, 4f), TextColor, FontStyles.Bold);
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Min(7f, fontMm);
            label.fontSizeMax = fontMm;
            return (button, label);
        }

        static Sprite RoundedSprite() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        static Material GetVignetteMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(VignetteMaterialPath);
            if (mat) return mat;
            var shader = Shader.Find("LightsOut/ComfortVignette");
            if (!shader)
            {
                Debug.LogError("[UIBuilder] Shader LightsOut/ComfortVignette not found.");
                return null;
            }
            mat = new Material(shader) { name = "M_ComfortVignette" };
            AssetDatabase.CreateAsset(mat, VignetteMaterialPath);
            return mat;
        }

        static void Set(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null)
            {
                Debug.LogError($"[UIBuilder] {target.GetType().Name} has no field {property}");
                return;
            }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFloat(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null)
            {
                Debug.LogError($"[UIBuilder] {target.GetType().Name} has no field {property}");
                return;
            }
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SavePrefab(GameObject root, string path)
        {
            try
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[UIBuilder] Saved {path}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}

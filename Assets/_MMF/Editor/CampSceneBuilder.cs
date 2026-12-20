using MMF.Camp;
using MMF.Data;
using MMF.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MMF.Editor
{
    public static class CampSceneBuilder
    {
        private const string CampPath = "Assets/_MMF/Scenes/Camp.unity";
        private const string PrototypePath = "Assets/_MMF/Scenes/Prototype.unity";
        private const string TuningPath = "Assets/_MMF/Data/Tuning/CampTuning.asset";

        [MenuItem("MMF/Build Camp Scene")]
        private static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(AudioListener)).AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.12f, 0.13f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = new GameObject("Camp", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            Transform root = canvas.transform;
            Label(root, "营地", 0, 285, 48);
            Text coins = Label(root, "猫币", 0, 212, 30);
            var rows = new[]
            {
                CreateRow(root, UpgradeKind.PlayerHealth, "玩家血量", 112),
                CreateRow(root, UpgradeKind.MoveSpeed, "移动速度", 32),
                CreateRow(root, UpgradeKind.TruckHealth, "餐车血量", -48),
                CreateRow(root, UpgradeKind.WeaponDamage, "武器伤害", -128)
            };
            Button depart = CreateButton(root, "出发", -120, -252);
            Button reset = CreateButton(root, "重置存档", 120, -252);
            canvas.AddComponent<CampMenu>().Configure(LoadTuning(), coins, rows, depart, reset);

            if (!EditorSceneManager.SaveScene(scene, CampPath)) return;
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(CampPath, true),
                new EditorBuildSettingsScene(PrototypePath, true)
            };
        }

        private static CampTuning LoadTuning()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<CampTuning>(TuningPath);
            if (tuning != null) return tuning;
            if (!AssetDatabase.IsValidFolder("Assets/_MMF/Data/Tuning"))
                AssetDatabase.CreateFolder("Assets/_MMF/Data", "Tuning");
            tuning = ScriptableObject.CreateInstance<CampTuning>();
            AssetDatabase.CreateAsset(tuning, TuningPath);
            return tuning;
        }

        private static CampMenu.Row CreateRow(Transform root, UpgradeKind kind, string title, int y)
        {
            Label(root, title, -330, y);
            return new CampMenu.Row
            {
                Kind = kind,
                Level = Label(root, "等级", -120, y),
                Price = Label(root, "价格", 100, y),
                Buy = CreateButton(root, "升级", 330, y)
            };
        }

        private static RectTransform Rect(Transform parent, string title, int x, int y, int width)
        {
            var rect = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, 64);
            return rect;
        }

        private static Text Label(Transform parent, string title, int x, int y, int size = 26)
        {
            var text = Rect(parent, title, x, y, 220).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.text = title;
            return text;
        }

        private static Button CreateButton(Transform parent, string title, int x, int y)
        {
            var rect = Rect(parent, title, x, y, 180);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.19f, 0.48f, 0.41f);
            colors.highlightedColor = colors.selectedColor = new Color(0.23f, 0.57f, 0.49f);
            colors.pressedColor = new Color(0.14f, 0.36f, 0.31f);
            colors.disabledColor = Color.gray;
            button.colors = colors;
            Label(rect, title, 0, 0);
            return button;
        }
    }
}

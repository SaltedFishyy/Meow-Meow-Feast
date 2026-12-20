using MMF.Camp;
using MMF.Core;
using MMF.Data;
using MMF.Player;
using MMF.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static MMF.Editor.PrototypeSceneBuilder;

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
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(AudioListener)).AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.12f, 0.13f);
            var tuning = LoadTuning();
            var campfire = BuildWorld(camera, tuning, out var input, out var truckStation);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = new GameObject("Camp", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            Text coins = Label(canvas.transform, "猫币", 0, 0, 30);
            coins.alignment = TextAnchor.MiddleLeft;
            var balance = coins.rectTransform;
            balance.anchorMin = balance.anchorMax = balance.pivot = Vector2.up;
            balance.anchoredPosition = new Vector2(24, -8);
            var root = Rect(canvas.transform, "Panel", 0, 0, 920);
            root.sizeDelta = new Vector2(920, 560);
            root.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.1f, 0.9f);
            Label(root, "篝火", 0, 212, 48);
            var rows = new[]
            {
                CreateRow(root, UpgradeKind.PlayerHealth, "玩家血量", 112),
                CreateRow(root, UpgradeKind.MoveSpeed, "移动速度", 32),
                CreateRow(root, UpgradeKind.TruckHealth, "餐车血量", -48),
                CreateRow(root, UpgradeKind.WeaponDamage, "武器伤害", -128)
            };
            Button reset = CreateButton(root, "重置存档", 370, -232);
            reset.GetComponent<RectTransform>().sizeDelta = new Vector2(128, 44);
            reset.GetComponentInChildren<Text>().fontSize = 20;
            var menu = canvas.AddComponent<CampMenu>();
            menu.Configure(tuning, coins, rows, reset, root.gameObject, campfire);
            root.gameObject.SetActive(false);
            SetReference(input, "_menu", menu);
            var inputData = new SerializedObject(input);
            var stations = inputData.FindProperty("_stations");
            stations.arraySize = 2;
            stations.GetArrayElementAtIndex(0).objectReferenceValue = campfire;
            stations.GetArrayElementAtIndex(1).objectReferenceValue = truckStation;
            inputData.ApplyModifiedPropertiesWithoutUndo();

            if (!EditorSceneManager.SaveScene(scene, CampPath)) return;
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(CampPath, true),
                new EditorBuildSettingsScene(PrototypePath, true)
            };
        }

        private static CampStation BuildWorld(Camera camera, CampTuning tuning, out CampPlayerInput input,
            out CampStation truckStation)
        {
            Vector2 size = new Vector2(tuning.CampWidth, tuning.CampHeight);
            Vector2 half = size * 0.5f;
            var view = camera.gameObject.AddComponent<FixedAreaCamera>();
            SetReference(view, "_tuning", LoadCameraTuning());
            var data = new SerializedObject(view);
            data.FindProperty("_area").rectValue = new UnityEngine.Rect(-half, size);
            data.ApplyModifiedPropertiesWithoutUndo();

            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            Sprite square = LoadPlaceholder("Assets/_MMF/Art/Placeholder/WhiteSquare.png");
            LoadPlaceholder("Assets/_MMF/Art/Placeholder/WhiteCircle.png");
            var ground = CreateSprite("Ground", square, new Color(0.22f, 0.32f, 0.29f), -1);
            ground.transform.localScale = new Vector3(size.x, size.y, 1f);

            Transform bounds = new GameObject("Bounds").transform;
            AddWall("Left", bounds, Vector2.left * (half.x + 0.5f), new Vector2(1f, size.y));
            AddWall("Right", bounds, Vector2.right * (half.x + 0.5f), new Vector2(1f, size.y));
            AddWall("Top", bounds, Vector2.up * (half.y + 0.5f), new Vector2(size.x, 1f));
            AddWall("Bottom", bounds, Vector2.down * (half.y + 0.5f), new Vector2(size.x, 1f));

            var fire = new GameObject("Campfire");
            var flame = CreateUprightVisual(fire.transform, "Flame", square, new Color(1f, 0.36f, 0.06f));
            var collider = fire.AddComponent<BoxCollider2D>();

            var truck = new GameObject("Truck");
            Vector2 truckSize = new Vector2(6f, 3.5f);
            truck.transform.position = new Vector2(half.x - truckSize.x * 0.5f, -half.y + truckSize.y * 0.5f);
            var visual = CreateUprightVisual(truck.transform, "Truck Visual", square, new Color(0.15f, 0.17f, 0.22f));
            visual.transform.localScale = new Vector3(truckSize.x, truckSize.y, 1f);
            var truckCollider = truck.AddComponent<BoxCollider2D>();
            truckCollider.size = truckSize;
            input = BuildPlayer(square);
            var campfire = CreateStation(flame, collider, tuning, input.transform, "Upgrade Prompt", "按 E 升级");
            truckStation = CreateStation(visual, truckCollider, tuning, input.transform, "Depart Prompt", "按 E 出发");
            truck.AddComponent<CampDepart>();
            return campfire;
        }

        private static CampStation CreateStation(SpriteRenderer visual, Collider2D collider, CampTuning tuning,
            Transform player, string promptName, string text)
        {
            var prompt = new GameObject(promptName).AddComponent<TextMesh>();
            prompt.transform.SetParent(visual.transform.parent, false);
            prompt.transform.localPosition = Vector3.up * (visual.transform.localScale.y * 0.5f + 0.6f);
            prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var renderer = prompt.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = prompt.font.material;
            renderer.sortingOrder = 6;
            prompt.anchor = TextAnchor.MiddleCenter;
            prompt.alignment = TextAlignment.Center;
            prompt.color = Color.white;
            prompt.fontSize = 64;
            prompt.characterSize = 0.08f;
            prompt.text = text;
            prompt.gameObject.SetActive(false);

            var station = collider.gameObject.AddComponent<CampStation>();
            SetReference(station, "_tuning", tuning);
            SetReference(station, "_collider", collider);
            SetReference(station, "_player", player);
            SetReference(station, "_prompt", prompt.gameObject);
            return station;
        }

        private static void AddWall(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var wall = CreateWall(name, parent);
            wall.transform.localPosition = position;
            wall.size = size;
        }

        private static CampPlayerInput BuildPlayer(Sprite square)
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector2(-1.5f, -1.5f);
            CreateUprightVisual(player.transform, "Player Visual", square, new Color(1f, 0.69f, 0.24f));
            var body = player.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            player.AddComponent<BoxCollider2D>();
            SetReference(player.AddComponent<PlayerMovement>(), "_tuning", LoadPlayerTuning());
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_MMF/Input/MMFControls.inputactions");
            var input = player.AddComponent<CampPlayerInput>();
            SetReference(input, "_controls", controls);
            return input;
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

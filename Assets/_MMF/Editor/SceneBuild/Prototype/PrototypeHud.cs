using MMF.Camp;
using MMF.Combat;
using MMF.Player;
using MMF.Data;
using MMF.Run;
using MMF.UI;
using MMF.Truck;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypeHud
    {
        internal static RectTransform CreateBackpackContent(Sprite sprite, PlayerBackpack backpack, Camera camera)
        {
            EnsureFolder(Root + "/Data/Items");
            ItemDefinition mushroom = PrototypeItems.LoadItem("Mushroom", "蘑菇", new Color(0.85f, 0.75f, 0.55f));
            Vector2[] positions =
            {
                new Vector2(2f, 6f), new Vector2(-11f, -3f),
                new Vector2(12f, 6f), new Vector2(-13f, 7f)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                var root = new GameObject(mushroom.name + " " + i);
                root.transform.position = (Vector3)positions[i];
                root.transform.localScale = Vector3.one * 0.4f;
                SpriteRenderer renderer = CreateUprightVisual(root.transform, "Visual", sprite, mushroom.Color);
                WorldItem world = root.AddComponent<WorldItem>();
                SetReference(world, "_item", mushroom);
                SetReference(world, "_renderer", renderer);
            }
            GameObject canvasObject = new GameObject("Backpack Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            RectTransform row = new GameObject("Backpack Row", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(canvasObject.transform, false);
            row.anchorMin = row.anchorMax = Vector2.zero;
            row.pivot = Vector2.zero;
            row.anchoredPosition = new Vector2(20f, 20f);
            row.localScale = Vector3.one * 0.78f;
            row.sizeDelta = new Vector2(582f, 72f);
            CanvasGroup group = row.gameObject.AddComponent<CanvasGroup>();
            var fade = new SerializedObject(row.gameObject.AddComponent<BackpackBarFade>());
            fade.FindProperty("_row").objectReferenceValue = row;
            fade.FindProperty("_group").objectReferenceValue = group;
            fade.FindProperty("_camera").objectReferenceValue = camera;
            fade.FindProperty("_overlapAlpha").floatValue = 0.35f;
            fade.FindProperty("_fadeSeconds").floatValue = 0.15f;
            fade.ApplyModifiedPropertiesWithoutUndo();
            BackpackBar bar = canvasObject.AddComponent<BackpackBar>();
            SetReference(bar, "_backpack", backpack);
            SetReference(bar, "_row", row);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            SetReference(bar, "_font", font);
            if (font == null || !font.HasCharacter('怪') || !font.HasCharacter('肉') ||
                !font.HasCharacter('蘑') || !font.HasCharacter('菇') || !font.HasCharacter('空'))
                Debug.LogError("Backpack font cannot display the required Chinese characters.");
            AssetDatabase.SaveAssets();
            return row;
        }

        internal static void CreatePlayerHealthBar(Transform canvas, PlayerHealth health)
        {
            RectTransform row = new GameObject("Player Health Row", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(canvas, false);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0f, 1f);
            row.sizeDelta = Vector2.zero;
            PlayerHealthBar bar = row.gameObject.AddComponent<PlayerHealthBar>();
            SetReference(bar, "_health", health);
        }

        internal static void CreateTruckHealthBar(Transform canvas, TruckHealth health, PurifyGoal goal, RunController run)
        {
            RectTransform rect = UiRect("Truck Health Bar", canvas, Vector2.zero, Vector2.zero);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.gameObject.AddComponent<Image>().raycastTarget = false;

            Image fill = UiRect("Fill", rect, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.raycastTarget = false;

            Text label = UiRect("Health Value", rect, Vector2.zero, Vector2.zero).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;

            TruckHealthBar bar = rect.gameObject.AddComponent<TruckHealthBar>();
            SetReference(bar, "_health", health);
            SetReference(bar, "_fill", fill);
            SetReference(bar, "_label", label);

            Text progress = UiText("Purify Progress", rect, new Vector2(0f, 28f), Vector2.zero, label.fontSize);
            progress.rectTransform.anchorMin = Vector2.zero;
            progress.rectTransform.anchorMax = Vector2.right;
            progress.rectTransform.pivot = new Vector2(0.5f, 1f);
            PurifyProgressLabel display = progress.gameObject.AddComponent<PurifyProgressLabel>();
            SetReference(display, "_goal", goal);
            SetReference(display, "_healthLabel", label);
            SetReference(display, "_run", run);

            Text coins = UiText("Coin Label", progress.transform, progress.rectTransform.sizeDelta, Vector2.zero, label.fontSize);
            coins.rectTransform.anchorMin = Vector2.zero;
            coins.rectTransform.anchorMax = Vector2.right;
            coins.rectTransform.pivot = new Vector2(0.5f, 1f);
            CoinLabel coinLabel = coins.gameObject.AddComponent<CoinLabel>();
            SetReference(coinLabel, "_coins", run.GetComponent<RunCoins>());
            SetReference(coinLabel, "_healthLabel", label);
        }

        internal static RouteMapView CreateRouteMap(Transform canvas)
        {
            RectTransform overlay = UiRect("Route Map Overlay", canvas, Vector2.zero, Vector2.zero);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            Image background = overlay.gameObject.AddComponent<Image>();
            background.color = new Color(0.035f, 0.065f, 0.12f, 0.92f);
            background.raycastTarget = false;

            Text title = UiText("Title", overlay, new Vector2(480f, 64f), new Vector2(0f, -54f), 44);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.text = "选择下一站";
            Text progress = UiText("Station Count", overlay, new Vector2(480f, 40f), new Vector2(0f, -106f), 24);
            progress.rectTransform.anchorMin = progress.rectTransform.anchorMax = title.rectTransform.anchorMin;
            RectTransform graph = UiRect("Route", overlay, new Vector2(0f, -144f), new Vector2(0f, -60f));
            graph.anchorMin = new Vector2(0.06f, 0f);
            graph.anchorMax = new Vector2(0.94f, 1f);
            overlay.gameObject.SetActive(false);

            RouteMapView view = canvas.gameObject.AddComponent<RouteMapView>();
            SetReference(view, "_overlay", overlay.gameObject);
            SetReference(view, "_progress", progress);
            SetReference(view, "_graph", graph);
            return view;
        }

        internal static void CreateGameOverScreen(Transform canvas, TruckHealth health,
            PlayerInputReader playerInput, InputActionAsset controls, RunController run, RunCoins runCoins)
        {
            RectTransform overlay = UiRect("Game Over Overlay", canvas, Vector2.zero, Vector2.zero);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

            Text title = UiText("Defeat", overlay, new Vector2(480f, 100f), new Vector2(0f, 82f), 72);
            Text coins = UiText("Run Coins", overlay, new Vector2(480f, 54f), Vector2.zero, 30);
            Text hint = UiText("Restart Hint", overlay, new Vector2(480f, 54f), new Vector2(0f, -60f), 32);
            overlay.gameObject.SetActive(false);

            GameOverScreen screen = canvas.gameObject.AddComponent<GameOverScreen>();
            SetReference(screen, "_health", health);
            SetReference(screen, "_run", run);
            SetReference(screen, "_runCoins", runCoins);
            SetReference(screen, "_title", title);
            SetReference(screen, "_coins", coins);
            SetReference(screen, "_hint", hint);
            SetReference(screen, "_playerInput", playerInput);
            SetReference(screen, "_controls", controls);
            SetReference(screen, "_overlay", overlay.gameObject);
        }

        internal static RectTransform UiRect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.sizeDelta = size; rect.anchoredPosition = position; return rect;
        }
        internal static Text UiText(string name, Transform parent, Vector2 size, Vector2 position, int fontSize)
        {
            Text text = UiRect(name, parent, size, position).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter; text.color = Color.white; text.raycastTarget = false; return text;
        }
    }
}

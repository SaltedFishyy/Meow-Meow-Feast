using System.IO;
using MMF.Cooking;
using MMF.Player;
using MMF.Data;
using MMF.UI;
using MMF.Truck;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypeCooking
    {
        internal static void CreateFrying(Sprite sprite, PlayerBackpack backpack, TruckArea truck, RectTransform backpackRow, Camera camera)
        {
            ItemDefinition meat = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root + "/Data/Items/MonsterMeat.asset");
            ItemDefinition mushroom = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root + "/Data/Items/Mushroom.asset");
            ItemDefinition friedMeat = PrototypeItems.LoadItem("FriedMonsterMeat", "煎怪肉", meat.Color * new Color(0.65f, 0.65f, 0.65f, 1f), PrototypeDishes.FriedMeat());
            ItemDefinition friedMushroom = PrototypeItems.LoadItem("FriedMushroom", "煎蘑菇", mushroom.Color * new Color(0.65f, 0.65f, 0.65f, 1f), PrototypeDishes.FriedMushroom());
            PrototypeDishes.CreateSoups(meat, mushroom);
            ItemDefinition burnt = PrototypeItems.LoadItem("Burnt", "焦土", new Color(0.15f, 0.08f, 0.04f));
            // Only set defaults on raw definitions; keep subsequent Inspector tuning.
            if (meat.FryingResult == null) SetReference(meat, "_fryingResult", friedMeat);
            if (mushroom.FryingResult == null) SetReference(mushroom, "_fryingResult", friedMushroom);
            Color stationColor = new Color(0.25f, 0.27f, 0.3f);
            CookStation station = CreateStation("Frying", sprite, truck, burnt, stationColor, CookStation.StartCorner.TopLeft);
            PlayerInteractor interactor = backpack.GetComponent<PlayerInteractor>();
            PanCooking panCooking = station.gameObject.AddComponent<PanCooking>();
            SetReference(panCooking, "_station", station);
            SetReference(panCooking, "_tuning", LoadOrCreateTuning<CookingTuning>("CookingTuning"));
            var drag = backpack.gameObject.AddComponent<PanDragInput>();
            SetReference(drag, "_pan", panCooking);
            CreateViews<PanCookingView>("Pan", station, backpack, camera, backpackRow, drag,
                new Color(0.3f, 0.32f, 0.35f), (view, rect, food) =>
                {
                    Text flipHint = PrototypeHud.UiText("Flip Hint", rect, new Vector2(90f, 52f), new Vector2(91f, 48f), 32);
                    flipHint.text = "翻！";
                    SetReference(view, "_pan", panCooking);
                    SetReference(view, "_flipHint", flipHint);
                });
            SetReference(interactor, "_truck", truck);
            var preview = new GameObject("Placement Preview").AddComponent<UnityEngine.Rendering.SortingGroup>();
            preview.sortingOrder = 1;
            SpriteRenderer shadow = CreateSprite("Placement Shadow", sprite,
                new Color(stationColor.r, stationColor.g, stationColor.b, 0.5f), 0);
            SpriteRenderer failure = CreateSprite("Placement Failure", LoadMark(false), Color.red, 1);
            shadow.transform.SetParent(preview.transform, false);
            failure.transform.SetParent(preview.transform, false);
            shadow.enabled = false; failure.enabled = false;
            SetReference(interactor, "_placementShadow", shadow);
            SetReference(interactor, "_placementFailure", failure);
            AssetDatabase.SaveAssets();
        }

        internal static CookStation CreateStation(string name, Sprite sprite, TruckArea truck, ItemDefinition burnt,
            Color stationColor, CookStation.StartCorner corner)
        {
            const float height = 0.5f;
            GameObject root = new GameObject(name + " Station");
            root.transform.position = corner == CookStation.StartCorner.BottomLeft
                ? truck.BottomLeftCell(Vector2.one) : truck.TopLeftCell(Vector2.one);
            root.AddComponent<BoxCollider2D>().size = Vector2.one;
            Sprite card = PrototypeFurniture.LoadCard(name + "Station", Vector2.one, height);
            var visual = PrototypeFurniture.Create(root.transform, Vector2.one, height, card, stationColor);
            CookStation station = root.AddComponent<CookStation>();
            using var data = new SerializedObject(station);
            data.FindProperty("_startCorner").enumValueIndex = (int)corner;
            data.ApplyModifiedPropertiesWithoutUndo();
            SetReference(station, "_tuning", LoadOrCreateTuning<CookingTuning>("CookingTuning"));
            SetReference(station, "_truck", truck);
            SpriteRenderer food = CreateSprite("Pan Contents", sprite, Color.white, 4);
            food.transform.SetParent(visual.Surface, false); food.transform.localScale = Vector3.one * 0.4f;
            food.enabled = false; SetReference(station, "_food", food); SetReference(station, "_burntItem", burnt);

            return station;
        }

        internal static void CreateViews<T>(string name, CookStation station, PlayerBackpack backpack, Camera camera,
            RectTransform backpackRow, StationDragInput drag, Color panColor, System.Action<T, RectTransform, Image> configure)
            where T : StationView
        {
            Sprite panSprite = LoadMark(true);
            RectTransform rect = PrototypeHud.UiRect(name + " Cooking Canvas", station.transform, new Vector2(300f, 300f), Vector2.zero);
            Canvas canvas = rect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            canvas.sortingOrder = 50;
            CanvasScaler scaler = rect.gameObject.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 4f;

            T worldView = CreateView(configure, panColor, station, backpack, backpackRow,
                canvas, rect, rect, panSprite);

            Canvas overlay = backpackRow.parent.GetComponent<Canvas>();
            RectTransform panel = PrototypeHud.UiRect("Right " + name + " Panel", overlay.transform, Vector2.zero, Vector2.zero);
            panel.anchorMin = new Vector2(2f / 3f, 0f);
            panel.anchorMax = Vector2.one;
            panel.SetAsFirstSibling();
            Image background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(0.12f, 0.13f, 0.15f);
            background.raycastTarget = false;
            RectTransform rightPan = PrototypeHud.UiRect("Right " + name, panel, rect.sizeDelta, Vector2.zero);
            rightPan.localScale = Vector3.one * (280f / rect.sizeDelta.x);
            T rightView = CreateView(configure, panColor, station, backpack, backpackRow,
                overlay, panel, rightPan, panSprite);

            Image dragIcon = PrototypeHud.UiRect(name + " Drag Icon", backpackRow.parent,
                new Vector2(24f, 24f), Vector2.zero).gameObject.AddComponent<Image>();
            dragIcon.raycastTarget = false;
            dragIcon.enabled = false;

            PlayerInputReader input = backpack.GetComponent<PlayerInputReader>();
            SetReference(drag, "_input", input);
            SetReference(drag, "_backpack", backpack);
            SetReference(drag, "_bar", backpackRow.parent.GetComponent<BackpackBar>());
            SetReference(drag, "_worldView", worldView);
            SetReference(drag, "_rightView", rightView);
            SetReference(drag, "_icon", dragIcon);
        }

        private static T CreateView<T>(System.Action<T, RectTransform, Image> configure, Color panColor, CookStation station,
            PlayerBackpack backpack, RectTransform backpackRow, Canvas canvas, RectTransform hitRect,
            RectTransform rect, Sprite panSprite) where T : StationView
        {
            Image pan = rect.gameObject.AddComponent<Image>();
            pan.sprite = panSprite;
            pan.color = panColor;

            Sprite disk = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            RectTransform ring = PrototypeHud.UiRect("Cooking Progress", rect, new Vector2(158f, 158f), Vector2.zero);
            Image progress = ring.gameObject.AddComponent<Image>();
            progress.sprite = disk;
            progress.color = new Color(0.98f, 0.79f, 0.34f);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Radial360;
            progress.fillOrigin = (int)Image.Origin360.Top;
            Image center = PrototypeHud.UiRect("Ring Center", ring, new Vector2(136f, 136f), Vector2.zero).gameObject.AddComponent<Image>();
            center.sprite = disk;
            center.color = panColor;
            progress.raycastTarget = center.raycastTarget = false;

            Image food = PrototypeHud.UiRect("Food", rect, new Vector2(88f, 88f), Vector2.zero).gameObject.AddComponent<Image>();
            T view = station.gameObject.AddComponent<T>();
            configure(view, rect, food);

            Image[] smoke = new Image[3];
            for (int i = 0; i < smoke.Length; i++)
            {
                RectTransform smokeRect = PrototypeHud.UiRect("Smoke " + (i + 1), rect, new Vector2(16f, 16f), Vector2.zero);
                smoke[i] = smokeRect.gameObject.AddComponent<Image>();
                smoke[i].raycastTarget = false;
            }

            SetReference(view, "_station", station);
            SetReference(view, "_player", backpack.transform);
            SetReference(view, "_tuning", LoadOrCreateTuning<CookingTuning>("CookingTuning"));
            SetReference(view, "_canvas", canvas);
            SetReference(view, "_hitRect", hitRect);
            SetReference(view, "_panRect", rect);
            SetReference(view, "_backpackRow", backpackRow);
            SetReference(view, "_food", food);
            SetReference(view, "_progressRing", ring);
            SetReference(view, "_progress", progress);
            SerializedObject viewData = new SerializedObject(view);
            SerializedProperty particles = viewData.FindProperty("_smoke");
            particles.arraySize = smoke.Length;
            for (int i = 0; i < smoke.Length; i++)
                particles.GetArrayElementAtIndex(i).objectReferenceValue = smoke[i];
            viewData.ApplyModifiedPropertiesWithoutUndo();
            hitRect.gameObject.SetActive(false);
            return view;
        }

        internal static Sprite LoadMark(bool pan)
        {
            string path = Root + "/Art/Placeholder/" + (pan ? "Pan" : "Failure") + ".png";
            if (!File.Exists(path))
            {
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                try
                {
                    var pixels = new Color32[size * size];
                    for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - (size - 1) * 0.5f, dy = y - (size - 1) * 0.5f;
                        bool visible = pan ? dx * dx + dy * dy <= 30f * 30f :
                            (Mathf.Abs(dx - dy) <= 5f || Mathf.Abs(dx + dy) <= 5f) && Mathf.Abs(dx) < 27f && Mathf.Abs(dy) < 27f;
                        pixels[y * size + x] = visible ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                    }
                    texture.SetPixels32(pixels); texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG());
                }
                finally { Object.DestroyImmediate(texture); }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}

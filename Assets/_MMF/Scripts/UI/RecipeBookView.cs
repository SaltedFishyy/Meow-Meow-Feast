using System.Collections.Generic;
using MMF.Data;
using MMF.Player;
using MMF.Run;
using MMF.Truck;
using UnityEngine;
using UnityEngine.UI;
using Entry = MMF.Data.RecipeBookTuning.Entry;
using Station = MMF.Data.RecipeBookTuning.Station;

namespace MMF.UI
{
    /// <summary>Non-interactive recipe list on the backpack canvas.</summary>
    public sealed class RecipeBookView : MonoBehaviour
    {
        [SerializeField] private RecipeBook _book = null;
        [SerializeField] private PlayerInputReader _input = null;
        [SerializeField] private TruckHealth _health = null;
        [SerializeField] private RescueGoal _goal = null;
        [SerializeField] private SpeciesDefinition[] _species = null;

        private Font _font;
        private RectTransform _panel;
        private const float FlashSeconds = 0.5f;
        private readonly Dictionary<ItemDefinition, float> _flashUntil = new();

        private void Awake() => _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        private void OnEnable()
        {
            _input.RecipeBookToggled += Toggle;
            _health.Destroyed += EndRun;
            _goal.Completed += EndRun;
            _goal.Failed += EndRun;
        }

        private void OnDisable()
        {
            _input.RecipeBookToggled -= Toggle;
            _health.Destroyed -= EndRun;
            _goal.Completed -= EndRun;
            _goal.Failed -= EndRun;
            Close();
        }

        private void EndRun() => enabled = false;

        private void Toggle()
        {
            if (_panel != null)
            {
                Close();
                return;
            }

            _book.Discovered += OnDiscovery;
            _book.FavoriteRecorded += OnFavorite;
            _book.Cleared += Draw;
            Draw();
        }

        private void Close()
        {
            _book.Discovered -= OnDiscovery;
            _book.FavoriteRecorded -= OnFavorite;
            _book.Cleared -= Draw;
            _flashUntil.Clear();
            RemovePanel();
        }

        private void OnDiscovery(ItemDefinition item)
        {
            _flashUntil[item] = Time.time + FlashSeconds;
            Draw();
        }
        private void OnFavorite(ItemDefinition item, SpeciesDefinition species) => Draw();

        private void RemovePanel()
        {
            if (_panel == null) return;
            _panel.gameObject.SetActive(false);
            Destroy(_panel.gameObject);
            _panel = null;
        }

        private void Draw()
        {
            RemovePanel();
            _panel = Rect("Recipes", transform, 0f, 0f, 0f, 1f);
            _panel.offsetMin = new Vector2(20f, 104f);
            _panel.offsetMax = new Vector2(376f, -50f);

            var entries = new List<Entry>(_book.Entries);
            for (int i = 0; i < entries.Count; i++)
            {
                float height = 1f / entries.Count;
                var row = Rect("Recipe", _panel, 0f, 1f - (i + 0.98f) * height, 1f, 1f - i * height);
                DrawRow(row, entries[i]);
            }
        }

        private void DrawRow(RectTransform row, Entry entry)
        {
            bool known = _book.IsDiscovered(entry.Result);
            Paint(row, known ? new Color(0.16f, 0.19f, 0.23f, 0.96f) : new Color(0.06f, 0.07f, 0.1f, 0.92f));
            if (!known)
            {
                Label(row, "？？？", 0.04f, 0.5f, 0.96f, 0.88f, 22);
                Label(row, Hint(entry.Pot, entry.Ingredients.Count, entry.IsStew), 0.04f, 0.1f, 0.96f, 0.5f, 18);
                return;
            }

            if (_flashUntil.TryGetValue(entry.Result, out float end) && end > Time.time)
            {
                float remaining = end - Time.time;
                var flash = Paint(Rect("Flash", row, 0f, 0f, 1f, 1f), new Color(1f, 0.84f, 0.4f, 0.45f));
                flash.canvasRenderer.SetAlpha(remaining / FlashSeconds);
                flash.CrossFadeAlpha(0f, remaining, false);
            }

            var dish = entry.Result.Dish;
            Label(row, dish.DisplayName, 0.04f, 0.64f, 0.44f, 0.96f, 22);
            if (entry.IsStew)
                Label(row, "其他搭配", 0.45f, 0.64f, 0.76f, 0.96f, 17);
            else
            {
                float step = Mathf.Min(0.08f, 0.31f / entry.Ingredients.Count);
                for (int i = 0; i < entry.Ingredients.Count; i++)
                {
                    float x = 0.45f + step * i;
                    Paint(Rect("Ingredient", row, x, 0.71f, x + step * 0.72f, 0.89f), entry.Ingredients[i].Color);
                }
            }

            string kind = dish.Kind == DishDefinition.DishKind.Snack ? "小食" : "主餐";
            Label(row, $"{PotName(entry.Pot)} · {kind}", 0.04f, 0.34f, 0.76f, 0.64f, 18);
            Label(row, Effect(dish.PauseSeconds, dish.ProgressGain), 0.04f, 0.04f, 0.96f, 0.34f, 18);

            float right = 0.98f;
            foreach (var species in _species)
            {
                if (!_book.Likes(entry.Result, species)) continue;
                var icon = Paint(Rect("Favorite", row, right - 0.1f, 0.4f, right, 0.95f), species.Color);
                icon.sprite = species.Sprite;
                icon.preserveAspect = true;
                right -= 0.11f;
            }
        }

        private static string PotName(Station pot) => pot == Station.Pan ? "煎锅" : "汤锅";

        /// <summary>Reveal only the station and ingredient count for an unknown dish.</summary>
        public static string Hint(Station pot, int count, bool stew) =>
            stew ? "汤锅 · 随便放" : $"{PotName(pot)} · {count} 样";

        /// <summary>Omit effects with zero magnitude.</summary>
        public static string Effect(float seconds, float gain)
        {
            string pause = seconds > 0f ? $"停住 {seconds} 秒" : "";
            if (gain <= 0f) return pause;
            return pause + (pause.Length == 0 ? "" : " · ") + $"进度 +{gain}";
        }

        private static RectTransform Rect(string title, Transform parent, float left, float bottom, float right, float top)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image Paint(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        private void Label(Transform row, string value, float left, float bottom, float right, float top, int size)
        {
            if (value.Length == 0) return;
            var label = Rect("Label", row, left, bottom, right, top).gameObject.AddComponent<Text>();
            label.raycastTarget = false;
            label.font = _font;
            label.alignment = TextAnchor.MiddleLeft;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 1;
            label.resizeTextMaxSize = size;
            label.fontSize = size;
            label.text = value;
        }
    }
}

using MMF.Data;
using MMF.Player;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Displays the selected slot within the camera's original bottom inset.</summary>
    public sealed class HeldSlotView : MonoBehaviour
    {
        [SerializeField] private PlayerBackpack _backpack = null;
        [SerializeField] private Font _font = null;
        private SlotDisplay _slot;

        private void Start()
        {
            _slot = new SlotDisplay((RectTransform)transform, _font);
            _backpack.ContentsChanged += Refresh;
            _backpack.SelectionChanged += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            int index = _backpack.Model.SelectedSlot;
            _slot.Show(_backpack.ItemAt(index), _backpack.Model.CountAt(index), true, "空手");
        }

        private void OnDestroy()
        {
            if (_backpack == null) return;
            _backpack.ContentsChanged -= Refresh;
            _backpack.SelectionChanged -= Refresh;
        }
    }

    internal sealed class SlotDisplay
    {
        internal readonly RectTransform Rect;
        private readonly Image _border;
        private readonly Image _swatch;
        private readonly Text _name;
        private readonly Text _count;

        internal SlotDisplay(RectTransform rect, Font font)
        {
            Rect = rect;
            _border = rect.gameObject.AddComponent<Image>();
            var fill = Child("Fill", rect.sizeDelta - Vector2.one * 4f, Vector2.zero);
            fill.gameObject.AddComponent<Image>().color = new Color(0.19f, 0.21f, 0.25f);
            float top = rect.sizeDelta.y * 0.5f - 17f;
            _swatch = Child("Color", new Vector2(18f, 18f), new Vector2(-14f, top)).gameObject.AddComponent<Image>();
            _count = Label("Count", font, new Vector2(40f, 24f), new Vector2(14f, top));
            _name = Label("Name", font, new Vector2(rect.sizeDelta.x - 8f, 38f), new Vector2(0f, -13f));
        }

        private RectTransform Child(string name, Vector2 size, Vector2 position)
        {
            var child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(Rect, false);
            child.sizeDelta = size;
            child.anchoredPosition = position;
            return child;
        }

        private Text Label(string name, Font font, Vector2 size, Vector2 position)
        {
            var text = Child(name, size, position).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = 16;
            text.alignment = TextAnchor.MiddleCenter;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        internal void Show(ItemDefinition item, int count, bool selected, string empty)
        {
            _border.color = selected ? new Color(1f, 0.8f, 0.25f) : new Color(0.31f, 0.34f, 0.4f);
            _swatch.enabled = item != null;
            if (item != null) _swatch.color = item.Color;
            _name.text = item != null ? item.DisplayName : empty;
            _name.rectTransform.anchoredPosition = item != null ? new Vector2(0f, -13f) : Vector2.zero;
            _count.text = item != null ? "×" + count : "";
        }
    }
}

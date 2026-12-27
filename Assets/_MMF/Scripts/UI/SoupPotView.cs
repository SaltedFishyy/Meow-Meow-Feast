using MMF.Cooking;
using UnityEngine;
using UnityEngine.UI;
using CookingState = MMF.Cooking.SoupPotModel.CookingState;

namespace MMF.UI
{
    /// <summary>Shows ingredients in motion, cooking progress and the finished soup.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class SoupPotView : StationView
    {
        [SerializeField] private SoupPot _pot = null;
        [SerializeField] private RectTransform _progressRing = null;
        [SerializeField] private Image _progress = null;
        [SerializeField] private Image[] _blocks = null;
        [SerializeField] private Text _hint = null;
        [SerializeField] private Text _dish = null;
        private float _angle;

        private void Update()
        {
            if (!UpdateVisibility()) return;

            bool cooking = _pot.State == CookingState.Cooking;
            bool ready = _pot.State == CookingState.Ready;
            bool warning = ready && _pot.WarningElapsed >= 0f;
            if (_progressRing.gameObject.activeSelf != cooking)
                _progressRing.gameObject.SetActive(cooking);
            _progress.fillAmount = _pot.Progress;
            _hint.text = cooking ? "画圈搅拌" : ready ? "拖回背包" : "";
            _dish.text = ready ? _pot.Item.DisplayName : "";
            UpdateSmoke(warning, _pot.WarningElapsed);

            Food.enabled = _pot.Item != null;
            UpdateIngredients();
            if (!Food.enabled) return;

            // Keep one drag target for all ingredients. The drag icon uses its RGB.
            Color color = _pot.Item.Color;
            if (cooking) color.a = 0f;
            if (warning)
                color = Color.Lerp(color, Color.red, 0.5f + 0.5f * Mathf.Sin(_pot.WarningElapsed * 6f * Mathf.PI));
            Food.color = color;
        }

        private void UpdateIngredients()
        {
            int count = Mathf.Min(_blocks.Length, _pot.Ingredients.Count);
            _angle = count == 0 ? 0f : Mathf.Repeat(_angle + _pot.StirTurnsPerSecond * Time.deltaTime, 1f);
            for (int i = 0; i < _blocks.Length; i++)
            {
                Image block = _blocks[i];
                block.enabled = i < count;
                if (!block.enabled) continue;

                float angle = (_angle + (float)i / count) * 2f * Mathf.PI;
                block.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 36f;
                block.color = _pot.Ingredients[_pot.Ingredients.Count - count + i].Color;
            }
        }
    }
}

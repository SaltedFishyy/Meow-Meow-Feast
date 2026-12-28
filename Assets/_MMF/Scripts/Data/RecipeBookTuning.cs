using System.Collections.Generic;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Recipes are derived from the same items used by both stations.</summary>
    [TuningGroup("菜谱本", 22)]
    public sealed class RecipeBookTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("能煎的食材")] private List<ItemDefinition> _fryable = new();
        [SerializeField, TuningLabel("新菜谱提示秒数"), Min(0f)] private float _noticeSeconds = 2f;

        public float NoticeSeconds => _noticeSeconds;

        public enum Station { Pan, SoupPot }

        public readonly struct Entry
        {
            public readonly ItemDefinition Result;
            public readonly Station Pot;
            public readonly IReadOnlyList<ItemDefinition> Ingredients;
            public readonly bool IsStew;

            internal Entry(ItemDefinition result, Station pot, IReadOnlyList<ItemDefinition> ingredients, bool stew = false)
            {
                Result = result;
                Pot = pot;
                Ingredients = ingredients;
                IsStew = stew;
            }
        }

        /// <summary>Reads current tuning in display order.</summary>
        public IEnumerable<Entry> Entries(SoupTuning soup)
        {
            foreach (var item in _fryable)
                if (item != null && item.FryingResult != null)
                    yield return new Entry(item.FryingResult, Station.Pan, new[] { item });

            foreach (var item in soup.Soups)
                if (item != null && item.Dish != null)
                    yield return new Entry(item, Station.SoupPot, item.Dish.Ingredients);

            if (soup.Stew != null)
                yield return new Entry(soup.Stew, Station.SoupPot, System.Array.Empty<ItemDefinition>(), true);
        }
    }
}

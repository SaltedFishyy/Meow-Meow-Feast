using MMF.Combat;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Appearance, preferences and relative spawn weight of a customer species.</summary>
    [TuningGroup("种族", 21)]
    public sealed class SpeciesDefinition : ScriptableObject
    {
        [SerializeField, TuningLabel("名字")] private string _displayName = "";
        [SerializeField, TuningLabel("颜色（下次出生生效）")] private Color _color = Color.white;
        [SerializeField, TuningLabel("样子（下次出生生效）")] private Sprite _sprite = null;
        [SerializeField, TuningLabel("已经知道时的图标")] private Sprite _knownIcon = null;
        [SerializeField, TuningLabel("出现比重"), Min(0f)] private float _weight = 1f;
        [SerializeField, TuningLabel("喜欢的标签")] private DishDefinition.Tags _favoriteTags = DishDefinition.Tags.None;

        [SerializeField, TuningLabel("主要在哪")] private CustomerWander.Area _mainArea = CustomerWander.Area.Everywhere;
        [SerializeField, HideInInspector] private bool _areaInitialized = false;

        /// <summary>Preferred roaming region for new customers.</summary>
        public CustomerWander.Area MainArea => _areaInitialized ? _mainArea : CustomerWander.Area.Everywhere;

        public string DisplayName => _displayName;
        public Color Color => _color;
        public Sprite Sprite => _sprite;

        /// <summary>Preference shown once discovered this run.</summary>
        public Sprite KnownIcon => _knownIcon;

        /// <summary>Whether the dish has at least one preferred tag.</summary>
        public bool Likes(DishDefinition dish) => dish != null && (_favoriteTags & dish.DishTags) != 0;

        /// <summary>Maps a sample in [0, 1] to a species, using equal shares if all weights are zero.</summary>
        public static SpeciesDefinition Pick(SpeciesDefinition[] species, float sample)
        {
            if (species == null) return null;
            double total = 0;
            int count = 0;
            foreach (var entry in species)
            {
                if (entry == null) continue;
                total += Mathf.Max(0f, entry._weight);
                count++;
            }

            double remaining = sample * (total > 0 ? total : count);
            SpeciesDefinition last = null;
            foreach (var entry in species)
            {
                if (entry == null) continue;
                float weight = total > 0 ? entry._weight : 1f;
                if (weight <= 0f) continue;
                last = entry;
                remaining -= weight;
                if (remaining < 0) return entry;
            }
            return last; // Random.value can include 1.
        }
    }
}

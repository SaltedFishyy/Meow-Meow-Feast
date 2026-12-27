using MMF.Combat;
using MMF.Data;
using MMF.UI;
using UnityEngine;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class PrototypeIndicators
    {
        internal static void Create(RectTransform backpack, Camera camera, Transform truck)
        {
            Transform canvas = backpack.parent;
            var indicators = canvas.gameObject.AddComponent<CustomerIndicators>();
            SetReference(indicators, "_view", camera);
            SetReference(indicators, "_truck", truck);
            SetReference(indicators, "_spawner", Object.FindAnyObjectByType<CustomerSpawner>());
            SetReference(indicators, "_tuning", LoadOrCreateTuning<IndicatorTuning>("IndicatorTuning"));
            SetReference(indicators, "_world", LoadOrCreateTuning<CustomerWorldTuning>("CustomerWorldTuning"));
            SetReference(indicators, "_circle", PrototypeScent.ScentSprite());
            SetReference(indicators, "_backpack", backpack);
            SetReference(indicators, "_health", canvas.Find("Player Health Row"));
            SetReference(indicators, "_bar", canvas.Find("Truck Health Bar"));
            SetReference(indicators, "_notice", canvas.Find("Truck Health Bar/Mission Progress/Wave Notice"));
            SetReference(indicators, "_overlay", canvas.Find("Game Over Overlay").gameObject);
        }
    }
}

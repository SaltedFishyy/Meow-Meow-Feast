using MMF.Cooking;
using MMF.Core;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Upright leaves grow, then show one fruit or an extra fruit at full yield.</summary>
    public sealed class CropView : MonoBehaviour
    {
        private CropPlant _plant;
        private CropPlant.Stage _stage;
        private Transform _leaves;
        private SpriteRenderer _fruit;
        private SpriteRenderer _extra;

        internal void Initialize(CropPlant plant, Sprite circle)
        {
            _plant = plant;
            var body = UprightVisual.Create(transform, "Leaves", circle, new Color(.18f, .5f, .19f), circle);
            _leaves = body.transform;
            Leaf("Left", -.28f, 32f);
            Leaf("Right", .28f, -32f);
            _fruit = Part("Fruit", new Vector2(0, .25f), plant.Item.Color);
            _extra = Part("Bonus", new Vector2(.24f, .03f), plant.Item.Color);
            Refresh();

            void Leaf(string label, float x, float angle)
            {
                var leaf = Part(label, new Vector2(x, 0), new Color(.42f, .76f, .25f));
                leaf.transform.localScale = new Vector3(.66f, .44f, 1f);
                leaf.transform.localRotation = Quaternion.Euler(0, 0, -angle);
            }

            SpriteRenderer Part(string label, Vector2 position, Color color)
            {
                var part = new GameObject(label).AddComponent<SpriteRenderer>();
                part.transform.SetParent(_leaves, false);
                part.transform.localPosition = position;
                part.transform.localScale = Vector3.one * .55f;
                part.sprite = circle;
                part.color = color;
                part.sortingOrder = body.sortingOrder + _leaves.childCount;
                return part;
            }
        }

        private void Update()
        {
            if (_plant.StageAt(Time.timeAsDouble) != _stage) Refresh();
        }

        private void Refresh()
        {
            _stage = _plant.StageAt(Time.timeAsDouble);
            _fruit.enabled = _stage >= CropPlant.Stage.Ripe;
            _extra.enabled = _stage == CropPlant.Stage.Abundant;
            _leaves.localScale = Vector3.one * (_stage == CropPlant.Stage.Seedling ? .25f :
                _stage == CropPlant.Stage.Growing ? .42f : .62f);
        }
    }
}

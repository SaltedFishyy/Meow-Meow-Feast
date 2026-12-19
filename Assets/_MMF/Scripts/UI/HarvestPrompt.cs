using MMF.Cooking;
using MMF.Player;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Shows the targeted crop, stage, yield and hold progress beside the plant.</summary>
    public sealed class HarvestPrompt : MonoBehaviour
    {
        [SerializeField] private PlayerHarvest _player;
        private Camera _camera;
        private RectTransform _panel;
        private Text _label;
        private Image _progress;
        private CropPlant _shown;
        private CropPlant.Stage _stage;
        private int _yield;
        private bool _hold;

        private void Awake()
        {
            _camera = Camera.main;
            var panel = Element<Image>("Harvest", transform, new Vector2(182, 34));
            panel.color = new Color(.09f, .08f, .14f, .9f);
            _panel = panel.rectTransform;
            _label = Element<Text>("Action", _panel, _panel.sizeDelta);
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.alignment = TextAnchor.MiddleCenter;
            _label.fontSize = 16;
            _progress = Element<Image>("Progress", _panel, new Vector2(182, 4));
            _progress.color = new Color(.56f, .95f, .35f);
            _progress.rectTransform.pivot = new Vector2(0f, .5f);
            _progress.rectTransform.anchoredPosition = new Vector2(-91f, -15f);
            _panel.gameObject.SetActive(false);
        }

        private static T Element<T>(string label, Transform parent, Vector2 size) where T : Graphic
        {
            var element = new GameObject(label, typeof(RectTransform)).AddComponent<T>();
            element.rectTransform.SetParent(parent, false);
            element.rectTransform.sizeDelta = size;
            element.raycastTarget = false;
            return element;
        }

        private void LateUpdate()
        {
            var plant = _player.Nearby;
            if (plant == null)
            {
                if (_shown != null) _panel.gameObject.SetActive(false);
                _shown = null;
                return;
            }

            var stage = plant.StageAt(Time.timeAsDouble);
            int yield = plant.YieldAt(Time.timeAsDouble);
            bool hold = plant.HoldSeconds > 0f;
            if (_shown != plant || _stage != stage || _yield != yield || _hold != hold)
            {
                _shown = plant;
                _stage = stage;
                _yield = yield;
                _hold = hold;
                string name = plant.Item.DisplayName;
                string action = hold ? "长按 E" : "按 E";
                string state = stage == CropPlant.Stage.Abundant ? "丰收" : "成熟";
                _label.text = yield > 0 ? $"{action}  {name} ×{yield}  {state}"
                    : name + (stage == CropPlant.Stage.Seedling ? "  幼苗" : "  生长中");
                _panel.gameObject.SetActive(true);
            }
            _progress.rectTransform.localScale = new Vector3(_player.Progress, 1f, 1f);
            _panel.position = _camera.WorldToScreenPoint(plant.Position) + Vector3.up * (Screen.height * .075f);
        }
    }
}

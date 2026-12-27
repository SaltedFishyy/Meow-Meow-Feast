using MMF.Cooking;
using MMF.Data;
using UnityEngine;
using UnityEngine.UI;
using CookingState = MMF.Cooking.PanCookingModel.CookingState;

namespace MMF.UI
{
    /// <summary>Displays the station's pan and its cooking cues in world or screen space.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class PanCookingView : StationView
    {
        [SerializeField] private PanCooking _pan = null;
        [SerializeField] private RectTransform _progressRing = null;
        [SerializeField] private Image _progress = null;
        [SerializeField] private Text _flipHint = null;
        [SerializeField] private Image[] _smoke = null;
        [SerializeField, Min(0f)] private float _pulseFrequency = 3f;
        [SerializeField, Range(0f, 1f)] private float _pulseAmount = 0.15f;
        [SerializeField] private Color _warningColor = Color.red;
        [SerializeField] private Color _smokeColor = new Color(0.72f, 0.72f, 0.72f, 0.8f);
        [SerializeField, Min(0f)] private float _smokeCyclesPerSecond = 1.2f;
        [SerializeField] private Vector2 _smokeRise = new Vector2(0f, 100f);
        [SerializeField] private float _smokeSpacing = 22f;

        private CookingState _state;
        private ItemDefinition _flippingItem;
        private bool _finalFlip;
        private float _flipStarted;

        private void Start()
        {
            _state = _pan.State;
            _pan.StateChanged += OnStateChanged;
            _pan.Flipped += OnFlipped;
        }

        private void OnDestroy()
        {
            _pan.StateChanged -= OnStateChanged;
            _pan.Flipped -= OnFlipped;
        }

        private void OnStateChanged()
        {
            _state = _pan.State;
            if (_state != CookingState.ReadySecond && !(_state == CookingState.Holding && _finalFlip))
                _flippingItem = null;
        }

        private void OnFlipped(ItemDefinition item, bool finalFlip)
        {
            _flippingItem = item;
            _finalFlip = finalFlip;
            _flipStarted = Time.time;
        }

        private void Update()
        {
            float flipPhase = 1f;
            if (_flippingItem != null && Tuning.FlipSeconds > 0f)
                flipPhase = Mathf.Clamp01((Time.time - _flipStarted) / Tuning.FlipSeconds);
            if (flipPhase >= 1f)
                _flippingItem = null;

            if (!UpdateVisibility())
                return;

            bool cooking = _state == CookingState.CookingFirst || _state == CookingState.CookingSecond;
            bool ready = _state == CookingState.ReadyFirst || _state == CookingState.ReadySecond;
            float readyElapsed = _pan.ReadyElapsed;
            float warningStart = Mathf.Max(0f, _pan.BurnSeconds - Tuning.BurnWarningSeconds);
            bool warning = ready && readyElapsed >= warningStart;

            if (_progressRing.gameObject.activeSelf != cooking)
                _progressRing.gameObject.SetActive(cooking);
            if (cooking)
                _progress.fillAmount = Mathf.Clamp01(_pan.SideElapsed / _pan.SideSeconds);

            _flipHint.enabled = ready;
            UpdateFood(flipPhase, ready, warning, readyElapsed);
            UpdateSmoke(warning, readyElapsed - warningStart);
        }

        private void UpdateFood(float flipPhase, bool ready, bool warning, float readyElapsed)
        {
            bool flipping = _flippingItem != null;
            ItemDefinition item = flipping ? _flippingItem : _pan.Item;
            Food.enabled = item != null;
            if (item == null)
                return;

            bool browned = flipping
                ? _finalFlip || flipPhase >= 0.5f
                : _state == CookingState.CookingSecond || _state == CookingState.ReadySecond;
            Color color = browned && item.FryingResult != null ? item.FryingResult.Color : item.Color;
            float pulse = ready ? 0.5f + 0.5f * Mathf.Sin(readyElapsed * _pulseFrequency * 2f * Mathf.PI) : 0f;
            float size = 1f + pulse * _pulseAmount;
            float height = flipping ? size * Mathf.Abs(1f - 2f * flipPhase) : size;
            FoodRect.localScale = new Vector3(size, height, 1f);
            Food.color = warning ? Color.Lerp(color, _warningColor, pulse) : color;
        }

        private void UpdateSmoke(bool warning, float elapsed)
        {
            for (int i = 0; i < _smoke.Length; i++)
            {
                Image particle = _smoke[i];
                particle.enabled = warning;
                if (!warning)
                    continue;

                float phase = Mathf.Repeat(elapsed * _smokeCyclesPerSecond + (float)i / _smoke.Length, 1f);
                float x = (i - (_smoke.Length - 1) * 0.5f) * _smokeSpacing;
                particle.rectTransform.anchoredPosition = new Vector2(x, 25f) + _smokeRise * phase;
                Color color = _smokeColor;
                color.a *= 1f - phase;
                particle.color = color;
            }
        }
    }
}

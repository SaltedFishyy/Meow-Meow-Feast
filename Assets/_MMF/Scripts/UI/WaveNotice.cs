using MMF.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Briefly announces each wave below the rescue counters.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class WaveNotice : MonoBehaviour
    {
        private const float DisplaySeconds = 2f;
        [SerializeField] private ZombieWaves _waves = null;
        [SerializeField] private Text _healthLabel = null;
        private Text _label;
        private float _hideAt;

        private void Awake()
        {
            _label = GetComponent<Text>();
            _label.enabled = false;
        }

        private void OnEnable() => _waves.WaveStarted += Show;
        private void OnDisable() => _waves.WaveStarted -= Show;

        private void Show(int wave)
        {
            _label.fontSize = _healthLabel.fontSize;
            _label.color = _healthLabel.color;
            _label.text = $"第 {wave} 波丧尸来了";
            _label.enabled = true;
            _hideAt = Time.time + DisplaySeconds;
        }

        private void Update()
        {
            if (_label.enabled && Time.time >= _hideAt) _label.enabled = false;
        }
    }
}

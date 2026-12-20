using MMF.Camp;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Displays coins earned during this run.</summary>
    public sealed class CoinLabel : MonoBehaviour
    {
        [SerializeField] private RunCoins _coins = null;
        [SerializeField] private Text _healthLabel = null;
        private Text _label;

        private void Awake() => _label = GetComponent<Text>();

        private void Start()
        {
            _label.fontSize = _healthLabel.fontSize;
            _label.color = _healthLabel.color;
        }

        private void OnEnable()
        {
            _coins.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => _coins.Changed -= Refresh;

        private void Refresh() => _label.text = $"猫币 {_coins.Earned}";
    }
}

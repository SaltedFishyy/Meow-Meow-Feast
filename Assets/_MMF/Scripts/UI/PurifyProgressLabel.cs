using MMF.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Displays purification progress below the truck health bar.</summary>
    public sealed class PurifyProgressLabel : MonoBehaviour
    {
        [SerializeField] private PurifyGoal _goal = null;
        [SerializeField] private Text _healthLabel = null;
        private Text _label;

        private void Awake()
        {
            _label = GetComponent<Text>();
        }

        private void Start()
        {
            _label.fontSize = _healthLabel.fontSize;
            _label.color = _healthLabel.color;
        }

        private void OnEnable()
        {
            _goal.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            _goal.Changed -= Refresh;
        }

        private void Refresh()
        {
            _label.text = $"已净化 {_goal.Current}/{_goal.Target}";
        }
    }
}

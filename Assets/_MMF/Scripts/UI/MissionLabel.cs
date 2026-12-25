using MMF.Run;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Displays rescue progress below the truck health bar.</summary>
    public sealed class MissionLabel : MonoBehaviour
    {
        [SerializeField] private RescueGoal _goal = null;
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
            Refresh();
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
            _label.text = $"已救 {_goal.Rescued}/{_goal.Target}　变丧尸 {_goal.Turned}/{_goal.TurnedLimit}";
        }
    }
}

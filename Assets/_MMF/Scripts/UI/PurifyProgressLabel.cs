using MMF.Combat;
using MMF.Run;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Displays purification progress below the truck health bar.</summary>
    public sealed class PurifyProgressLabel : MonoBehaviour
    {
        [SerializeField] private PurifyGoal _goal = null;
        [SerializeField] private Text _healthLabel = null;
        [SerializeField] private RunController _run = null;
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
            if (_run != null) _run.StationStarted += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            _goal.Changed -= Refresh;
            if (_run != null) _run.StationStarted -= Refresh;
        }

        private void Refresh()
        {
            RouteMap map = _run != null ? _run.Map : null;
            string progress = $"已净化 {_goal.Current}/{_goal.Target}";
            _label.text = map == null ? progress : $"{progress}　第 {map.CurrentColumn + 1}/{map.Columns.Count} 站";
        }
    }
}

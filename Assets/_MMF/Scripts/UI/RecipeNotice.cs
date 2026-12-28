using System.Collections.Generic;
using MMF.Data;
using MMF.Run;
using MMF.Truck;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Shows first discoveries in order until the run ends.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class RecipeNotice : MonoBehaviour
    {
        [SerializeField] private RecipeBook _book = null;
        [SerializeField] private TruckHealth _health = null;
        [SerializeField] private RescueGoal _goal = null;
        private readonly Timeline _timeline = new();
        private Text _label;

        private void Awake() => _label = GetComponent<Text>();

        private void OnEnable()
        {
            _label.enabled = false;
            _book.Discovered += Show;
            _health.Destroyed += EndRun;
            _goal.Completed += EndRun;
            _goal.Failed += EndRun;
        }

        private void OnDisable()
        {
            _book.Discovered -= Show;
            _health.Destroyed -= EndRun;
            _goal.Completed -= EndRun;
            _goal.Failed -= EndRun;
            _timeline.Clear();
            _label.enabled = false;
        }

        private void EndRun() => enabled = false;

        private void Show(ItemDefinition item)
        {
            _timeline.Enqueue($"新菜谱：{item.Dish.DisplayName}！");
            Refresh();
        }

        private void Update()
        {
            if (_label.enabled) Refresh();
        }

        private void Refresh()
        {
            string message = _timeline.Current(Time.time, _book.NoticeSeconds);
            _label.enabled = message != null;
            if (message != null) _label.text = message;
        }

        /// <summary>Each queued message gets its full duration from first display.</summary>
        public sealed class Timeline
        {
            private readonly Queue<string> _pending = new();
            private string _current;
            private float _started;

            /// <summary>Add a discovery without interrupting the current one.</summary>
            public void Enqueue(string message) => _pending.Enqueue(message);

            /// <summary>Advance to the next message when the live duration expires.</summary>
            public string Current(float now, float duration)
            {
                if (duration <= 0f) Clear();
                if (_current != null && now - _started < duration) return _current;
                _started = now;
                _current = _pending.Count > 0 ? _pending.Dequeue() : null;
                return _current;
            }

            /// <summary>Discard both visible and waiting messages.</summary>
            public void Clear()
            {
                _pending.Clear();
                _current = null;
            }
        }
    }
}

using System;
using MMF.Data;
using UnityEngine;

namespace MMF.Camp
{
    /// <summary>Shows a nearby camp interaction and dispatches its use.</summary>
    public sealed class CampStation : MonoBehaviour
    {
        [SerializeField] private CampTuning _tuning;
        [SerializeField] private Collider2D _collider;
        [SerializeField] private Transform _player;
        [SerializeField] private GameObject _prompt;
        private bool _promptHidden;

        /// <summary>Measures from the player to the nearest point on the station.</summary>
        public bool InRange
        {
            get
            {
                Vector2 position = _player.position;
                return Vector2.Distance(position, _collider.ClosestPoint(position)) <= _tuning.InteractRange;
            }
        }

        /// <summary>Raised when the player uses this station.</summary>
        public event Action Used;

        /// <summary>Dispatches the interaction selected by camp input.</summary>
        public void Use() => Used?.Invoke();

        /// <summary>Suppresses the prompt while a panel is open.</summary>
        public void SetPromptHidden(bool hidden)
        {
            _promptHidden = hidden;
            RefreshPrompt();
        }

        private void Update() => RefreshPrompt();

        private void RefreshPrompt()
        {
            bool visible = !_promptHidden && InRange;
            if (_prompt.activeSelf != visible) _prompt.SetActive(visible);
        }
    }
}

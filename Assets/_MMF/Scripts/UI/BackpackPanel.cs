using UnityEngine;

namespace MMF.UI
{
    /// <summary>Coordinates the two panel halves with the current player's station views.</summary>
    public sealed class BackpackPanel : MonoBehaviour
    {
        private readonly BackpackPanelState _state = new();
        private BackpackGrid _grid;
        private RecipeBookView _recipes;
        private StationDragInput[] _stations;

        private void Awake()
        {
            _grid = GetComponent<BackpackGrid>();
            _recipes = GetComponent<RecipeBookView>();
            _stations = _recipes.Input.GetComponents<StationDragInput>();
            _recipes.Input.Panel = this;
        }

        private void OnEnable()
        {
            _recipes.Input.BackpackToggled += Toggle;
            _recipes.Health.Destroyed += EndRun;
            _recipes.Goal.Completed += EndRun;
            _recipes.Goal.Failed += EndRun;
        }

        private void OnDisable()
        {
            _recipes.Input.BackpackToggled -= Toggle;
            _recipes.Health.Destroyed -= EndRun;
            _recipes.Goal.Completed -= EndRun;
            _recipes.Goal.Failed -= EndRun;
            _grid.SetOpen(false);
            _recipes.SetOpen(false);
        }

        private void LateUpdate()
        {
            _state.SetStationVisible(StationVisible());
            Apply();
        }

        private bool StationVisible()
        {
            foreach (var station in _stations)
                if (station.IsVisible) return true;
            return false;
        }

        private void Toggle()
        {
            _state.SetStationVisible(StationVisible());
            _state.Toggle();
            Apply();
        }

        private void EndRun()
        {
            _state.EndRun();
            enabled = false;
        }

        private void Apply()
        {
            _grid.SetOpen(_state.GridOpen);
            _recipes.SetOpen(_state.BookOpen);
        }

        internal bool Contains(Vector2 point) => _grid.Contains(point) || _recipes.Contains(point);
    }
}

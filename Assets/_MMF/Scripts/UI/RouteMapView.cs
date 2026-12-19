using System;
using System.Collections.Generic;
using MMF.Run;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Displays a route and reports choices without advancing the run.</summary>
    public sealed class RouteMapView : MonoBehaviour
    {
        [SerializeField] private GameObject _overlay;
        [SerializeField] private Text _progress;
        [SerializeField] private RectTransform _graph;
        [SerializeField] private Color _normal = new Color(0.69f, 0.89f, 0.93f);
        [SerializeField] private Color _hard = new Color(1f, 0.48f, 0.43f);
        [SerializeField] private Color _current = new Color(1f, 0.79f, 0.24f);
        [SerializeField] private Color _choice = new Color(0.25f, 0.96f, 0.79f);
        [SerializeField] private Color _hover = Color.white;
        [SerializeField] private Color _line = new Color(0.58f, 0.75f, 0.82f);
        [SerializeField] private Color _ink = new Color(0.05f, 0.09f, 0.15f);
        [SerializeField] private Color _dim = new Color(0.34f, 0.36f, 0.42f);

        private readonly List<(int index, Image frame)> _choices = new List<(int, Image)>();
        private RouteMap _map;
        private RouteMap.Station[] _visited;
        private RectTransform _drawing;

        /// <summary>Index of the selected station in the next column.</summary>
        public event Action<int> StationChosen;

        /// <summary>Whether the overlay is open.</summary>
        public bool IsOpen => _overlay.activeSelf;

        /// <summary>Rebuilds the display from the current route position.</summary>
        public void Show(RouteMap map)
        {
            if (_map != map)
            {
                _map = map;
                _visited = new RouteMap.Station[map.Columns.Count];
            }
            _visited[map.CurrentColumn] = map.Current;
            _progress.text = $"第 {map.CurrentColumn + 1}/{map.Columns.Count} 站";
            _overlay.SetActive(true);
            _choices.Clear();
            if (_drawing != null)
            {
                _drawing.gameObject.SetActive(false);
                Destroy(_drawing.gameObject);
            }
            _drawing = new GameObject("Stations and Lines", typeof(RectTransform)).GetComponent<RectTransform>();
            _drawing.SetParent(_graph, false);
            DrawRoute();
            FitDrawing();
        }

        /// <summary>Closes the overlay while retaining this route's history.</summary>
        public void Hide() => _overlay.SetActive(false);

        private void DrawRoute()
        {
            var columns = _map.Columns;
            int rows = 1;
            foreach (var column in columns)
                rows = Mathf.Max(rows, column.Count);

            float width = Mathf.Max(1080f, columns.Count * 200f);
            float height = Mathf.Max(510f, rows * 112f);
            _drawing.sizeDelta = new Vector2(width, height);
            var reachable = new HashSet<RouteMap.Station> { _map.Current };
            foreach (var column in columns)
            {
                foreach (var station in column)
                {
                    bool active = reachable.Contains(station);
                    foreach (int index in station.Targets)
                    {
                        var target = columns[station.Column + 1][index];
                        if (active) reachable.Add(target);
                        bool traveled = _visited[station.Column] == station && _visited[target.Column] == target;
                        Vector2 start = Position(station);
                        Vector2 delta = Position(target) - start;
                        Image line = MakeImage("Line", _drawing, start + delta * 0.5f,
                            new Vector2(delta.magnitude, traveled ? 7f : 4f), active ? _line : _line * _dim);
                        line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                    }
                }
            }

            foreach (var column in columns)
                foreach (var station in column)
                    DrawStation(station, reachable.Contains(station));
        }

        private Vector2 Position(RouteMap.Station station)
        {
            float x = (station.Column + 0.5f) / _map.Columns.Count;
            float y = (station.Index + 0.5f) / _map.Columns[station.Column].Count;
            return Vector2.Scale(new Vector2(x - 0.5f, 0.5f - y), _drawing.sizeDelta);
        }

        private void DrawStation(RouteMap.Station station, bool reachable)
        {
            bool current = station == _map.Current;
            bool choice = station.Column == _map.CurrentColumn + 1 && _map.CanMoveTo(station.Index);
            bool hard = station.Kind == StationKind.Hard;
            Color color = hard ? _hard : _normal;
            Vector2 size = current ? new Vector2(170f, 92f) : new Vector2(144f, 76f);
            Color border = current ? _current : choice ? _choice : _ink;
            Image frame = MakeImage("Station", _drawing, Position(station), size, border);
            if (choice) _choices.Add((station.Index, frame));
            float inset = current ? 16f : choice ? 10f : 4f;
            MakeImage("Kind", frame.transform, Vector2.zero, size - Vector2.one * inset,
                reachable ? color : color * _dim);

            Text label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.rectTransform.SetParent(frame.transform, false);
            label.rectTransform.sizeDelta = size;
            label.font = _progress.font;
            label.fontSize = 28;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = reachable ? _ink : _line;
            label.raycastTarget = false;
            label.text = hard ? "难" : "普通";
        }

        private static Image MakeImage(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_drawing != null) FitDrawing();
        }

        private void FitDrawing()
        {
            Vector2 area = _graph.rect.size;
            Vector2 size = _drawing.sizeDelta;
            _drawing.localScale = Vector3.one * Mathf.Max(0f, Mathf.Min(area.x / size.x, area.y / size.y));
        }

        private void Update()
        {
            if (!IsOpen || _map.Current != _visited[_map.CurrentColumn]) return;
            Mouse mouse = Mouse.current;
            Vector2 point = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            int selected = -1;
            foreach (var choice in _choices)
            {
                bool hovered = mouse != null &&
                    RectTransformUtility.RectangleContainsScreenPoint(choice.frame.rectTransform, point, null);
                choice.frame.color = hovered ? _hover : _choice;
                if (hovered) selected = choice.index;
            }
            if (selected >= 0 && mouse.leftButton.wasPressedThisFrame)
                StationChosen?.Invoke(selected);
        }
    }
}

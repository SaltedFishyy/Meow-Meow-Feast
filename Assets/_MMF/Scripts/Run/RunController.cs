using System;
using MMF.Combat;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using MMF.UI;
using UnityEngine;

namespace MMF.Run
{
    /// <summary>Starts stations and pauses the run for route selection.</summary>
    public sealed class RunController : MonoBehaviour
    {
        [SerializeField] private RunTuning _tuning = null;
        [SerializeField] private PurifyGoal _goal = null;
        [SerializeField] private CustomerSpawner _customers = null;
        [SerializeField] private MonsterSpawner _monsters = null;
        [SerializeField] private RouteMapView _view = null;
        [SerializeField] private TruckHealth _truck = null;
        [SerializeField] private PlayerInputReader _playerInput = null;
        private Rigidbody2D _body;
        private Vector3 _spawn;

        /// <summary>Route generated at the start of this run.</summary>
        public RouteMap Map { get; private set; }

        /// <summary>Raised after each station is initialized, including the first.</summary>
        public event Action StationStarted;

        /// <summary>Raised when the final station is cleared.</summary>
        public event Action RunCompleted;

        private void Awake()
        {
            _body = _playerInput.GetComponent<Rigidbody2D>();
            _spawn = _playerInput.transform.position;
        }

        private void OnEnable()
        {
            _goal.Completed += OnStationCompleted;
            _view.StationChosen += OnStationChosen;
            _truck.Destroyed += OnTruckDestroyed;
        }

        private void OnDisable()
        {
            _goal.Completed -= OnStationCompleted;
            _view.StationChosen -= OnStationChosen;
            _truck.Destroyed -= OnTruckDestroyed;
        }

        private void Start()
        {
            Map = RouteMap.Generate(_tuning.MapSettings, new System.Random());
            StartStation();
        }

        private void StartStation()
        {
            bool hard = Map.Current.Kind == StationKind.Hard;
            _goal.StartStation(hard ? _tuning.HardPurifyGoal : _tuning.NormalPurifyGoal);
            _customers.ClearAll();
            _monsters.RespawnMultiplier = hard ? _tuning.HardRespawnMultiplier : 1f;
            _monsters.ResetAll();
            if (Map.CurrentColumn > 0)
            {
                _body.position = _spawn;
                _body.transform.position = _spawn;
            }
            StationStarted?.Invoke();
        }

        private void OnStationCompleted()
        {
            if (_truck.Current <= 0) return;
            if (Map.IsLastColumn)
            {
                RunCompleted?.Invoke();
                return;
            }

            Time.timeScale = 0f;
            _playerInput.enabled = false;
            _view.Show(Map);
        }

        private void OnStationChosen(int index)
        {
            if (!_view.IsOpen || !Map.MoveTo(index)) return;
            _view.Hide();
            StartStation();
            Time.timeScale = 1f;
            _playerInput.enabled = true;
        }

        private void OnTruckDestroyed()
        {
            if (_view.IsOpen) _view.Hide();
        }
    }
}

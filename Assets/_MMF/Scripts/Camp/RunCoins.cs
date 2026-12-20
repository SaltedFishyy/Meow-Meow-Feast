using System;
using System.IO;
using MMF.Combat;
using MMF.Data;
using MMF.Run;
using MMF.Truck;
using UnityEngine;

namespace MMF.Camp
{
    /// <summary>Tracks this run's rewards and banks them once on victory or defeat.</summary>
    // Subscribe before PurifyGoal and RunController trigger nested completion events.
    [DefaultExecutionOrder(-100)]
    public sealed class RunCoins : MonoBehaviour
    {
        [SerializeField] private CampTuning _tuning = null;
        [SerializeField] private CustomerSpawner _customers = null;
        [SerializeField] private PurifyGoal _goal = null;
        [SerializeField] private RunController _run = null;
        [SerializeField] private TruckHealth _truck = null;
        private bool _settled;

        public int Earned { get; private set; }
        public event Action Changed;

        private void OnEnable()
        {
            _customers.CustomerPurified += OnPurified;
            _goal.Completed += OnStationCompleted;
            _truck.Destroyed += Settle;
            _run.RunCompleted += Settle;
        }

        private void OnDisable()
        {
            _customers.CustomerPurified -= OnPurified;
            _goal.Completed -= OnStationCompleted;
            _truck.Destroyed -= Settle;
            _run.RunCompleted -= Settle;
        }

        private void OnPurified() => Add(_tuning.CoinsPerPurify);

        private void OnStationCompleted()
        {
            bool hard = _run.Map.Current.Kind == StationKind.Hard;
            Add(_tuning.CoinsPerStation + (hard ? _tuning.HardStationBonus : 0));
        }

        private void Add(int amount)
        {
            if (_settled || amount == 0) return;
            Earned += amount;
            Changed?.Invoke();
        }

        private void Settle()
        {
            if (_settled) return;
            _settled = true;
            string path = CampSaveStore.DefaultPath;
            CampSave save = CampSaveStore.Load(path);
            save.Coins += Earned;
            try
            {
                CampSaveStore.Save(save, path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // Keep the remaining game-over listeners running if the disk write fails.
                Debug.LogWarning($"Cannot write camp save '{path}': {e.Message}");
            }
        }
    }
}

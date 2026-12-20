using System;
using MMF.Camp;
using MMF.Data;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Displays the saved balance and persists each camp transaction.</summary>
    public sealed class CampMenu : MonoBehaviour
    {
        [System.Serializable]
        public struct Row
        {
            public UpgradeKind Kind;
            public Text Level;
            public Text Price;
            public Button Buy;
        }

        [SerializeField] private CampTuning _tuning;
        [SerializeField] private GameObject _panel;
        [SerializeField] private CampStation _campfire;
        [SerializeField] private Text _coins;
        [SerializeField] private Row[] _rows;
        [SerializeField] private Button _depart;
        [SerializeField] private Button _reset;

        private CampSave _save;

        /// <summary>Whether the upgrade panel is visible.</summary>
        public bool IsOpen => _panel.activeSelf;

        /// <summary>Raised when the upgrade panel changes visibility.</summary>
        public event Action<bool> OpenChanged;

        private void OnEnable() => _campfire.Used += Open;
        private void OnDisable() => _campfire.Used -= Open;

        /// <summary>Shows the campfire upgrades.</summary>
        public void Open() => SetOpen(true);

        /// <summary>Hides upgrades while keeping the balance visible.</summary>
        public void Close() => SetOpen(false);

        private void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            _panel.SetActive(open);
            OpenChanged?.Invoke(open);
        }

#if UNITY_EDITOR
        private int _tuningVersion;

        // Pick up live edits from the tuning window without redrawing every frame.
        private void Update()
        {
            if (_tuningVersion != UnityEditor.EditorUtility.GetDirtyCount(_tuning))
                Refresh();
        }

        /// <summary>Assigns scene references during generation.</summary>
        public void Configure(CampTuning tuning, Text coins, Row[] rows, Button depart, Button reset,
            GameObject panel, CampStation campfire)
        {
            _panel = panel;
            _campfire = campfire;
            _tuning = tuning;
            _coins = coins;
            _rows = rows;
            _depart = depart;
            _reset = reset;
        }
#endif

        private void Start()
        {
            _save = CampSaveStore.Load(CampSaveStore.DefaultPath);
            foreach (Row row in _rows)
                row.Buy.onClick.AddListener(() => Buy(row.Kind));
            _depart.onClick.AddListener(() => SceneManager.LoadScene("Prototype"));
            _reset.onClick.AddListener(ResetSave);
            Refresh();
        }

        private void Buy(UpgradeKind kind)
        {
            if (CampUpgrades.TryBuy(_save, kind, _tuning.UpgradeCosts))
                SaveAndRefresh();
        }

        private void ResetSave()
        {
            _save = new CampSave();
            SaveAndRefresh();
        }

        private void SaveAndRefresh()
        {
            CampSaveStore.Save(_save, CampSaveStore.DefaultPath);
            Refresh();
        }

        private void Refresh()
        {
#if UNITY_EDITOR
            _tuningVersion = UnityEditor.EditorUtility.GetDirtyCount(_tuning);
#endif
            var costs = _tuning.UpgradeCosts;
            _coins.text = $"猫币 {_save.Coins}";
            foreach (Row row in _rows)
            {
                int cost = CampUpgrades.NextCost(_save, row.Kind, costs);
                row.Level.text = $"等级 {CampUpgrades.GetLevel(_save, row.Kind)}/{CampUpgrades.MaxLevel(costs)}";
                row.Price.text = cost < 0 ? "已满级" : $"价格 {cost} 猫币";
                row.Buy.interactable = CampUpgrades.CanBuy(_save, row.Kind, costs);
            }
        }
    }
}

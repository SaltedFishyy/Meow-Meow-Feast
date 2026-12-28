using MMF.Data;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Applies the same starting layout in the scene builder and on Play.</summary>
    public sealed class TruckLayout : MonoBehaviour
    {
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private TruckLayoutTuning _tuning = null;
        [SerializeField] private TruckSeats _seats = null;
        [SerializeField] private Transform _frying = null;
        [SerializeField] private Transform _soup = null;
        [SerializeField] private Transform _driver = null;

#if UNITY_EDITOR
        public TruckArea Area => _truck;
        public TruckLayoutTuning Tuning => _tuning;
        public TruckSeats Seats => _seats;
        public Transform Frying => _frying;
        public Transform Soup => _soup;
        public Transform Driver => _driver;
#endif

        private void Start() => ApplyLayout();

        /// <summary>Places furniture once the truck geometry is ready.</summary>
        public void ApplyLayout()
        {
            var layout = new TruckLayoutSolver(_truck.InteriorRect, _truck.DoorWidth,
                _tuning.Table, _tuning.Frying, _tuning.Soup, _tuning.Driver, _truck.CabRect);
            _seats.ApplyLayout(layout.TableCenter, layout.Table.HasValue);
            _frying.position = layout.CellCenter(layout.Frying);
            _soup.position = layout.CellCenter(layout.Soup);
            _driver.gameObject.SetActive(layout.Driver.HasValue);
            if (layout.Driver.HasValue)
            {
                _driver.position = layout.DriverCenter(layout.Driver.Value);
                Warn("驾驶座", _tuning.Driver, layout.Driver.Value);
            }
            else
                Debug.LogWarning("车内没有可放驾驶座的空格。", this);
            if (layout.Table.HasValue)
                Warn("餐桌（左上角）", _tuning.Table, layout.Table.Value);
            else
                Debug.LogWarning($"餐桌（左上角）填写的是第 {_tuning.Table} 格，车内放不下餐桌和座位，已隐藏。", this);
            Warn("煎锅台", _tuning.Frying, layout.Frying);
            Warn("汤锅台", _tuning.Soup, layout.Soup);
        }

        private void Warn(string name, Vector2Int requested, Vector2Int placed)
        {
            if (requested != placed)
                Debug.LogWarning($"{name}填写的是第 {requested} 格，已放到第 {placed} 格。", this);
        }
    }
}

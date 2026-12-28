namespace MMF.UI
{
    /// <summary>Tracks manual opening and one automatic opening per station visit.</summary>
    public sealed class BackpackPanelState
    {
        private bool _stationVisible;
        private bool _ended;

        public bool GridOpen { get; private set; }
        public bool BookOpen { get; private set; }

        /// <summary>Only a new visit can reopen a manually dismissed grid.</summary>
        public void SetStationVisible(bool visible)
        {
            if (_ended || visible == _stationVisible) return;
            _stationVisible = visible;
            GridOpen = BookOpen || visible;
        }

        /// <summary>Expands an automatic opening or closes both halves.</summary>
        public void Toggle()
        {
            if (_ended) return;
            GridOpen = BookOpen = !BookOpen;
        }

        /// <summary>Locks both halves closed until the scene is replaced.</summary>
        public void EndRun()
        {
            _ended = true;
            GridOpen = BookOpen = false;
        }
    }
}

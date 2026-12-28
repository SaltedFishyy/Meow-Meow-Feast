namespace MMF.UI
{
    /// <summary>Classifies a backpack gesture in canvas pixels.</summary>
    public static class BackpackDragRules
    {
        public enum Action { None, Select, Place, Serve, Drop }

        private const float ClickRadius = 8f;

        /// <summary>Once outside the click radius, returning to the source remains a drag.</summary>
        public static bool IsDrag(bool dragging, float dx, float dy) =>
            dragging || dx * dx + dy * dy > ClickRadius * ClickRadius;

        /// <summary>Resolves overlapping targets in release priority order.</summary>
        public static Action Resolve(bool dragging, bool sameSlot, bool station, bool panel, bool table)
        {
            if (!dragging) return sameSlot ? Action.Select : Action.None;
            if (station) return Action.Place;
            if (panel) return Action.None;
            return table ? Action.Serve : Action.Drop;
        }
    }
}

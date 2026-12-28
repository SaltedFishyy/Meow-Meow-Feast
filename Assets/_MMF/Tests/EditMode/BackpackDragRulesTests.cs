using MMF.UI;
using NUnit.Framework;
using Action = MMF.UI.BackpackDragRules.Action;

namespace MMF.Tests
{
    public sealed class BackpackDragRulesTests
    {
        [TestCase(false, 8f, 0f, false)]
        [TestCase(false, 0f, -8.01f, true)]
        [TestCase(false, 6f, 6f, true)]
        [TestCase(true, 0f, 0f, true)]
        public void DragThreshold(bool dragging, float x, float y, bool expected)
        {
            Assert.AreEqual(expected, BackpackDragRules.IsDrag(dragging, x, y));
        }

        [TestCase(false, true, true, true, true, Action.Select)]
        [TestCase(false, false, false, false, false, Action.None)]
        [TestCase(true, false, true, true, true, Action.Place)]
        [TestCase(true, false, false, true, true, Action.None)]
        [TestCase(true, true, false, true, false, Action.None)]
        [TestCase(true, false, false, false, true, Action.Serve)]
        [TestCase(true, false, false, false, false, Action.Drop)]
        public void ReleasePriority(bool dragging, bool sameSlot, bool station, bool panel, bool table, Action expected)
        {
            Assert.AreEqual(expected, BackpackDragRules.Resolve(dragging, sameSlot, station, panel, table));
        }
    }
}

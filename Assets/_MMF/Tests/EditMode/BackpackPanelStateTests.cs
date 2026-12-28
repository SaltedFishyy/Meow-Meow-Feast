using MMF.UI;
using NUnit.Framework;

namespace MMF.Tests.EditMode
{
    public sealed class BackpackPanelStateTests
    {
        private BackpackPanelState _state;

        [SetUp]
        public void SetUp() => _state = new BackpackPanelState();

        private void Check(bool grid, bool book)
        {
            Assert.AreEqual(grid, _state.GridOpen);
            Assert.AreEqual(book, _state.BookOpen);
        }

        [Test]
        public void TabTogglesBothWithoutAStation()
        {
            Check(false, false);
            _state.Toggle();
            Check(true, true);
            _state.Toggle();
            Check(false, false);
        }

        [Test]
        public void StationAloneOpensOnlyGridUntilHidden()
        {
            _state.SetStationVisible(true);
            Check(true, false);
            _state.SetStationVisible(false);
            Check(false, false);
        }

        [Test]
        public void DismissalSuppressesAutomaticOpeningForThisVisitOnly()
        {
            _state.SetStationVisible(true);
            _state.Toggle();
            Check(true, true);
            _state.Toggle();
            Check(false, false);
            _state.SetStationVisible(true);
            Check(false, false);
            _state.SetStationVisible(false);
            _state.SetStationVisible(true);
            Check(true, false);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ManualOpeningSurvivesLeavingStation(bool nearWhenOpened)
        {
            _state.SetStationVisible(nearWhenOpened);
            _state.Toggle();
            _state.SetStationVisible(true);
            Check(true, true);
            _state.SetStationVisible(false);
            Check(true, true);
        }

        [Test]
        public void TabCanReopenDuringSuppressedVisit()
        {
            _state.SetStationVisible(true);
            _state.Toggle();
            _state.Toggle();
            _state.Toggle();
            Check(true, true);
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void SettlementLocksEveryState(bool station, bool manual)
        {
            _state.SetStationVisible(station);
            if (manual) _state.Toggle();
            _state.EndRun();
            Check(false, false);
            _state.Toggle();
            _state.SetStationVisible(false);
            _state.SetStationVisible(true);
            Check(false, false);
        }
    }
}

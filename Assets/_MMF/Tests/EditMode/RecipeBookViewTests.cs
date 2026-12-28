using MMF.UI;
using NUnit.Framework;
using Station = MMF.Data.RecipeBookTuning.Station;

namespace MMF.Tests
{
    public sealed class RecipeBookViewTests
    {
        [TestCase(Station.Pan, 1, false, "煎锅 · 1 样")]
        [TestCase(Station.SoupPot, 2, false, "汤锅 · 2 样")]
        [TestCase(Station.SoupPot, 0, true, "汤锅 · 随便放")]
        public void HintShowsStationAndRequirement(Station pot, int count, bool stew, string expected)
        {
            Assert.AreEqual(expected, RecipeBookView.Hint(pot, count, stew));
        }

        [TestCase(40f, 10f, "停住 40 秒 · 进度 +10")]
        [TestCase(30f, 0f, "停住 30 秒")]
        [TestCase(0f, 15f, "进度 +15")]
        [TestCase(0f, 0f, "")]
        public void EffectOmitsZeroValues(float seconds, float gain, string expected)
        {
            Assert.AreEqual(expected, RecipeBookView.Effect(seconds, gain));
        }
    }
}

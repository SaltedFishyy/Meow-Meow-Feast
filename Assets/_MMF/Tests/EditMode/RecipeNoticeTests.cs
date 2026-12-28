using MMF.UI;
using NUnit.Framework;

namespace MMF.Tests
{
    public sealed class RecipeNoticeTests
    {
        [Test]
        public void DiscoveriesDisplayInOrderForTheirFullDuration()
        {
            var timeline = new RecipeNotice.Timeline();
            timeline.Enqueue("蘑菇汤");
            Assert.AreEqual("蘑菇汤", timeline.Current(10f, 2f));
            timeline.Enqueue("乱炖");
            Assert.AreEqual("蘑菇汤", timeline.Current(11f, 2f));
            Assert.AreEqual("乱炖", timeline.Current(12f, 2f));
            Assert.AreEqual("乱炖", timeline.Current(13.9f, 2f));
            Assert.IsNull(timeline.Current(14f, 2f));
        }

        [Test]
        public void ClearDropsCurrentAndWaitingMessages()
        {
            var timeline = new RecipeNotice.Timeline();
            timeline.Enqueue("A");
            Assert.AreEqual("A", timeline.Current(0f, 2f));
            timeline.Enqueue("B");
            timeline.Clear();
            Assert.IsNull(timeline.Current(1f, 2f));
            Assert.IsNull(timeline.Current(3f, 2f));
        }
    }
}

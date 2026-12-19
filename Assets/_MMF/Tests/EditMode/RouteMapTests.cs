using System;
using MMF.Run;
using NUnit.Framework;

namespace MMF.Tests.EditMode
{
    public sealed class RouteMapTests
    {
        [TestCase(1, 3, 2)]
        [TestCase(2, 3, 2)]
        [TestCase(3, 2, 1)]
        [TestCase(3, 2, 3)]
        [TestCase(3, 3, 2)]
        [TestCase(3, 5, 1)]
        [TestCase(3, 6, 2)]
        [TestCase(3, 2, 9)]
        [TestCase(3, 4, 9)]
        [TestCase(5, 2, 2)]
        [TestCase(5, 2, 4)]
        public void GeneratedRoutesRespectRules(int length, int middle, int last)
        {
            foreach (float chance in new[] { 0f, 0.4f, 1f })
            {
                var settings = new RouteMapSettings(length, middle, last, chance);
                for (int seed = 0; seed < 200; seed++)
                {
                    var map = RouteMap.Generate(settings, new Random(seed));
                    Assert.AreEqual(length, map.Columns.Count);
                    Assert.AreSame(map.Columns[0][0], map.Current);
                    Assert.AreEqual(StationKind.Normal, map.Current.Kind);
                    for (int c = 0; c < length; c++)
                    {
                        int count = c == 0 ? 1 : c == length - 1 ? last : middle;
                        Assert.AreEqual(count, map.Columns[c].Count);
                        CheckColumn(map, c, chance);
                    }
                    CheckMovement(map, seed);
                }
            }
        }

        private static void CheckColumn(RouteMap map, int column, float chance)
        {
            var stations = map.Columns[column];
            int next = column + 1 < map.Columns.Count ? map.Columns[column + 1].Count : 0;
            var incoming = new int[next];
            bool needsExtra = next > 2L * stations.Count;
            int previous = -1;
            int hard = 0;
            for (int i = 0; i < stations.Count; i++)
            {
                var station = stations[i];
                Assert.AreEqual(column, station.Column);
                Assert.AreEqual(i, station.Index);
                if (station.Kind == StationKind.Hard) hard++;
                if (next == 0)
                {
                    Assert.IsEmpty(station.Targets);
                    continue;
                }
                int limit = needsExtra ? (int)Math.Ceiling((double)next / stations.Count) : 2;
                Assert.That(station.Targets.Count, Is.InRange(1, limit));
                int local = -1;
                foreach (int target in station.Targets)
                {
                    Assert.That(target, Is.InRange(0, next - 1));
                    Assert.Greater(target, local);
                    Assert.GreaterOrEqual(target, previous);
                    double center = (i + 0.5) * next / stations.Count - 0.5;
                    double radius = needsExtra ? 0.5 * next / stations.Count : 1.0;
                    Assert.LessOrEqual(Math.Abs(target - center), radius + 1e-9);
                    incoming[target]++;
                    local = previous = target;
                }
            }
            foreach (int edges in incoming)
            {
                Assert.GreaterOrEqual(edges, 1);
                if (needsExtra) Assert.AreEqual(1, edges);
            }
            if (stations.Count < 2) return;
            Assert.That(hard, Is.InRange(1, stations.Count - 1));
            if (chance == 0f) Assert.AreEqual(1, hard);
            if (chance == 1f) Assert.AreEqual(stations.Count - 1, hard);
        }

        private static void CheckMovement(RouteMap map, int seed)
        {
            for (int c = 0; c < map.Columns.Count; c++)
            {
                Assert.AreEqual(c, map.CurrentColumn);
                Assert.AreEqual(c == map.Columns.Count - 1, map.IsLastColumn);
                var before = map.Current;
                int count = map.IsLastColumn ? 0 : map.Columns[c + 1].Count;
                for (int i = -1; i <= count; i++)
                {
                    bool linked = false;
                    foreach (int target in before.Targets)
                        if (target == i) linked = true;
                    Assert.AreEqual(linked, map.CanMoveTo(i));
                    if (linked) continue;
                    Assert.IsFalse(map.MoveTo(i));
                    Assert.AreSame(before, map.Current);
                }
                if (map.IsLastColumn) break;
                int destination = before.Targets[seed % before.Targets.Count];
                Assert.IsTrue(map.MoveTo(destination));
                Assert.AreSame(map.Columns[c + 1][destination], map.Current);
            }
        }
    }
}

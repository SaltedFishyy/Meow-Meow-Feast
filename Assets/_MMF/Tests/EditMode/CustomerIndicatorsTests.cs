using MMF.UI;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class CustomerIndicatorsTests
    {
        [Test]
        public void RadiusIncludesBoundaryRelativeToTruck()
        {
            var truck = new Vector2(40f, -10f);
            Assert.IsTrue(CustomerIndicators.InRange(truck + new Vector2(18f, 24f), truck, 30f));
            Assert.IsFalse(CustomerIndicators.InRange(truck + Vector2.left * 30.01f, truck, 30f));
            Assert.IsTrue(CustomerIndicators.InRange(truck + Vector2.down * 29.99f, truck, 30f));
        }

        [TestCase(720)]
        [TestCase(960)]
        public void EightDirectionsClearHudAndStayInside(int height)
        {
            var screen = new Vector2(1280f, height);
            var hud = new[]
            {
                new Rect(0f, 0f, 474f, 77f),
                new Rect(520f, height - 130f, 240f, 130f),
                new Rect(0f, height - 38f, 200f, 38f)
            };
            var points = new Vector2[6];
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0) continue;
                Vector2 direction = new Vector2(x, y);
                for (int i = 0; i < points.Length; i++)
                {
                    Vector2 p = CustomerIndicators.Place(screen, direction, 44f, hud, points, i, null, 1f, out _);
                    points[i] = p;
                    var bounds = new Rect(p - Vector2.one * 35f, Vector2.one * 70f);
                    Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(0f));
                    Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(0f));
                    Assert.That(bounds.xMax, Is.LessThanOrEqualTo(screen.x));
                    Assert.That(bounds.yMax, Is.LessThanOrEqualTo(screen.y));
                    foreach (Rect block in hud) Assert.IsFalse(bounds.Overlaps(block));
                    for (int j = 0; j < i; j++) Assert.That(Vector2.Distance(p, points[j]), Is.AtLeast(70f));
                    if (i != 0) continue;
                    Vector2 relative = p - screen * 0.5f;
                    Assert.That(Vector2.Dot(relative.normalized, direction.normalized), Is.GreaterThan(0.9f));
                    Assert.That(Mathf.Min(p.x, p.y, screen.x - p.x, screen.y - p.y), Is.LessThan(175f));
                }
            }
        }

        [Test]
        public void NearbyDirectionsSeparateAlongRightEdge()
        {
            var screen = new Vector2(1280f, 720f);
            var points = new Vector2[2];
            var hud = System.Array.Empty<Rect>();
            points[0] = CustomerIndicators.Place(screen, Vector2.right, 44f, hud, points, 0, null, 1f, out _);
            points[1] = CustomerIndicators.Place(screen, new Vector2(1f, 0.01f), 44f, hud, points, 1, null, 1f, out _);
            Assert.AreEqual(points[0].x, points[1].x);
            Assert.That(points[1].y - points[0].y, Is.AtLeast(70f));
        }
    }
}

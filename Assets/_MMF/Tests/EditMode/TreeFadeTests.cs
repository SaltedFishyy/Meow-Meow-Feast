using MMF.Core;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class TreeFadeTests
    {
        private static readonly Vector2[] Rows =
        {
            new Vector2(0.375f, 0.625f),
            new Vector2(0f, 1f),
            new Vector2(0.25f, 0.75f)
        };

        [TestCase(0f, 0.1f, true)]
        [TestCase(0f, -0.1f, false)]
        [TestCase(0f, 0f, false)]
        [TestCase(0.8f, 0.1f, false)]
        [TestCase(0.8f, 0.6f, true)]
        [TestCase(0.8f, 2f, false)]
        [TestCase(0f, 3f, false)]
        [TestCase(1.25f, 1f, false)]
        public void OnlyOpaqueOverlapInFrontFades(float x, float y, bool expected)
        {
            Assert.AreEqual(expected, TreeFade.Covers(new Vector2(x, y), Vector2.one * 0.5f,
                new Vector2(2f, 3f), Rows));
        }
    }
}

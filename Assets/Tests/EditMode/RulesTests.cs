using NUnit.Framework;
using UnityEngine;

namespace Driftlight.Tests
{
    public class DifficultyTests
    {
        [Test]
        public void SpawnInterval_ShrinksOverTime()
        {
            Assert.Less(Difficulty.SpawnInterval(30f), Difficulty.SpawnInterval(0f));
            Assert.Less(Difficulty.SpawnInterval(60f), Difficulty.SpawnInterval(30f));
        }

        [Test]
        public void SpawnInterval_NeverDropsBelowFloor()
        {
            Assert.AreEqual(0.22f, Difficulty.SpawnInterval(10_000f), 1e-5f);
        }

        [Test]
        public void PackSize_StartsAtOneAndGrows()
        {
            Assert.AreEqual(1, Difficulty.PackSize(0f));
            Assert.AreEqual(1, Difficulty.PackSize(39f));
            Assert.AreEqual(2, Difficulty.PackSize(40f));
            Assert.AreEqual(4, Difficulty.PackSize(125f));
        }

        [Test]
        public void ShadeSpeed_RisesByConfiguredAmountPerMinute()
        {
            var c = ScriptableObject.CreateInstance<GameConfig>();
            Assert.AreEqual(c.shadeBaseSpeed + c.shadeSpeedPerMinute, Difficulty.ShadeSpeed(c, 60f), 1e-4f);
            Object.DestroyImmediate(c);
        }
    }

    public class LightMeterTests
    {
        GameConfig _c;

        [SetUp] public void SetUp() => _c = ScriptableObject.CreateInstance<GameConfig>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_c);

        [Test]
        public void StartsAtConfiguredLight()
        {
            Assert.AreEqual(_c.startLight, new LightMeter(_c).Value);
        }

        [Test]
        public void ClampsToRange()
        {
            var m = new LightMeter(_c);
            m.Add(10_000f);
            Assert.AreEqual(_c.maxLight, m.Value);
            m.Add(-10_000f);
            Assert.AreEqual(0f, m.Value);
            Assert.IsTrue(m.IsOut);
        }

        [Test]
        public void RadiusSpansConfiguredBounds()
        {
            var m = new LightMeter(_c);
            m.Add(-10_000f);
            Assert.AreEqual(_c.minLightRadius, m.Radius, 1e-4f);
            m.Add(10_000f);
            Assert.AreEqual(_c.maxLightRadius, m.Radius, 1e-4f);
        }

        [Test]
        public void RadiusFallsFasterNearEmpty()
        {
            // Square-root easing: the last quarter of light costs more radius
            // than the first quarter, which is what makes low light feel tense.
            var m = new LightMeter(_c);
            m.Add(10_000f);
            float full = m.Radius;
            m.Add(-_c.maxLight * 0.25f);
            float threeQuarters = m.Radius;
            m.Add(-_c.maxLight * 0.5f);
            float quarter = m.Radius;
            m.Add(-_c.maxLight * 0.25f);
            float empty = m.Radius;
            Assert.Greater(quarter - empty, full - threeQuarters);
        }
    }
}

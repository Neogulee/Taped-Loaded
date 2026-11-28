using System;
using NUnit.Framework;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Tests
{
    /// <summary>R-01, R-02, I-06</summary>
    public sealed class StatsTests
    {
        [Test]
        public void GunStatInfoCount_MatchesEnum()
        {
            Assert.AreEqual(Enum.GetValues(typeof(GunStat)).Length, GunStatInfo.Count);
        }

        [Test]
        public void StatSheet_AppliesFlatThenPercentThenMultiply()
        {
            var sheet = new StatSheet();
            sheet.SetBase(GunStat.Damage, 10f);
            sheet.Add(StatModifier.Flat(GunStat.Damage, 2f));
            sheet.Add(StatModifier.Percent(GunStat.Damage, 0.5f));
            sheet.Add(StatModifier.Percent(GunStat.Damage, 0.25f));
            sheet.Add(StatModifier.Multiply(GunStat.Damage, 2f));

            // (10 + 2) × (1 + 0.75) × 2
            Assert.AreEqual(42f, sheet.Evaluate(GunStat.Damage), 1e-4f);
        }

        [Test]
        public void StatSheet_NegativePercentNeverFlipsSign()
        {
            var sheet = new StatSheet();
            sheet.SetBase(GunStat.FireRate, 2f);
            sheet.Add(StatModifier.Percent(GunStat.FireRate, -1.5f));

            Assert.AreEqual(0f, sheet.Evaluate(GunStat.FireRate), 1e-4f);
        }

        [Test]
        public void Scaled_Multiplier_ScalesDeviationFromOne()
        {
            Assert.AreEqual(0.44f, StatModifier.Multiply(GunStat.Damage, 0.6f).Scaled(1.4f).Value, 1e-4f);
            Assert.AreEqual(2.7f, StatModifier.Multiply(GunStat.ProjectileCount, 3f).Scaled(0.85f).Value, 1e-4f);
        }

        [Test]
        public void Scaled_Multiplier_NeverDropsBelowMinimum()
        {
            float value = StatModifier.Multiply(GunStat.Damage, 0.2f).Scaled(3f).Value;
            Assert.AreEqual(StatModifier.MinimumMultiplier, value, 1e-6f);
        }

        [Test]
        public void Scaled_FlatAndPercent_ScaleLinearly()
        {
            Assert.AreEqual(3f, StatModifier.Flat(GunStat.Pierce, 2f).Scaled(1.5f).Value, 1e-4f);
            Assert.AreEqual(-0.14f, StatModifier.Percent(GunStat.FireRate, -0.1f).Scaled(1.4f).Value, 1e-4f);
        }

        [Test]
        public void GunStats_ClampsToLimits_AndRoundsIntegerStats()
        {
            var raw = new float[GunStatInfo.Count];
            raw[(int)GunStat.FireRate] = 1000f;
            raw[(int)GunStat.ProjectileCount] = 2.6f;
            raw[(int)GunStat.MalfunctionChance] = 5f;
            raw[(int)GunStat.HeatCapacity] = 0f;
            raw[(int)GunStat.WallBounce] = 2.4f;

            var stats = new GunStats(raw);

            Assert.AreEqual(30f, stats.FireRate, 1e-4f);
            Assert.AreEqual(3, stats.ProjectileCount);
            Assert.AreEqual(2, stats.WallBounce);
            Assert.AreEqual(0.9f, stats.MalfunctionChance, 1e-4f);
            Assert.AreEqual(10f, stats.HeatCapacity, 1e-4f);
        }
    }
}

using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>
    /// 언제, 무엇을, 몇 마리 내보낼지 정한다(R-19). 위치와 생성은 전투 세계가 한다.
    /// </summary>
    internal sealed class WaveDirector
    {
        private readonly SpawnTable _table;
        private readonly float _baseInterval;
        private readonly float _rampSeconds;
        private readonly float _intervalAtEnd;
        private readonly float _pressureTarget;
        private readonly float _pressureMin;
        private readonly float _pressureStart;
        private float _timer;

        public WaveDirector(SpawnTable table, CombatRules rules, int stageIndex, float rampSeconds)
        {
            _table = table ?? SpawnTable.None;
            float rate = 1f + rules.SpawnRateGrowthPerStage * stageIndex;
            _baseInterval = _table.BaseInterval / rate;
            _rampSeconds = MathUtil.Max(1f, rampSeconds);
            _intervalAtEnd = MathUtil.Clamp(rules.SpawnIntervalAtEnd, 0.05f, 1f);
            _pressureTarget = MathUtil.Max(0f, rules.PressureTargetBase + rules.PressureTargetPerStage * stageIndex);
            _pressureMin = MathUtil.Clamp(rules.PressureMinIntervalFactor, 0.05f, 1f);
            _pressureStart = _rampSeconds * MathUtil.Clamp01(rules.PressureStartFraction);
            _timer = 0.5f; // 시작하자마자 몰려오지 않게 잠깐 숨 돌릴 틈
        }

        public void Tick(float deltaTime, float elapsed, int alive, int maxAlive, IRandom random, List<EnemyDefinition> output)
        {
            if (_table.IsEmpty) return;

            _timer -= deltaTime;
            if (_timer > 0f) return;

            float progress = MathUtil.Clamp01(elapsed / _rampSeconds);
            float interval = _baseInterval * MathUtil.Lerp(1f, _intervalAtEnd, progress) * (elapsed >= _pressureStart ? PressureFactor(alive) : 1f);
            _timer += MathUtil.Max(0.05f, interval);

            int batch = random.NextInt(_table.BatchMin, _table.BatchMax + 1);
            for (int i = 0; i < batch && alive + i < maxAlive; i++)
            {
                EnemyDefinition enemy = _table.Pick(random);
                if (enemy != null) output.Add(enemy);
            }
        }

        /// <summary>R-76: 살아 있는 적이 목표보다 적을수록 간격을 줄인다. 0마리면 최소값, 목표 이상이면 1. 켜지는 때(PressureStartFraction)는 Tick이 본다.</summary>
        internal float PressureFactor(int alive)
        {
            if (_pressureTarget <= 0f || alive >= _pressureTarget) return 1f;
            return MathUtil.Lerp(_pressureMin, 1f, alive / _pressureTarget);
        }
    }
}

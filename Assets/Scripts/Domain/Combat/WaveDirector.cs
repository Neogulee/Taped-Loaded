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
        private float _timer;

        public WaveDirector(SpawnTable table, CombatRules rules, int stageIndex, float rampSeconds, float spawnRateMultiplier = 1f)
        {
            _table = table ?? SpawnTable.None;
            float rate = (1f + rules.SpawnRateGrowthPerStage * stageIndex) * MathUtil.Max(0.1f, spawnRateMultiplier);
            _baseInterval = _table.BaseInterval / rate;
            _rampSeconds = MathUtil.Max(1f, rampSeconds);
            _intervalAtEnd = MathUtil.Clamp(rules.SpawnIntervalAtEnd, 0.05f, 1f);
            _timer = 0.5f; // 시작하자마자 몰려오지 않게 잠깐 숨 돌릴 틈
        }

        public void Tick(float deltaTime, float elapsed, int alive, int maxAlive, IRandom random, List<EnemyDefinition> output)
        {
            if (_table.IsEmpty) return;

            _timer -= deltaTime;
            if (_timer > 0f) return;

            float progress = MathUtil.Clamp01(elapsed / _rampSeconds);
            float interval = _baseInterval * MathUtil.Lerp(1f, _intervalAtEnd, progress);
            _timer += MathUtil.Max(0.05f, interval);

            int batch = random.NextInt(_table.BatchMin, _table.BatchMax + 1);
            for (int i = 0; i < batch && alive + i < maxAlive; i++)
            {
                EnemyDefinition enemy = _table.Pick(random);
                if (enemy != null) output.Add(enemy);
            }
        }
    }
}

using System.Collections.Generic;
using TapedLoaded.Domain.Combat;

namespace TapedLoaded.Content
{
    /// <summary>
    /// R-87: 방 사건 일곱. 3번째 방부터 버티기 방의 60%에 하나가 걸린다(MapRules). 수치의 근거는 docs/balance-notes.md 10절.
    /// 사건마다 덕을 보는 빌드가 다르다: 떼거리는 광역, 중무장은 한 발이 센 총, 폭주는 둔화·밀치기, 탄막은 움직임.
    /// </summary>
    public static class BuiltInTwists
    {
        public static readonly StageTwist Rampage = new StageTwist(
            "rampage", "폭주", "로봇이 평소보다 빨리 달려든다. 잡동사니를 더 떨군다.",
            enemySpeed: 1.2f, junk: 1.5f);

        public static readonly StageTwist Swarm = new StageTwist(
            "swarm", "떼거리", "무른 로봇이 훨씬 많이 몰려온다.",
            enemyHealth: 0.7f, spawnRate: 1.35f);

        public static readonly StageTwist Armored = new StageTwist(
            "armored", "중무장", "수는 적지만 단단한 로봇이 온다. 잡동사니를 더 떨군다.",
            enemyHealth: 1.5f, spawnRate: 0.75f, junk: 1.4f);

        public static readonly StageTwist Patrol = new StageTwist(
            "patrol", "엘리트 순찰", "엘리트가 세 번 온다.",
            eliteFractions: new[] { 0.2f, 0.5f, 0.8f });

        public static readonly StageTwist Barrage = new StageTwist(
            "barrage", "탄막", "로봇이 쏘는 탄이 빠르다. 잡동사니를 더 떨군다.",
            enemyShotSpeed: 1.4f, junk: 1.3f);

        public static readonly StageTwist Windfall = new StageTwist(
            "windfall", "택배 사고", "터진 택배 상자 덕에 잡동사니가 두 배로 떨어진다.",
            junk: 2f);

        public static readonly StageTwist ShortCircuit = new StageTwist(
            "short_circuit", "누전", "바닥에 낙뢰가 떨어진다. 붉은 고리가 차기 전에 밖으로 나가라. 잡동사니를 더 떨군다.",
            junk: 1.4f, strikeIntervalSeconds: 6f);

        public static IReadOnlyList<StageTwist> All { get; } = new[] { Rampage, Swarm, Armored, Patrol, Barrage, Windfall, ShortCircuit };
    }
}

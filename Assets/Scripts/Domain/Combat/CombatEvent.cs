using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Combat
{
    public enum CombatEventType
    {
        Hit,
        Explosion,
        ChainArc,
        EnemyKilled,
        PlayerHurt,
        GunOverheated,
        GunJammed,
        JunkCollected,

        /// <summary>치명타가 들어갔다. 같은 자리에 Hit도 함께 기록된다.</summary>
        CriticalHit,

        /// <summary>적이 탄을 쐈다(R-30). 효과음용.</summary>
        EnemyShot,

        /// <summary>플레이어 탄이 벽에 튕겼다(R-32).</summary>
        WallBounce,

        /// <summary>엘리트가 나왔다(R-36). 값은 최대 체력.</summary>
        EliteSpawned,

        /// <summary>탄이 방패에 막혔다(R-44). 값은 줄어든 뒤 들어간 피해. 같은 자리에 Hit도 함께 기록된다.</summary>
        ShieldBlocked,

        /// <summary>숨어 있던 적이 솟아올랐다(R-45). 이때부터 맞는다.</summary>
        EnemySurfaced,

        /// <summary>적이 바닥 밑으로 숨었다(R-45).</summary>
        EnemyBurrowed,

        /// <summary>적이 그 자리에서 터졌다(R-46). 값은 폭발 반경.</summary>
        EnemyExploded,

        /// <summary>적이 둘레의 적을 고쳤다(R-47). 값은 고치는 반경. 고친 적이 없어도 알린다.</summary>
        EnemyHealed,

        /// <summary>총이 한 번 쐈다. 여러 발이 한꺼번에 나가도 한 번이다. 값은 그 한 번의 피해 합(한 발 × 발 수 × 강화 배율). 효과음용.</summary>
        GunFired,

        /// <summary>젖은 적이 전기 연쇄를 배로 받았다(R-52). 값은 들어간 피해. 화면이 물보라 섞인 불꽃을 그린다.</summary>
        WetShock,

        /// <summary>과열되는 순간 플레이어 둘레에 증기가 터졌다(R-56). 값은 반경.</summary>
        SteamBlast,

        /// <summary>주인공이 맞아서 둘레에 반격이 터졌다(R-75). 값은 반경. 총 번호는 반격한 총.</summary>
        Retaliate,

        /// <summary>불타는 적에게서 둘레로 불이 번졌다(R-58). 값은 반경. 위치는 번진 적.</summary>
        BurnSpread,

        /// <summary>밀려난 적이 다른 적이나 벽에 부딪혔다(R-64). 값은 한 마리가 받은 피해. 위치는 부딪힌 곳.</summary>
        KnockbackImpact,

        /// <summary>
        /// 그동안 들어간 화상 피해를 묶어 알린다(R-65). 불붙은 적마다 <see cref="CombatRules.BurnReportInterval"/>초마다, 그리고 불이 꺼지거나
        /// 그 적이 부서질 때 남은 몫을 알린다. 값은 그 합(넘친 피해 포함, Hit과 같다). 위치는 그 적. 화상은 적중이 아니라서 Hit은 없다.
        /// </summary>
        BurnDamage,

        /// <summary>R-85: 적(보스)이 다음 단계로 넘어가기 시작했다(멈춰서 무적). Amount는 충격파 반경.</summary>
        StageShift,

        /// <summary>R-85: 새 단계가 시작됐다(충격파가 터진다). Amount는 충격파 반경.</summary>
        StageStarted,

        /// <summary>R-87 누전: 낙뢰가 예고됐다. Amount는 반경.</summary>
        StrikeWarned,

        /// <summary>R-87 누전: 낙뢰가 떨어졌다. Amount는 반경.</summary>
        StrikeLanded,
    }

    /// <summary>
    /// 한 스텝 동안 일어난 일. 전투 세계는 이벤트를 모아 두기만 하고, 연출은 프레젠테이션이 맡는다.
    /// 전투가 화면을 모르게 하는 단방향 통로다.
    /// </summary>
    public readonly struct CombatEvent
    {
        public readonly CombatEventType Type;
        public readonly Vec2 Position;

        /// <summary>선 모양 이벤트(전기 연쇄)의 끝점. 나머지는 Position과 같다.</summary>
        public readonly Vec2 Position2;

        /// <summary>피해량, 폭발 반경, 잡동사니 양 등 종류마다 뜻이 다르다.</summary>
        public readonly float Value;

        /// <summary>관련된 총 번호. 없으면 -1.</summary>
        public readonly int GunIndex;

        public CombatEvent(CombatEventType type, Vec2 position, Vec2 position2, float value, int gunIndex)
        {
            Type = type;
            Position = position;
            Position2 = position2;
            Value = value;
            GunIndex = gunIndex;
        }

        public static CombatEvent At(CombatEventType type, Vec2 position, float value = 0f, int gunIndex = -1) =>
            new CombatEvent(type, position, position, value, gunIndex);
    }

    public enum CombatOutcome
    {
        Ongoing,
        Cleared,
        PlayerDied,
    }

    /// <summary>한 스텝에 들어오는 플레이어 입력.</summary>
    public readonly struct CombatInput
    {
        public readonly Vec2 Move;

        public CombatInput(Vec2 move)
        {
            Move = move;
        }
    }
}

using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>탄이 적에게 맞았을 때 추가로 일어나는 일(Strategy).</summary>
    public interface IHitTrigger
    {
        void OnHit(HitInfo hit, IHitContext context);
    }

    /// <summary>적중 효과가 다룰 수 있는 대상. 전투 쪽의 적 클래스를 몰라도 되게 하는 추상화.</summary>
    public interface ICombatTarget
    {
        int Id { get; }

        Vec2 Position { get; }

        float Radius { get; }

        bool IsAlive { get; }
    }

    /// <summary>
    /// 적중 효과가 전투 세계에 할 수 있는 일. 전투 세계가 구현한다.
    /// 효과 쪽이 전투에 의존하지 않고 전투가 효과에 의존하게 만든다(DIP).
    /// </summary>
    public interface IHitContext
    {
        IRandom Random { get; }

        /// <summary>center에서 radius 안에 몸이 걸치는 살아 있는 대상을 results에 더한다.</summary>
        void QueryTargets(Vec2 center, float radius, List<ICombatTarget> results);

        /// <summary>적중 효과로 주는 피해. 이 피해는 다른 적중 효과를 다시 일으키지 않는다(R-08).</summary>
        void DealTriggerDamage(ICombatTarget target, float amount, int gunIndex);

        /// <summary>전기 연쇄 피해(R-52). 젖은 대상은 배로 받는다. 이 피해도 다른 적중 효과를 일으키지 않는다(R-08).</summary>
        void DealShockDamage(ICombatTarget target, float amount, int gunIndex);

        /// <summary>적신다(R-52). 이미 젖었으면 더 긴 남은 시간과 더 큰 배율을 남긴다.</summary>
        void ApplyWet(ICombatTarget target, float duration, float shockMultiplier);

        /// <summary>기름을 묻힌다(R-61). 이미 묻었으면 더 긴 남은 시간과 더 큰 배율을 남긴다.</summary>
        void ApplyOil(ICombatTarget target, float duration, float burnMultiplier);

        /// <summary>형광 표시를 한다(R-62). 이미 표시됐으면 더 긴 남은 시간과 더 큰 피해 비율을 남긴다.</summary>
        void ApplyMark(ICombatTarget target, float duration, float damageBonus);

        /// <summary>
        /// 불 번지기(R-58). source가 타고 있으면 반경 안(몸이 걸치면)의 다른 대상에게 같은 초당 피해·남은 시간의 화상을 붙인다(R-21 규칙대로 센 쪽이 남는다).
        /// 타고 있지 않으면 아무 일도 없다. 번진 수를 돌려준다.
        /// </summary>
        int SpreadBurn(ICombatTarget source, float radius, int gunIndex);

        void ApplySlow(ICombatTarget target, float slowFactor, float duration);

        /// <summary>화상(R-21). 이미 타고 있으면 더 센 쪽의 초당 피해와 더 긴 남은 시간을 남긴다.</summary>
        void ApplyBurn(ICombatTarget target, float damagePerSecond, float duration, int gunIndex);

        /// <summary>
        /// 밀치기(R-22). direction 쪽으로 distance만큼 짧게 밀려난다. direction이 0이면 플레이어 반대쪽으로 민다.
        /// </summary>
        void ApplyKnockback(ICombatTarget target, Vec2 direction, float distance, int gunIndex);

        void NotifyExplosion(Vec2 center, float radius, int gunIndex);

        void NotifyChainArc(Vec2 from, Vec2 to, int gunIndex);
    }

    /// <summary>
    /// 이 총으로 적을 부쉈을 때 일어나는 일(R-55). 빌드에는 적중 효과(<see cref="IHitTrigger"/>)로 함께 들어가고,
    /// 전투 세계가 적을 부순 총(마지막으로 피해를 준 총)의 효과 가운데 이것을 골라 부른다.
    /// </summary>
    public interface IKillTrigger
    {
        void OnKill(KillInfo kill, IHitContext context);
    }

    /// <summary>적 하나가 부서진 사건(R-55). 부순 총은 마지막으로 그 적에게 피해를 준 총이다(탄·폭발·연쇄·화상 모두).</summary>
    public readonly struct KillInfo
    {
        public readonly ICombatTarget Target;
        public readonly Vec2 Position;
        public readonly int GunIndex;

        /// <summary>부순 총의 지금 탄 피해(스탯). 처치 효과의 피해 기준이다.</summary>
        public readonly float GunDamage;

        public KillInfo(ICombatTarget target, Vec2 position, int gunIndex, float gunDamage)
        {
            Target = target;
            Position = position;
            GunIndex = gunIndex;
            GunDamage = gunDamage;
        }
    }

    /// <summary>탄 한 발이 적 하나에게 맞은 사건.</summary>
    public readonly struct HitInfo
    {
        public readonly ICombatTarget Target;
        public readonly Vec2 Position;

        /// <summary>실제로 들어간 탄 피해. 치명타면 배율이 곱해진 값이다.</summary>
        public readonly float Damage;

        public readonly int GunIndex;

        /// <summary>탄이 날아가던 방향(단위 벡터). 모르면 0.</summary>
        public readonly Vec2 Direction;

        public readonly bool IsCritical;

        public HitInfo(ICombatTarget target, Vec2 position, float damage, int gunIndex, Vec2 direction = default, bool isCritical = false)
        {
            Target = target;
            Position = position;
            Damage = damage;
            GunIndex = gunIndex;
            Direction = direction;
            IsCritical = isCritical;
        }
    }
}

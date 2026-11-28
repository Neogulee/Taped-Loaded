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

        void ApplySlow(ICombatTarget target, float slowFactor, float duration);

        void NotifyExplosion(Vec2 center, float radius, int gunIndex);

        void NotifyChainArc(Vec2 from, Vec2 to, int gunIndex);
    }

    /// <summary>탄 한 발이 적 하나에게 맞은 사건.</summary>
    public readonly struct HitInfo
    {
        public readonly ICombatTarget Target;
        public readonly Vec2 Position;
        public readonly float Damage;
        public readonly int GunIndex;

        public HitInfo(ICombatTarget target, Vec2 position, float damage, int gunIndex)
        {
            Target = target;
            Position = position;
            Damage = damage;
            GunIndex = gunIndex;
        }
    }
}

using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Effects
{
    /// <summary>적중하면 일정 확률로 가까운 적에게 전기가 튄다.</summary>
    public sealed class OnHitChainEffect : IRollableEffect
    {
        public OnHitChainEffect(float chance, int jumps, float range, float damageRatio)
        {
            Chance = chance;
            Jumps = jumps;
            Range = range;
            DamageRatio = damageRatio;
        }

        public float Chance { get; }

        public int Jumps { get; }

        public float Range { get; }

        public float DamageRatio { get; }

        public ChainTrigger CreateTrigger(float scale) =>
            new ChainTrigger(MathUtil.Clamp01(Chance * scale), Jumps, Range, DamageRatio * scale);

        public void ApplyTo(IBuildSink sink, float scale) => sink.AddHitTrigger(CreateTrigger(scale));

        public IPartEffect Lerp(IPartEffect other, float t)
        {
            OnHitChainEffect end = EffectRange.Expect<OnHitChainEffect>(other);
            return new OnHitChainEffect(
                MathUtil.Snap(MathUtil.Lerp(Chance, end.Chance, t), 0.01f),
                MathUtil.RoundToInt(MathUtil.Lerp(Jumps, end.Jumps, t)),
                MathUtil.Lerp(Range, end.Range, t),
                MathUtil.Snap(MathUtil.Lerp(DamageRatio, end.DamageRatio, t), 0.01f));
        }
    }

    public sealed class ChainTrigger : IHitTrigger
    {
        private readonly List<ICombatTarget> _buffer = new List<ICombatTarget>(32);
        private readonly HashSet<int> _visited = new HashSet<int>();

        public ChainTrigger(float chance, int jumps, float range, float damageRatio)
        {
            Chance = chance;
            Jumps = jumps;
            Range = range;
            DamageRatio = damageRatio;
        }

        public float Chance { get; }

        public int Jumps { get; }

        public float Range { get; }

        public float DamageRatio { get; }

        public void OnHit(HitInfo hit, IHitContext context)
        {
            if (Jumps <= 0 || context.Random.NextFloat() >= Chance) return;

            float damage = hit.Damage * DamageRatio;
            _visited.Clear();
            _visited.Add(hit.Target.Id);
            ICombatTarget current = hit.Target;
            Vec2 from = hit.Position;

            for (int jump = 0; jump < Jumps; jump++)
            {
                ICombatTarget next = FindNearestUnvisited(from, context);
                if (next == null) break;

                context.NotifyChainArc(from, next.Position, hit.GunIndex);
                context.DealTriggerDamage(next, damage, hit.GunIndex);
                _visited.Add(next.Id);
                current = next;
                from = current.Position;
            }
        }

        private ICombatTarget FindNearestUnvisited(Vec2 from, IHitContext context)
        {
            _buffer.Clear();
            context.QueryTargets(from, Range, _buffer);

            ICombatTarget best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _buffer.Count; i++)
            {
                ICombatTarget candidate = _buffer[i];
                if (!candidate.IsAlive || _visited.Contains(candidate.Id)) continue;
                float distance = Vec2.DistanceSquared(candidate.Position, from);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }

            return best;
        }
    }
}

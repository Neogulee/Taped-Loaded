namespace TapedLoaded.Domain.Effects
{
    /// <summary>
    /// 예상 DPS를 모으는 계산서(R-28). 기준은 "한 마리를 계속 쏠 때"다.
    /// 적중 효과 중 그 한 마리에게 피해를 더 주는 것(폭발, 화상)이 <see cref="IDamageEstimating"/>으로 자기 몫을 적는다.
    /// 여러 마리에게 가는 피해(관통·튕김·연쇄)와 피해가 없는 효과(둔화·밀치기)는 적지 않는다.
    /// 빌드에 효과를 모으는 <see cref="IBuildSink"/>와 같은 방식이라, 새 적중 효과도 이 클래스를 고치지 않고 끼어든다.
    /// </summary>
    public sealed class DamageEstimate
    {
        private float _perHitRatio;
        private float _burnRatio;
        private float _burnDuration;

        /// <param name="hitDamage">탄 한 발의 평균 피해(치명타 기대값 포함).</param>
        /// <param name="projectilesPerShot">한 번 쏠 때 나가는 탄 수.</param>
        /// <param name="shotsPerSecond">연사(초당 발사 횟수).</param>
        public DamageEstimate(float hitDamage, int projectilesPerShot, float shotsPerSecond)
        {
            HitDamage = hitDamage > 0f ? hitDamage : 0f;
            ProjectilesPerShot = projectilesPerShot > 0 ? projectilesPerShot : 0;
            ShotsPerSecond = shotsPerSecond > 0f ? shotsPerSecond : 0f;
        }

        public float HitDamage { get; }

        public int ProjectilesPerShot { get; }

        public float ShotsPerSecond { get; }

        /// <summary>탄만으로 내는 초당 피해.</summary>
        public float BulletDps => HitDamage * ProjectilesPerShot * ShotsPerSecond;

        /// <summary>
        /// 탄이 맞을 때마다 탄 피해의 <paramref name="ratio"/>만큼 더 준다.
        /// 폭발은 맞은 적도 휘말리므로(R-09) 한 마리 기준으로도 이만큼 더 들어간다.
        /// </summary>
        public void AddPerHitDamage(float ratio)
        {
            if (ratio > 0f) _perHitRatio += ratio;
        }

        /// <summary>
        /// 화상(R-21). 겹치지 않고 가장 센 초당 피해와 가장 긴 남은 시간이 남는다는 전투 규칙을 그대로 따른다.
        /// 다음 발이 오기 전에 꺼지면 그만큼 덜 탄다(유지율 = 연사 × 지속 시간, 최대 1).
        /// </summary>
        public void AddBurn(float damageRatioPerSecond, float duration)
        {
            if (damageRatioPerSecond <= 0f || duration <= 0f) return;
            if (damageRatioPerSecond > _burnRatio) _burnRatio = damageRatioPerSecond;
            if (duration > _burnDuration) _burnDuration = duration;
        }

        /// <summary>화상이 한 마리에게 주는 초당 피해.</summary>
        public float BurnDps
        {
            get
            {
                float uptime = ShotsPerSecond * _burnDuration;
                if (uptime > 1f) uptime = 1f;
                return HitDamage * _burnRatio * uptime;
            }
        }

        /// <summary>탄 + 폭발 + 화상.</summary>
        public float Total => BulletDps * (1f + _perHitRatio) + BurnDps;
    }

    /// <summary>한 마리를 계속 쏠 때 피해를 더하는 적중 효과. 예상 DPS 계산에 자기 몫을 적는다(R-28).</summary>
    public interface IDamageEstimating
    {
        void Estimate(DamageEstimate estimate);
    }
}

using System;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Stats;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>한 번 쏜 결과.</summary>
    public readonly struct FireResult
    {
        public readonly bool Overheated;
        public readonly bool Jammed;

        public FireResult(bool overheated, bool jammed)
        {
            Overheated = overheated;
            Jammed = jammed;
        }
    }

    /// <summary>이번 발을 얼마나 세게 쏘는지(R-31). 탄을 만들 때 피해에 곱하고, 강해진 탄은 크게 만든다.</summary>
    public readonly struct ShotBoost
    {
        public static readonly ShotBoost None = new ShotBoost(1f, false);

        public readonly float DamageMultiplier;

        /// <summary>과열 뒤 탄이나 큰 탄. 크게 그리고 크게 맞힌다.</summary>
        public readonly bool Empowered;

        public ShotBoost(float damageMultiplier, bool empowered)
        {
            DamageMultiplier = damageMultiplier;
            Empowered = empowered;
        }
    }

    /// <summary>
    /// 전투 중 총 한 자루의 사격 상태: 쿨다운, 열기, 과열, 고장(R-05, R-06), 강해지는 탄(R-31).
    /// 부품이 바뀌어 빌드가 새로 나와도 열기는 그대로 이어진다.
    /// </summary>
    public sealed class GunMount
    {
        private int _buildVersion = -1;

        public GunMount(int index, Gun gun, Vec2 offset)
        {
            Index = index;
            Gun = gun ?? throw new ArgumentNullException(nameof(gun));
            Offset = offset;
            Aim = offset.SqrMagnitude > 0f ? offset.Normalized : new Vec2(1f, 0f);
            RefreshBuild();
        }

        public int Index { get; }

        public Gun Gun { get; }

        /// <summary>플레이어 중심에서 총이 달린 위치.</summary>
        public Vec2 Offset { get; }

        /// <summary>
        /// 마지막으로 쏜 방향(길이 1). 아직 안 쐈으면 몸 바깥쪽(Offset 방향)이다. 규칙에는 쓰지 않고 화면이 총을 돌려 그릴 때 쓴다.
        /// 겨눌 적이 없으면 마지막 방향을 그대로 둔다.
        /// </summary>
        public Vec2 Aim { get; private set; }

        public GunBuild Build { get; private set; }

        public float Heat { get; private set; }

        public bool IsOverheated { get; private set; }

        public float JamTimer { get; private set; }

        public bool IsJammed => JamTimer > 0f;

        public float Cooldown { get; private set; }

        /// <summary>이 전투에서 쏜 횟수(한 번에 여러 발이 나가도 한 번). 큰 탄 차례를 셀 때 쓴다.</summary>
        public int ShotsFired { get; private set; }

        /// <summary>남은 과열 뒤 탄 수. 과열 뒤 탄 피해가 있는 총이 과열에서 풀릴 때 채워진다.</summary>
        public int BurstShotsLeft { get; private set; }

        public float HeatRatio => Heat / Build.Stats.HeatCapacity;

        public bool CanFire => !IsOverheated && !IsJammed && Cooldown <= 0f;

        public float CurrentJamChance(GunRules rules) => rules.JamChance(Build.Stats.MalfunctionChance, HeatRatio);

        /// <summary>총의 부품이 바뀌었으면 새 빌드를 받는다.</summary>
        /// <summary>이번에 쏠 방향을 남긴다(<see cref="Aim"/>). 길이가 0이면 무시한다.</summary>
        internal void PointAt(Vec2 aim)
        {
            if (aim.SqrMagnitude > 0f) Aim = aim.Normalized;
        }

        public void RefreshBuild()
        {
            if (Build != null && _buildVersion == Gun.Version) return;
            Build = Gun.Build;
            _buildVersion = Gun.Version;
            if (Heat > Build.Stats.HeatCapacity) Heat = Build.Stats.HeatCapacity;
        }

        /// <summary>시간 경과: 냉각, 과열 해제, 고장 회복, 쿨다운.</summary>
        public void Tick(float deltaTime, GunRules rules)
        {
            GunStats stats = Build.Stats;
            float cooling = stats.CoolingRate * (IsOverheated ? rules.OverheatCoolingMultiplier : 1f);
            Heat = MathUtil.Max(0f, Heat - cooling * deltaTime);

            if (IsOverheated && Heat <= stats.HeatCapacity * rules.OverheatRecoverRatioFor(stats))
            {
                IsOverheated = false;
                if (stats.OverheatBurstBonus > 0f) BurstShotsLeft = MathUtil.Max(0, rules.OverheatBurstShots);
            }

            if (JamTimer > 0f) JamTimer = MathUtil.Max(0f, JamTimer - deltaTime);

            // 0 아래로는 한 스텝만큼만 내려간다. 오래 쉬었다고 몰아 쏘지 않게.
            if (Cooldown > 0f) Cooldown -= deltaTime;
        }

        /// <summary>
        /// 지금 쏘면 얼마나 센지(R-31). 쏘기 전에 묻는다. 상태는 바꾸지 않는다.
        /// 뜨거울수록 피해는 쏘기 직전 열 비율만큼, 과열 뒤 탄과 큰 탄은 각자 곱한다.
        /// </summary>
        public ShotBoost NextShotBoost(GunRules rules)
        {
            GunStats stats = Build.Stats;
            float multiplier = 1f;
            bool empowered = false;

            if (stats.HeatDamageBonus > 0f) multiplier *= 1f + stats.HeatDamageBonus * MathUtil.Clamp01(HeatRatio);

            if (stats.OverheatBurstBonus > 0f && BurstShotsLeft > 0)
            {
                multiplier *= 1f + stats.OverheatBurstBonus;
                empowered = true;
            }

            if (stats.BigShotBonus > 0f && IsBigShotNext(rules))
            {
                multiplier *= 1f + stats.BigShotBonus;
                empowered = true;
            }

            return multiplier == 1f && !empowered ? ShotBoost.None : new ShotBoost(multiplier, empowered);
        }

        /// <summary>다음 발이 큰 탄 차례인지. 4발 간격이면 4번째, 8번째….</summary>
        public bool IsBigShotNext(GunRules rules) =>
            rules.BigShotInterval > 0 && (ShotsFired + 1) % rules.BigShotInterval == 0;

        /// <summary>한 번 쐈다고 기록하고 열기·고장 결과를 돌려준다. 탄 생성은 전투 세계가 한다.</summary>
        public FireResult RegisterShot(GunRules rules, IRandom random)
        {
            GunStats stats = Build.Stats;
            Cooldown += 1f / stats.FireRate;
            ShotsFired++;
            if (BurstShotsLeft > 0) BurstShotsLeft--;

            Heat += stats.HeatPerShot;
            bool overheated = false;
            if (Heat >= stats.HeatCapacity)
            {
                Heat = stats.HeatCapacity;
                IsOverheated = true;
                overheated = true;
            }

            bool jammed = false;
            float jamChance = rules.JamChance(stats.MalfunctionChance, HeatRatio);
            if (jamChance > 0f && random.NextFloat() < jamChance)
            {
                JamTimer = rules.JamDuration;
                jammed = true;
            }

            return new FireResult(overheated, jammed);
        }
    }
}

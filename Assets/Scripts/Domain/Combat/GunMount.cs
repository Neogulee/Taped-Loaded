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

    /// <summary>
    /// 전투 중 총 한 자루의 사격 상태: 쿨다운, 열기, 과열, 고장(R-05, R-06).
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
            RefreshBuild();
        }

        public int Index { get; }

        public Gun Gun { get; }

        /// <summary>플레이어 중심에서 총이 달린 위치.</summary>
        public Vec2 Offset { get; }

        public GunBuild Build { get; private set; }

        public float Heat { get; private set; }

        public bool IsOverheated { get; private set; }

        public float JamTimer { get; private set; }

        public bool IsJammed => JamTimer > 0f;

        public float Cooldown { get; private set; }

        public float HeatRatio => Heat / Build.Stats.HeatCapacity;

        public bool CanFire => !IsOverheated && !IsJammed && Cooldown <= 0f;

        public float CurrentJamChance(GunRules rules) => rules.JamChance(Build.Stats.MalfunctionChance, HeatRatio);

        /// <summary>총의 부품이 바뀌었으면 새 빌드를 받는다.</summary>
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

            if (IsOverheated && Heat <= stats.HeatCapacity * rules.OverheatRecoverRatio)
            {
                IsOverheated = false;
            }

            if (JamTimer > 0f) JamTimer = MathUtil.Max(0f, JamTimer - deltaTime);

            // 0 아래로는 한 스텝만큼만 내려간다. 오래 쉬었다고 몰아 쏘지 않게.
            if (Cooldown > 0f) Cooldown -= deltaTime;
        }

        /// <summary>한 번 쐈다고 기록하고 열기·고장 결과를 돌려준다. 탄 생성은 전투 세계가 한다.</summary>
        public FireResult RegisterShot(GunRules rules, IRandom random)
        {
            GunStats stats = Build.Stats;
            Cooldown += 1f / stats.FireRate;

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

using System.Collections.Generic;
using System.Text;

namespace TapedLoaded.Playtest
{
    /// <summary>스테이지(전투 한 판) 기록.</summary>
    public sealed class StageLog
    {
        public int Index;
        public string Room = "";
        public bool IsBoss;
        public string BossName = "";
        public float Seconds;
        public float HpMin = 100f;
        public float DamageTaken;
        public int Hits;
        public readonly Dictionary<string, float> DamageBySource = new Dictionary<string, float>();
        public int Kills;
        public int Junk;
        public int Rewards;
        public int MaxEnemies;
        public int MaxProjectiles;
        public int MaxEnemyShots;
        public int MaxHazards;
        public int MaxPickups;
        public float GunSeconds;
        public float OverheatedGunSeconds;
        public int Overheats;
        public int ElitesSpawned;
        public bool Died;
        public bool Cleared;
        public string DeathCause = "";
        public float BossHealthLeft = -1f;

        /// <summary>보상 화면이 전투를 끊은 시각들(초).</summary>
        public readonly List<float> RewardTimes = new List<float>();
    }

    public sealed class PickLog
    {
        public string Part = "";
        public int Rarity;
        public int Gun;
        public string Where = ""; // 보상·작업대
        public int Stage;
    }

    /// <summary>한 판 기록.</summary>
    public sealed class RunLog
    {
        public string Persona = "";
        public ulong Seed;
        public bool Victory;
        public bool Aborted;
        public string AbortReason = "";
        public int StageReached;
        public readonly List<StageLog> Stages = new List<StageLog>();
        public readonly List<PickLog> Picks = new List<PickLog>();
        public readonly List<string> Bagged = new List<string>();
        public readonly List<string> Bought = new List<string>();
        public int Rerolls;
        public int Skips;
        public int Scrapped;
        public int ShopVisits;
        public int ShopVisitsAffordable;
        public int Reinforces;
        public int ScrapEnd;
        public int ScrapEarnedSkip;
        public int ScrapPeak;
        public int RejectedActions; // 화면이 거절한 행동(고철 부족 등). 마구 누르는 사람에게는 정상
        public int InvalidProbes;   // 일부러 넣은 잘못된 입력
        public int GunInfoOpened;
        public readonly List<string> Anomalies = new List<string>();
        public readonly List<string> FinalGuns = new List<string>();
        public int FinalOverloadedGuns;
        public double WallSeconds;
        public double MaxTickMs;
        public double MaxTickMsWarm; // 판 처음 10초(JIT 데우기)를 뺀 것
        public long CombatSteps;
        public StringBuilder Transcript;
        public readonly Dictionary<string, int> Offered = new Dictionary<string, int>();
        public string LastOfferKey = "";

        public void Anomaly(string text)
        {
            if (Anomalies.Count < 40) Anomalies.Add(text);
        }
    }
}

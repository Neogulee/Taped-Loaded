using System;

namespace TapedLoaded.App.Models
{
    // 화면에 그대로 그릴 수 있게 가공한 데이터(DTO). 뷰는 도메인 객체를 직접 만지지 않는다.

    /// <summary>부품 효과 한 줄. 범위가 있는 줄이면 Range에 "20~35%" 같은 글이 들어 있다(R-20).</summary>
    public sealed class EffectLineViewModel
    {
        /// <summary>굴린 값. 예) "피해 +27%"</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>범위. 고정 효과면 빈 문자열. 뷰가 보여 줄지 정한다.</summary>
        public string Range { get; set; } = string.Empty;

        public bool IsDrawback { get; set; }

        public bool HasRange => !string.IsNullOrEmpty(Range);
    }

    public sealed class PartCardViewModel
    {
        public int InstanceId { get; set; }

        /// <summary>부품 종류 id. 예) "spring". 뷰가 부품 그림(part-spring)을 찾을 때 쓴다.</summary>
        public string PartId { get; set; } = string.Empty;

        /// <summary>예) "스프링"</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>예) "희귀". 희귀도를 지정하지 않은 부품이면 빈 문자열.</summary>
        public string RarityName { get; set; } = string.Empty;

        /// <summary>0이 가장 흔하다. 뷰가 색을 고를 때 쓴다.</summary>
        public int RarityRank { get; set; }

        public string Flavor { get; set; } = string.Empty;

        /// <summary>효과 줄 다음에 부작용 줄. 부품 하나에 3줄까지다(R-24).</summary>
        public EffectLineViewModel[] Lines { get; set; } = Array.Empty<EffectLineViewModel>();

        public string WeightText { get; set; } = string.Empty;

        public string[] Tags { get; set; } = Array.Empty<string>();

        public int SellValue { get; set; }
    }

    public sealed class GunCardViewModel
    {
        public int Index { get; set; }

        public string Name { get; set; } = string.Empty;

        public string ColorHex { get; set; } = "#FFFFFF";

        /// <summary>예) "DPS 38". 이름 옆에 크게 쓴다(R-28).</summary>
        public string DpsText { get; set; } = string.Empty;

        /// <summary>
        /// 피해·공속, 사거리·관통·튕김(·벽 튕김), 탄속·탄 크기, 치명타, 강해지는 탄, 적중 효과, 부품 조건.
        /// 열과 적재는 따로 둔다.
        /// </summary>
        public string[] StatLines { get; set; } = Array.Empty<string>();

        /// <summary>예) "열: 계속 쏘면 28초 뒤 과열"</summary>
        public string HeatText { get; set; } = string.Empty;

        /// <summary>계속 쏘면 과열되는 빌드인지.</summary>
        public bool HeatWarning { get; set; }

        public string LoadText { get; set; } = string.Empty;

        public float LoadRatio { get; set; }

        public bool Overloaded { get; set; }

        public PartCardViewModel[] Parts { get; set; } = Array.Empty<PartCardViewModel>();
    }

    /// <summary>방 후보 카드 하나(UC-02). 방에서 무엇이 나오는지를 글 한 줄 대신 꼬리표·부품·적으로 나눠 보여 준다.</summary>
    public sealed class StageOptionViewModel
    {
        public string Title { get; set; } = string.Empty;

        public string KindLabel { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public bool IsBoss { get; set; }

        /// <summary>전투 때 깔리는 바닥 색(R-29). 카드 머리띠를 이 색으로 칠한다.</summary>
        public string FloorColorHex { get; set; } = "#FFFFFF";

        /// <summary>이 방에서 많이 나오는 꼬리표. 루트 가중치 합이 큰 순서로 최대 3개.</summary>
        public StageTagViewModel[] Tags { get; set; } = Array.Empty<StageTagViewModel>();

        /// <summary>잘 나오는 부품. 루트 가중치가 큰 순서(같으면 희귀한 것 먼저)로 최대 6개.</summary>
        public StageLootViewModel[] Loot { get; set; } = Array.Empty<StageLootViewModel>();

        /// <summary><see cref="Loot"/>에 다 싣지 못한 잘 나오는 부품 수.</summary>
        public int MoreLootCount { get; set; }

        /// <summary>나오는 졸개. 많이 나오는 순서.</summary>
        public StageEnemyViewModel[] Enemies { get; set; } = Array.Empty<StageEnemyViewModel>();

        /// <summary>보스 방의 보스. 전투 방이면 null.</summary>
        public StageEnemyViewModel Boss { get; set; }
    }

    public sealed class StageTagViewModel
    {
        /// <summary>예) "화염"</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>지금 총에 붙은 부품 가운데 이 꼬리표가 있는 것이 있는지. 꼬리표를 모으는 부품과 이어 보라는 표시다.</summary>
        public bool InBuild { get; set; }
    }

    public sealed class StageLootViewModel
    {
        public string Title { get; set; } = string.Empty;

        public int RarityRank { get; set; }
    }

    public sealed class StageEnemyViewModel
    {
        /// <summary>EnemyDefinition.Id. 화면이 그림을 찾을 때 쓴다.</summary>
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        /// <summary>그림이 없을 때 대신 칠할 색.</summary>
        public string ColorHex { get; set; } = "#FFFFFF";

        /// <summary>졸개 가운데 이 적이 나올 몫(0~1). 보스는 1.</summary>
        public float Share { get; set; }
    }

    public sealed class StageSelectViewModel
    {
        public int StageNumber { get; set; }

        public int TotalStages { get; set; }

        public StageOptionViewModel[] Options { get; set; } = Array.Empty<StageOptionViewModel>();

        public int Scrap { get; set; }

        public int BagCount { get; set; }

        public GunCardViewModel[] Guns { get; set; } = Array.Empty<GunCardViewModel>();
    }

    /// <summary>"이 부품을 이 총에 붙이면" 미리보기. 보상 화면의 붙이기 버튼에 그대로 쓴다.</summary>
    public sealed class GunPreviewViewModel
    {
        public int GunIndex { get; set; }

        public string GunName { get; set; } = string.Empty;

        /// <summary>붙이면 이름이 바뀌는 경우의 새 이름(R-35). 예) "노란 산탄총". 그대로면 빈 문자열.</summary>
        public string NewName { get; set; } = string.Empty;

        public string ColorHex { get; set; } = "#FFFFFF";

        /// <summary>예) "DPS 25 → 31 (+24%)"</summary>
        public string DpsText { get; set; } = string.Empty;

        /// <summary>DPS가 오르면 1, 내리면 -1, 거의 같으면 0.</summary>
        public int DpsTrend { get; set; }

        /// <summary>예) "열: 28초 뒤 과열 → 3초 뒤 과열", "열: 그대로 (과열 없음)"</summary>
        public string HeatText { get; set; } = string.Empty;

        /// <summary>열 사정이 나아지면 1, 나빠지면 -1, 그대로면 0. 그대로인 줄은 흐리게 그린다.</summary>
        public int HeatTrend { get; set; }

        /// <summary>붙인 뒤 계속 쏘면 과열되는지.</summary>
        public bool HeatWarning { get; set; }

        /// <summary>예) "적재 3.0 → 4.0 / 6.0"</summary>
        public string LoadText { get; set; } = string.Empty;

        public bool Overloaded { get; set; }

        /// <summary>DPS·열·적재 말고 바뀌는 것. 예) "+화상 · 관통 1 → 3". 없으면 빈 문자열.</summary>
        public string ExtraText { get; set; } = string.Empty;
    }

    public sealed class RewardViewModel
    {
        public PartCardViewModel[] Options { get; set; } = Array.Empty<PartCardViewModel>();

        /// <summary>[후보 번호][총 번호] 미리보기.</summary>
        public GunPreviewViewModel[][] Previews { get; set; } = Array.Empty<GunPreviewViewModel[]>();

        public GunCardViewModel[] Guns { get; set; } = Array.Empty<GunCardViewModel>();

        public int Scrap { get; set; }

        public int RerollCost { get; set; }

        public bool CanReroll { get; set; }

        public int SkipValue { get; set; }

        /// <summary>이 보상 다음에 더 남은 보상 수.</summary>
        public int RemainingAfterThis { get; set; }

        public string Message { get; set; }
    }

    /// <summary>작업대의 총 보강 버튼 하나(R-34).</summary>
    public sealed class ReinforceOptionViewModel
    {
        /// <summary>예) "적재 한도 +1 (고철 8)"</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>예) "보강 2회". 아직 안 했으면 빈 문자열.</summary>
        public string LevelText { get; set; } = string.Empty;

        public int Cost { get; set; }

        public bool Affordable { get; set; }
    }

    public sealed class WorkbenchViewModel
    {
        public string Header { get; set; } = string.Empty;

        public GunCardViewModel[] Guns { get; set; } = Array.Empty<GunCardViewModel>();

        /// <summary>총마다 보강 버튼. 순서는 <see cref="Guns"/>와 같다.</summary>
        public ReinforceOptionViewModel[] Reinforce { get; set; } = Array.Empty<ReinforceOptionViewModel>();

        /// <summary>[가방 번호][총 번호] 붙이기 미리보기. 보상 화면과 같은 내용이다.</summary>
        public GunPreviewViewModel[][] BagPreviews { get; set; } = Array.Empty<GunPreviewViewModel[]>();

        public PartCardViewModel[] Bag { get; set; } = Array.Empty<PartCardViewModel>();

        public int Scrap { get; set; }

        /// <summary>고물상에 들를 수 있는지(R-38). 스테이지를 끝낸 뒤 작업대에서는 늘 열려 있다.</summary>
        public bool ShopOpen { get; set; }

        public int NextStageNumber { get; set; }

        public int TotalStages { get; set; }

        public string Message { get; set; }
    }

    public sealed class ShopItemViewModel
    {
        public PartCardViewModel Part { get; set; } = new PartCardViewModel();

        public int Price { get; set; }

        public bool Sold { get; set; }

        public bool Affordable { get; set; }

        /// <summary>사서 총마다 붙였을 때의 미리보기([총 번호]). 팔린 부품은 비어 있다.</summary>
        public GunPreviewViewModel[] Previews { get; set; } = Array.Empty<GunPreviewViewModel>();
    }

    public sealed class ShopViewModel
    {
        public ShopItemViewModel[] Items { get; set; } = Array.Empty<ShopItemViewModel>();

        public int Scrap { get; set; }

        public string Message { get; set; }
    }

    public sealed class GunHudViewModel
    {
        public string Name { get; set; } = string.Empty;

        public string ColorHex { get; set; } = "#FFFFFF";

        public float HeatRatio { get; set; }

        public bool Overheated { get; set; }

        public bool Jammed { get; set; }

        /// <summary>지금 열 기준으로 다음 발이 고장 날 확률.</summary>
        public float JamChance { get; set; }

        public bool Overloaded { get; set; }

        /// <summary>예상 DPS(R-28). 전투 중에도 총 성능을 한눈에 보게 한다. 자세한 건 총 정보(Tab).</summary>
        public float Dps { get; set; }

        /// <summary>강해지는 탄(R-31) 상태. 예) "열 피해 +45%", "강화 탄 3발", "큰 탄까지 2발". 없으면 빈 문자열.</summary>
        public string BoostText { get; set; } = string.Empty;
    }

    public sealed class HudViewModel
    {
        public float Health { get; set; }

        public float MaxHealth { get; set; }

        public string StageTitle { get; set; } = string.Empty;

        public string GoalText { get; set; } = string.Empty;

        public float GoalProgress { get; set; }

        public float RewardProgress { get; set; }

        /// <summary>다음 보상까지 모은 잡동사니와 필요한 양(R-10). 예) 5 / 8</summary>
        public int Junk { get; set; }

        public int JunkNeeded { get; set; }

        public int PendingRewards { get; set; }

        public int Scrap { get; set; }

        public int Kills { get; set; }

        public GunHudViewModel[] Guns { get; set; } = Array.Empty<GunHudViewModel>();

        public bool BossActive { get; set; }

        public string BossName { get; set; } = string.Empty;

        public float BossHealthRatio { get; set; }

        /// <summary>살아 있는 엘리트 수(R-36). 0이 아니면 HUD가 알린다.</summary>
        public int EliteAlive { get; set; }
    }

    /// <summary>UC-10 총 정보 화면. 총마다 전체 스탯과 붙은 부품을 담는다.</summary>
    public sealed class GunInfoViewModel
    {
        public GunCardViewModel[] Guns { get; set; } = Array.Empty<GunCardViewModel>();

        public int StageNumber { get; set; }

        public int TotalStages { get; set; }

        public int Scrap { get; set; }

    }

    public sealed class ResultViewModel
    {
        public bool Victory { get; set; }

        public string Title { get; set; } = string.Empty;

        public string[] Lines { get; set; } = Array.Empty<string>();
    }
}

using System;

namespace TapedLoaded.App.Models
{
    // 화면에 그대로 그릴 수 있게 가공한 데이터(DTO). 뷰는 도메인 객체를 직접 만지지 않는다.

    public sealed class PartCardViewModel
    {
        public int InstanceId { get; set; }

        /// <summary>예) "녹슨 스프링"</summary>
        public string Title { get; set; } = string.Empty;

        public string RarityName { get; set; } = string.Empty;

        /// <summary>0이 가장 나쁜 상태. 뷰가 색을 고를 때 쓴다.</summary>
        public int RarityRank { get; set; }

        public string Flavor { get; set; } = string.Empty;

        public string[] Benefits { get; set; } = Array.Empty<string>();

        public string[] Drawbacks { get; set; } = Array.Empty<string>();

        public string WeightText { get; set; } = string.Empty;

        public string[] Tags { get; set; } = Array.Empty<string>();

        /// <summary>시너지가 나는 총이 있으면 안내 문구, 없으면 null.</summary>
        public string SynergyHint { get; set; }

        public int SellValue { get; set; }
    }

    public sealed class GunCardViewModel
    {
        public int Index { get; set; }

        public string Name { get; set; } = string.Empty;

        public string ColorHex { get; set; } = "#FFFFFF";

        public string[] StatLines { get; set; } = Array.Empty<string>();

        public string LoadText { get; set; } = string.Empty;

        public float LoadRatio { get; set; }

        public bool Overloaded { get; set; }

        /// <summary>계속 쏘면 과열되는 빌드인지.</summary>
        public bool HeatWarning { get; set; }

        public PartCardViewModel[] Parts { get; set; } = Array.Empty<PartCardViewModel>();
    }

    public sealed class StageOptionViewModel
    {
        public string Title { get; set; } = string.Empty;

        public string KindLabel { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;
    }

    public sealed class StageSelectViewModel
    {
        public int StageNumber { get; set; }

        public int TotalStages { get; set; }

        public StageOptionViewModel[] Options { get; set; } = Array.Empty<StageOptionViewModel>();

        public int Scrap { get; set; }

        public int Screwdrivers { get; set; }

        public int BagCount { get; set; }

        public GunCardViewModel[] Guns { get; set; } = Array.Empty<GunCardViewModel>();
    }

    public sealed class RewardViewModel
    {
        public PartCardViewModel[] Options { get; set; } = Array.Empty<PartCardViewModel>();

        public GunCardViewModel[] Guns { get; set; } = Array.Empty<GunCardViewModel>();

        public int Scrap { get; set; }

        public int RerollCost { get; set; }

        public bool CanReroll { get; set; }

        public int SkipValue { get; set; }

        /// <summary>이 보상 다음에 더 남은 보상 수.</summary>
        public int RemainingAfterThis { get; set; }

        public string Message { get; set; }
    }

    public sealed class WorkbenchViewModel
    {
        public string Header { get; set; } = string.Empty;

        public GunCardViewModel[] Guns { get; set; } = Array.Empty<GunCardViewModel>();

        public PartCardViewModel[] Bag { get; set; } = Array.Empty<PartCardViewModel>();

        public int Scrap { get; set; }

        public int Screwdrivers { get; set; }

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
    }

    public sealed class ShopViewModel
    {
        public ShopItemViewModel[] Items { get; set; } = Array.Empty<ShopItemViewModel>();

        public int ScrewdriverPrice { get; set; }

        public bool CanAffordScrewdriver { get; set; }

        public int Scrap { get; set; }

        public int Screwdrivers { get; set; }

        public GunCardViewModel[] Guns { get; set; } = Array.Empty<GunCardViewModel>();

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
    }

    public sealed class HudViewModel
    {
        public float Health { get; set; }

        public float MaxHealth { get; set; }

        public string StageTitle { get; set; } = string.Empty;

        public string GoalText { get; set; } = string.Empty;

        public float GoalProgress { get; set; }

        public float RewardProgress { get; set; }

        public int PendingRewards { get; set; }

        public int Scrap { get; set; }

        public int Kills { get; set; }

        public GunHudViewModel[] Guns { get; set; } = Array.Empty<GunHudViewModel>();

        public bool BossActive { get; set; }

        public string BossName { get; set; } = string.Empty;

        public float BossHealthRatio { get; set; }
    }

    public sealed class ResultViewModel
    {
        public bool Victory { get; set; }

        public string Title { get; set; } = string.Empty;

        public string[] Lines { get; set; } = Array.Empty<string>();
    }
}

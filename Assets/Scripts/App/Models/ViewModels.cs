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

        /// <summary>효과 줄 다음에 부작용 줄. 부품 하나에 2줄까지다(R-70).</summary>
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

        /// <summary>한 줄 요약. 예) "피해 18 × 1발 · 공속 12". 작업대·방 고르기의 좁은 총 칸에 쓴다.</summary>
        public string SummaryText { get; set; } = string.Empty;

        /// <summary>총 정보(R-27)의 기초 능력치 여섯(피해·탄 수·공속·사거리·탄속·탄 크기), 늘 다(R-49). 전과 후가 같은 줄이다.</summary>
        public GunStatLineViewModel[] BasicStats { get; set; } = Array.Empty<GunStatLineViewModel>();

        /// <summary>
        /// 총 정보의 특수 수치. 기본값에서 달라진 것만(관통 0, 치명 0% 같은 줄은 없다): 공격 방식, 관통·튕김·벽 튕김·유도, 치명타,
        /// 강해지는 탄, 과열 풀리는 열, 적중 효과, 부품 조건, 고장(R-49). 열과 적재는 따로 둔다.
        /// </summary>
        public string[] SpecialLines { get; set; } = Array.Empty<string>();

        /// <summary>예) "열: 계속 쏘면 28초 뒤 과열"</summary>
        public string HeatText { get; set; } = string.Empty;

        /// <summary>계속 쏘면 과열되는 빌드인지.</summary>
        public bool HeatWarning { get; set; }

        public string LoadText { get; set; } = string.Empty;

        public float LoadRatio { get; set; }

        public bool Overloaded { get; set; }

        public PartCardViewModel[] Parts { get; set; } = Array.Empty<PartCardViewModel>();
    }

    /// <summary>일시 정지 화면(UC-12).</summary>
    public sealed class PauseViewModel
    {
        /// <summary>어디까지 왔는지 한 줄. 예) "3/7 스테이지 · 보통".</summary>
        public string Progress { get; set; } = string.Empty;

        /// <summary>조작 안내 줄들.</summary>
        public string[] Controls { get; set; } = Array.Empty<string>();
    }

    /// <summary>시작 화면의 난이도 카드 하나(R-84).</summary>
    public sealed class DifficultyOptionViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        /// <summary>보통과 다른 점. "적 체력 +15%" 같은 줄. 보통이면 비어 있다.</summary>
        public string[] Changes { get; set; } = Array.Empty<string>();

        /// <summary>이 난이도의 기록 한 줄. 해 본 적이 없으면 "아직 기록 없음".</summary>
        public string RecordLine { get; set; } = string.Empty;

        /// <summary>이 난이도에서 이긴 적이 있다.</summary>
        public bool Cleared { get; set; }

        public bool Selected { get; set; }
    }

    /// <summary>시작 화면(UC-11).</summary>
    public sealed class TitleViewModel
    {
        public string Title { get; set; } = string.Empty;

        public string Tagline { get; set; } = string.Empty;

        public DifficultyOptionViewModel[] Difficulties { get; set; } = Array.Empty<DifficultyOptionViewModel>();

        public int SelectedIndex { get; set; }

        /// <summary>시작 버튼 글. 예) "야근으로 시작".</summary>
        public string StartText { get; set; } = string.Empty;

        /// <summary>조작 안내 줄들.</summary>
        public string[] Controls { get; set; } = Array.Empty<string>();
    }

    /// <summary>
    /// UC-02 다음 방 보기(R-68). 런이 정해 둔 다음 방 하나와 스테이지 진행, 지금 총 요약.
    /// 고르는 화면이 아니라서 후보 목록이 없고, 자잘한 숫자(적이 나올 몫 % 같은 것)는 싣지 않는다.
    /// </summary>
    public sealed class StagePreviewViewModel
    {
        /// <summary>R-84: 보통이 아닐 때만 난이도 이름. 보통이면 빈 문자열.</summary>
        public string DifficultyName { get; set; } = string.Empty;

        public int StageNumber { get; set; }

        public int TotalStages { get; set; }

        public StageRoomViewModel Room { get; set; } = new StageRoomViewModel();

        public int Scrap { get; set; }

        public int BagCount { get; set; }

        public GunCardViewModel[] Guns { get; set; } = Array.Empty<GunCardViewModel>();
    }

    /// <summary>방 카드 하나: 이름, 바닥 색, 나오는 적(많이 나오는 순서), 보스 방이면 보스.</summary>
    public sealed class StageRoomViewModel
    {
        public string Title { get; set; } = string.Empty;

        /// <summary>예) "전투", "보스"</summary>
        public string KindLabel { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public bool IsBoss { get; set; }

        /// <summary>R-87: 이 방에 걸린 사건의 이름. 없으면 빈 문자열.</summary>
        public string TwistName { get; set; } = string.Empty;

        public string TwistDescription { get; set; } = string.Empty;

        /// <summary>R-87: 사건이 바꾸는 것. "적 빠르기 +20%" 같은 줄.</summary>
        public string[] TwistChanges { get; set; } = Array.Empty<string>();

        /// <summary>전투 때 깔리는 바닥 색(R-29). 카드 머리띠를 이 색으로 칠한다.</summary>
        public string FloorColorHex { get; set; } = "#FFFFFF";

        /// <summary>나오는 졸개. 많이 나오는 순서이고, 몫(%)은 보여 주지 않는다.</summary>
        public StageEnemyViewModel[] Enemies { get; set; } = Array.Empty<StageEnemyViewModel>();

        /// <summary>보스 방의 보스. 전투 방이면 null.</summary>
        public StageEnemyViewModel Boss { get; set; }
    }

    public sealed class StageEnemyViewModel
    {
        /// <summary>EnemyDefinition.Id. 화면이 그림을 찾을 때 쓴다.</summary>
        public string Id { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        /// <summary>그림이 없을 때 대신 칠할 색.</summary>
        public string ColorHex { get; set; } = "#FFFFFF";
    }

    /// <summary>"이 부품을 이 총에 붙이면" 미리보기. 보상 화면의 붙이기 버튼에 그대로 쓴다.</summary>
    public sealed class GunPreviewViewModel
    {
        public int GunIndex { get; set; }

        public string GunName { get; set; } = string.Empty;

        /// <summary>붙이면 이름이 바뀌는 경우의 새 이름(R-35). 예) "노란 산탄총". 그대로면 빈 문자열.</summary>
        public string NewName { get; set; } = string.Empty;

        public string ColorHex { get; set; } = "#FFFFFF";

        /// <summary>바뀌는 기초 능력치만(피해·탄 수·공속·사거리·탄속·탄 크기 순서). 안 바뀐 것은 총 정보에서 본다(R-49).</summary>
        public GunStatLineViewModel[] BasicChanges { get; set; } = Array.Empty<GunStatLineViewModel>();

        /// <summary>
        /// 바뀌는 특수 수치만(부품 조건의 꺼짐, 공격 방식, 새 적중 효과, 강해지는 탄, 과열 풀리는 열, 치명, 관통·튕김·벽 튕김·유도). 앞의 셋까지(R-49).
        /// 예상 DPS는 어디에도 없다.
        /// </summary>
        public GunStatLineViewModel[] SpecialChanges { get; set; } = Array.Empty<GunStatLineViewModel>();

        /// <summary>예) "열: 28초 뒤 과열 → 3초 뒤 과열", "열: 그대로 (과열 없음)"</summary>
        public string HeatText { get; set; } = string.Empty;

        /// <summary>열 사정이 나아지면 1, 나빠지면 -1, 그대로면 0. 그대로인 줄은 흐리게 그린다.</summary>
        public int HeatTrend { get; set; }

        /// <summary>붙인 뒤 계속 쏘면 과열되는지.</summary>
        public bool HeatWarning { get; set; }

        /// <summary>예) "적재 3.0 → 4.0 / 6.0"</summary>
        public string LoadText { get; set; } = string.Empty;

        public bool Overloaded { get; set; }

    }

    /// <summary>
    /// 능력치 한 칸(미리보기와 총 정보). 화면이 값만 색칠할 수 있게 이름·전·후를 나눠 넘긴다(R-49).
    /// 예) 피해 18 → 11, 관통 0 → 2, 화상 추가, 고무 패킹 꺼짐 (다른 부품 3개).
    /// </summary>
    public sealed class GunStatLineViewModel
    {
        public string Label { get; set; } = string.Empty;

        /// <summary>붙이기 전 값. 새로 생기거나 꺼지는 것(화상 추가, 고무 패킹 꺼짐)은 빈 문자열.</summary>
        public string Before { get; set; } = string.Empty;

        /// <summary>붙인 뒤 값. 예) "11", "추가", "꺼짐"</summary>
        public string After { get; set; } = string.Empty;

        /// <summary>뒤에 흐리게 붙는 설명. 예) "(과열 안 돼서 0)". 없으면 빈 문자열.</summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>좋아지면 1, 나빠지면 -1, 좋고 나쁨이 없으면(공격 방식이 바뀜) 0.</summary>
        public int Trend { get; set; }

        public bool Changed => Before != After;

        /// <summary>시험·기록용 한 줄. 예) "피해 18 → 11", "화상 추가", "피해 18"</summary>
        public override string ToString()
        {
            string text = !Changed ? $"{Label} {After}" : Before.Length > 0 ? $"{Label} {Before} → {After}" : $"{Label} {After}";
            return Note.Length > 0 ? text + " " + Note : text;
        }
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

        /// <summary>다음에 들어갈 방 이름(R-68). 방은 런이 정하므로 고르지 않고 보여 주기만 한다.</summary>
        public string NextRoomName { get; set; } = string.Empty;

        /// <summary>다음 방이 보스 방인지. 버튼에 "보스 방"이라고 쓴다.</summary>
        public bool NextIsBoss { get; set; }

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

    /// <summary>R-86: 고물상에 주문할 수 있는 갈래 하나.</summary>
    public sealed class ShopOrderViewModel
    {
        /// <summary>태그 이름. 예) "전기".</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>내 총에 이 태그가 붙은 부품 수.</summary>
        public int Owned { get; set; }

        /// <summary>이 태그가 붙은 부품이 모두 몇 종인지(고물상이 구해 올 수 있는 가짓수).</summary>
        public int Available { get; set; }
    }

    public sealed class ShopViewModel
    {
        public ShopItemViewModel[] Items { get; set; } = Array.Empty<ShopItemViewModel>();

        public int Scrap { get; set; }

        /// <summary>R-86: 주문할 수 있는 갈래(내 총에 붙은 부품의 태그). 붙인 것이 없으면 비어 있다.</summary>
        public ShopOrderViewModel[] Orders { get; set; } = Array.Empty<ShopOrderViewModel>();

        /// <summary>R-86: 지금 주문하면 드는 고철.</summary>
        public int OrderCost { get; set; }

        public bool CanAffordOrder { get; set; }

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

        /// <summary>R-85: 보스의 지금 단계 이름(2단계부터). 없으면 빈 문자열.</summary>
        public string BossStageName { get; set; } = string.Empty;

        /// <summary>R-85: 보스 체력 막대에 금을 그을 자리(체력 비율, 0~1). 단계가 시작되는 문턱 전부.</summary>
        public float[] BossStageMarks { get; set; } = Array.Empty<float>();

        /// <summary>R-85: 보스가 다음 단계로 넘어가는 중(무적)이다.</summary>
        public bool BossShifting { get; set; }

        /// <summary>살아 있는 엘리트 수(R-36). 0이 아니면 HUD가 알린다.</summary>
        public int EliteAlive { get; set; }
    }

    /// <summary>UC-10 총 정보 화면. 총마다 전체 스탯과 붙은 부품을 담는다.</summary>
    public sealed class GunInfoViewModel
    {
        public GunCardViewModel[] Guns { get; set; } = Array.Empty<GunCardViewModel>();

        /// <summary><see cref="Guns"/>와 같은 순서. 총마다 이번 런에 준 피해(R-50).</summary>
        public GunDamageViewModel[] Damage { get; set; } = Array.Empty<GunDamageViewModel>();

        public int StageNumber { get; set; }

        public int TotalStages { get; set; }

        public int Scrap { get; set; }

    }

    public sealed class ResultViewModel
    {
        public bool Victory { get; set; }

        /// <summary>R-84: 이 판의 난이도 이름.</summary>
        public string DifficultyName { get; set; } = string.Empty;

        /// <summary>R-84: 이 난이도의 기록 한 줄(이 판까지 넣은 뒤). 기록할 곳이 없으면 빈 문자열.</summary>
        public string RecordLine { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string[] Lines { get; set; } = Array.Empty<string>();
    }

    /// <summary>총 정보의 총 한 자루가 이번 런에 실제로 준 피해와 그 몫(R-50).</summary>
    public sealed class GunDamageViewModel
    {
        /// <summary>이번 런 내내 이 자리 총이 실제로 깎은 체력(넘친 피해는 빼고). 진행 중인 전투도 든다.</summary>
        public float Damage { get; set; }

        /// <summary>세 총이 준 피해 합에서 이 총의 몫(0~1). 아무도 피해를 주지 않았으면 0.</summary>
        public float Share { get; set; }

        /// <summary>예) "이번 런에 준 피해 12,345 (45%)"</summary>
        public string Text { get; set; } = string.Empty;
    }
}

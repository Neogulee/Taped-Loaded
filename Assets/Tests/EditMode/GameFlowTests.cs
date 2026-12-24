using System.Collections.Generic;
using NUnit.Framework;
using TapedLoaded.App.Flow;
using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Guns;
using TapedLoaded.Domain.Map;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.Tests
{
    /// <summary>화면 흐름(GameFlow 상태 스택)을 가짜 뷰로 돌려 본다. 유니티 없이 UC 전체 흐름을 검증한다.</summary>
    public sealed class GameFlowTests
    {
        private FakeViews _views;
        private FakeInput _input;

        [SetUp]
        public void SetUp()
        {
            _views = new FakeViews();
            _input = new FakeInput();
        }

        [Test]
        public void StartNewRun_ShowsTheRoomTheRunPicked_AndDepartingStartsCombatThere()
        {
            // UC-01, UC-02, R-68: 고르지 않고, 런이 정한 첫 방이 어떤 곳인지 보여 준 뒤 출발하면 그 방에서 싸운다.
            GameFlow flow = NewFlow(new TestCatalog());

            Assert.IsInstanceOf<StagePreviewState>(flow.CurrentState);
            Assert.IsTrue(_views.StagePreview.Visible);
            StagePreviewViewModel preview = _views.StagePreview.Model;
            Assert.AreEqual(1, preview.StageNumber);
            Assert.AreEqual(flow.Run.NextNode.Room.DisplayName, preview.Room.Title);
            Assert.IsFalse(preview.Room.IsBoss);
            Assert.AreEqual(3, preview.Guns.Length);
            string room = flow.Run.NextNode.Room.Id;

            _views.StagePreview.Listener.OnDepart();

            Assert.IsInstanceOf<CombatState>(flow.CurrentState);
            Assert.IsFalse(_views.StagePreview.Visible);
            Assert.AreEqual(1, flow.StateDepth);
            Assert.AreEqual(room, flow.Run.CurrentNode.Room.Id, "보여 준 방에 들어간다");
            Assert.AreEqual(RoomKind.Combat, flow.Run.CurrentNode.Kind);
            StringAssert.Contains(flow.Run.CurrentNode.Room.DisplayName, _views.Hud.Model.StageTitle);
            Assert.AreEqual(SoundCue.Confirm, _views.Sounds.Last);
            Assert.IsNotNull(_views.Combat.World);
            Assert.IsTrue(_views.Hud.Visible);
            Assert.AreEqual(3, _views.Hud.Model.Guns.Length);
            Assert.AreEqual(0, _views.Hud.Model.Junk);
            Assert.AreEqual(8, _views.Hud.Model.JunkNeeded, "첫 보상에 필요한 잡동사니(R-10)");
        }

        [Test]
        public void PendingReward_CoversCombat_AndPopsAfterChoice()
        {
            GameFlow flow = NewFlowInCombat(new TestCatalog());

            flow.Run.AddJunk(8);
            flow.Tick(0.016f);

            Assert.IsInstanceOf<RewardState>(flow.CurrentState);
            Assert.AreEqual(2, flow.StateDepth);
            Assert.IsTrue(_views.Reward.Visible);
            Assert.IsTrue(_views.Hud.Visible, "보상 화면 뒤로 HUD는 계속 보인다");

            _views.Reward.Listener.OnTakeToGun(0, 1);

            Assert.IsInstanceOf<CombatState>(flow.CurrentState);
            Assert.AreEqual(1, flow.StateDepth);
            Assert.IsFalse(_views.Reward.Visible);
            Assert.AreEqual(1, flow.Run.Loadout[1].Parts.Count);
            Assert.AreSame(flow.Run.Loadout[1].Build, _views.Combat.World.Guns[1].Build, "전투가 새 빌드를 받았다");
        }

        [Test]
        public void Sounds_FollowWhatHappened_FromDepartToReward()
        {
            GameFlow flow = NewFlowInCombat(new TestCatalog());

            flow.Run.AddJunk(8);
            flow.Tick(0.016f);
            _views.Reward.Listener.OnTakeToGun(0, 1);

            CollectionAssert.AreEqual(
                new[] { SoundCue.Confirm, SoundCue.RewardOffered, SoundCue.PartAttached },
                _views.Sounds.Played,
                "출발하면 확인음, 보상이 뜨면 알림음, 붙이면 붙이는 소리");
        }

        [Test]
        public void CombatViewGroup_PassesEveryCallToEachView()
        {
            var first = new FakeCombatView();
            var second = new FakeCombatView();
            var group = new CombatViewGroup(first, second);
            var world = new CombatWorld(TestData.Setup(TestData.Loadout(new GunRules())), new SplitMix64Random(1));

            group.Bind(world);
            group.Present(world.Events);

            Assert.AreSame(world, first.World);
            Assert.AreSame(world, second.World);
            Assert.AreEqual(1, first.PresentCalls);
            Assert.AreEqual(1, second.PresentCalls);

            group.Unbind();

            Assert.IsNull(first.World);
            Assert.IsNull(second.World);
        }

        [Test]
        public void RerollWithoutScrap_ShowsMessage_AndStaysOnReward()
        {
            GameRules rules = TestData.RichRules(0);
            GameFlow flow = NewFlowInCombat(new TestCatalog(), rules);
            flow.Run.AddJunk(8);
            flow.Tick(0.016f);

            _views.Reward.Listener.OnReroll();

            Assert.IsInstanceOf<RewardState>(flow.CurrentState);
            Assert.AreEqual(UiText.For(RunActionResult.NotEnoughScrap), _views.Reward.Model.Message);
            Assert.AreEqual(SoundCue.Denied, _views.Sounds.Last, "거절되면 거절음");
        }

        [Test]
        public void ClearingStage_GoesToWorkbench_ThenShowsAndEntersTheRoomItAnnounced()
        {
            // R-68: 작업대가 다음 방 이름을 알려 주고, 나가면 그 방을 보여 준 뒤 출발하면 그 방에서 싸운다.
            GameFlow flow = NewFlowInCombat(new TestCatalog());
            string cleared = flow.Run.CurrentNode.Room.Id;

            TickUntil(flow, () => flow.CurrentState is WorkbenchState);

            Assert.IsTrue(_views.Workbench.Visible);
            StringAssert.Contains("클리어", _views.Workbench.Model.Header);
            Assert.AreEqual(SoundCue.StageCleared, _views.Sounds.Last);
            Assert.AreEqual(2, _views.Workbench.Model.NextStageNumber);
            Assert.AreEqual(flow.Run.NextNode.Room.DisplayName, _views.Workbench.Model.NextRoomName);
            Assert.IsFalse(_views.Workbench.Model.NextIsBoss);
            string next = flow.Run.NextNode.Room.Id;
            Assert.AreNotEqual(cleared, next, "바로 앞 방은 다시 나오지 않는다");

            _views.Workbench.Listener.OnContinue();
            Assert.AreEqual(SoundCue.Confirm, _views.Sounds.Last);
            Assert.IsInstanceOf<StagePreviewState>(flow.CurrentState);
            Assert.AreEqual(2, _views.StagePreview.Model.StageNumber);
            Assert.AreEqual(_views.Workbench.Model.NextRoomName, _views.StagePreview.Model.Room.Title);

            _views.StagePreview.Listener.OnDepart();
            Assert.IsInstanceOf<CombatState>(flow.CurrentState);
            Assert.AreEqual(1, flow.StateDepth);
            Assert.AreEqual(1, flow.Run.StageIndex);
            Assert.AreEqual(next, flow.Run.CurrentNode.Room.Id);
        }

        [Test]
        public void Workbench_Reinforce_SpendsScrap_AndRaisesTheNextCostOfThatGun()
        {
            // UC-07, R-34
            GameFlow flow = NewFlowInCombat(new TestCatalog());
            TickUntil(flow, () => flow.CurrentState is WorkbenchState);
            int scrap = _views.Workbench.Model.Scrap;
            Assert.AreEqual(8, _views.Workbench.Model.Reinforce[0].Cost);
            Assert.AreEqual(string.Empty, _views.Workbench.Model.Reinforce[0].LevelText);

            _views.Workbench.Listener.OnReinforce(0);

            WorkbenchViewModel model = _views.Workbench.Model;
            Assert.AreEqual(scrap - 8, model.Scrap);
            Assert.AreEqual(12, model.Reinforce[0].Cost);
            Assert.AreEqual("보강 1회", model.Reinforce[0].LevelText);
            Assert.AreEqual(8, model.Reinforce[1].Cost);
            StringAssert.EndsWith("/ 6.0", model.Guns[0].LoadText);
            Assert.IsNull(model.Message);
            Assert.AreEqual(SoundCue.Reinforced, _views.Sounds.Last);
        }

        [Test]
        public void PlayerDeath_ShowsDefeat()
        {
            GameFlow flow = NewFlowInCombat(new TestCatalog());
            var combat = (CombatState)flow.CurrentState;
            combat.World.Player.Health = 0f;

            TickUntil(flow, () => flow.CurrentState is ResultState);

            Assert.AreEqual(RunStatus.Defeat, flow.Run.Status);
            Assert.IsTrue(_views.Result.Visible);
            Assert.IsFalse(_views.Result.Model.Victory);
            Assert.AreEqual(SoundCue.Defeat, _views.Sounds.Last);
            Assert.IsNull(_views.Combat.World, "전투 화면이 해제됐다");

            // R-50: 끝난 런에서도 Tab으로 총 정보(총마다 준 피해)를 열고, 같은 키로 결과 화면에 돌아온다.
            _input.PressGunInfo();
            flow.Tick(0.05f);
            Assert.IsInstanceOf<GunInfoState>(flow.CurrentState, "결과 화면 위에도 총 정보가 뜬다");
            Assert.AreEqual(3, _views.GunInfo.Model.Damage.Length);

            _input.PressGunInfo();
            flow.Tick(0.05f);
            Assert.IsInstanceOf<ResultState>(flow.CurrentState);
            Assert.IsTrue(_views.Result.Visible, "결과 화면은 그대로 남아 있다");
        }

        [Test]
        public void GunInfo_PausesCombat_AndClosesWithTheSameKey()
        {
            GameFlow flow = NewFlowInCombat(new TestCatalog());
            var combat = (CombatState)flow.CurrentState;
            flow.Tick(0.05f);
            float elapsed = combat.World.Elapsed;

            _input.PressGunInfo();
            flow.Tick(0.05f);

            Assert.IsInstanceOf<GunInfoState>(flow.CurrentState);
            Assert.IsTrue(_views.GunInfo.Visible);
            Assert.AreEqual(3, _views.GunInfo.Model.Guns.Length);
            Assert.AreEqual(1, _views.GunInfo.Model.StageNumber);

            for (int i = 0; i < 5; i++) flow.Tick(0.05f);
            Assert.AreEqual(elapsed, combat.World.Elapsed, "총 정보를 보는 동안 전투가 멈춘다");

            _input.PressGunInfo();
            flow.Tick(0.05f);

            Assert.AreSame(combat, flow.CurrentState);
            Assert.IsFalse(_views.GunInfo.Visible);
            Assert.Greater(combat.World.Elapsed, elapsed, "닫으면 전투가 다시 흐른다");
        }

        [Test]
        public void GunInfo_OpensOverReward_AndReturnsToIt()
        {
            GameFlow flow = NewFlowInCombat(new TestCatalog());
            flow.Run.AddJunk(8);
            flow.Tick(0.016f);
            Assert.IsInstanceOf<RewardState>(flow.CurrentState);

            _input.PressGunInfo();
            flow.Tick(0.016f);

            Assert.IsInstanceOf<GunInfoState>(flow.CurrentState);
            Assert.AreEqual(3, flow.StateDepth);

            _views.GunInfo.Listener.OnClose();

            Assert.IsInstanceOf<RewardState>(flow.CurrentState);
            Assert.IsTrue(_views.Reward.Visible, "보상 화면은 그대로 남아 있다");
            Assert.IsFalse(_views.GunInfo.Visible);
        }

        [Test]
        public void Reward_SecondActionQueuedInTheSameFrame_IsDropped()
        {
            // 숫자 키 둘을 같이 누르거나 키와 클릭이 겹치면 한 프레임에 행동 둘이 온다. 첫째가 보상을 끝냈으면 둘째는 버린다.
            // 예전에는 둘째가 "이미 처리했어요"와 함께 보상 화면을 전투 위에 다시 띄웠고, 다음 보상이 올 때까지 안 사라졌다.
            GameFlow flow = NewFlowInCombat(new TestCatalog());
            flow.Run.AddJunk(8);
            flow.Tick(0.016f);
            IRewardListener listener = _views.Reward.Listener;

            listener.OnTakeToGun(0, 1);
            listener.OnTakeToGun(1, 2);
            listener.OnTakeToBag(1);
            listener.OnSkip();
            listener.OnReroll();

            Assert.IsInstanceOf<CombatState>(flow.CurrentState);
            Assert.IsFalse(_views.Reward.Visible, "끝난 보상 화면이 다시 뜨지 않는다");
            Assert.AreEqual(1, flow.Run.Loadout[1].Parts.Count);
            Assert.AreEqual(0, flow.Run.Loadout[2].Parts.Count);
            Assert.AreEqual(0, flow.Run.Bag.Count);
            Assert.AreEqual(SoundCue.PartAttached, _views.Sounds.Last, "버린 행동은 거절음도 내지 않는다");
        }

        [Test]
        public void Reward_ActionsWhileGunInfoCoversIt_AreDropped()
        {
            GameFlow flow = NewFlowInCombat(new TestCatalog());
            flow.Run.AddJunk(8);
            flow.Tick(0.016f);
            IRewardListener listener = _views.Reward.Listener;
            flow.ToggleGunInfo();

            listener.OnTakeToGun(0, 0);

            Assert.IsInstanceOf<GunInfoState>(flow.CurrentState);
            Assert.AreEqual(0, flow.Run.Loadout[0].Parts.Count, "총 정보에 덮인 보상은 행동을 받지 않는다");

            flow.ToggleGunInfo();
            listener.OnTakeToGun(0, 0);
            Assert.AreEqual(1, flow.Run.Loadout[0].Parts.Count, "닫으면 다시 받는다");
        }

        [Test]
        public void EndedScreens_DropLateActions()
        {
            // 작업대·고물상·다음 방 보기·결과도 같다: 화면을 떠난 뒤에 온 행동은 버린다(끝난 화면이 새 화면 위에 다시 뜨지 않는다).
            GameFlow flow = NewFlowInCombat(new TestCatalog());
            TickUntil(flow, () => flow.CurrentState is WorkbenchState);
            IWorkbenchListener workbench = _views.Workbench.Listener;

            workbench.OnVisitShop();
            IShopListener shop = _views.Shop.Listener;
            workbench.OnReinforce(0);
            Assert.IsInstanceOf<ShopState>(flow.CurrentState);
            Assert.IsFalse(_views.Workbench.Visible, "고물상으로 간 뒤에 온 보강은 버린다");
            Assert.AreEqual(0, flow.Run.Loadout[0].Reinforcements);

            shop.OnLeave();
            shop.OnBuyPart(0);
            Assert.IsInstanceOf<WorkbenchState>(flow.CurrentState);
            Assert.IsFalse(_views.Shop.Visible, "나간 뒤에 온 구매는 버린다");
            Assert.AreEqual(0, flow.Run.Bag.Count);

            workbench = _views.Workbench.Listener;
            workbench.OnContinue();
            workbench.OnContinue();
            workbench.OnVisitShop();
            Assert.IsInstanceOf<StagePreviewState>(flow.CurrentState);
            Assert.IsFalse(_views.Workbench.Visible);

            IStagePreviewListener preview = _views.StagePreview.Listener;
            preview.OnDepart();
            preview.OnDepart();
            Assert.IsInstanceOf<CombatState>(flow.CurrentState);
            Assert.IsFalse(_views.StagePreview.Visible, "출발을 두 번 눌러도 다음 방 화면이 전투 위에 다시 뜨지 않는다");
            Assert.AreEqual(1, flow.Run.StageIndex);
        }

        [Test]
        public void Workbench_VisitsShop_AndLeavingReturnsWithoutUsingAStage()
        {
            // UC-06, R-38: 스테이지를 끝낸 작업대에서 고물상에 들렀다 돌아온다. 다음 방에 들어갈 때까지 진열대는 그대로다.
            GameFlow flow = NewFlowInCombat(new TestCatalog());
            TickUntil(flow, () => flow.CurrentState is WorkbenchState);
            Assert.IsTrue(_views.Workbench.Model.ShopOpen);

            _views.Workbench.Listener.OnVisitShop();
            Assert.IsInstanceOf<ShopState>(flow.CurrentState);
            Assert.IsTrue(_views.Shop.Visible);
            Assert.AreEqual(SoundCue.Confirm, _views.Sounds.Last);

            Assert.AreEqual(3, _views.Shop.Model.Items.Length, "드라이버를 뺀 자리까지 부품 3개");
            _views.Shop.Listener.OnBuyPart(0);
            Assert.AreEqual(1, flow.Run.Bag.Count, "산 부품은 가방으로 간다");
            Assert.AreEqual(SoundCue.Bought, _views.Sounds.Last);

            // R-86: 붙인 부품이 없으면 주문할 갈래가 없다. 없는 번호는 거절한다.
            Assert.AreEqual(0, _views.Shop.Model.Orders.Length);
            Assert.AreEqual(4, _views.Shop.Model.OrderCost);
            _views.Shop.Listener.OnOrder(0);
            Assert.AreEqual(SoundCue.Denied, _views.Sounds.Last);

            _views.Shop.Listener.OnLeave();
            Assert.IsInstanceOf<WorkbenchState>(flow.CurrentState);
            Assert.IsFalse(_views.Shop.Visible);
            Assert.AreEqual(SoundCue.Confirm, _views.Sounds.Last);
            Assert.AreEqual(1, flow.Run.StageIndex, "고물상은 스테이지를 쓰지 않는다");
            Assert.AreEqual(1, _views.Workbench.Model.Bag.Length);

            _views.Workbench.Listener.OnVisitShop();
            Assert.IsTrue(_views.Shop.Model.Items[0].Sold, "다시 들러도 같은 진열대");

            _views.Shop.Listener.OnLeave();
            _views.Workbench.Listener.OnContinue();
            Assert.IsInstanceOf<StagePreviewState>(flow.CurrentState);
            Assert.IsTrue(flow.Run.CanVisitShop, "다음 방을 보기만 해서는 아직 방에 들어가지 않았다");
            _views.StagePreview.Listener.OnDepart();
            Assert.IsFalse(flow.Run.CanVisitShop, "방에 들어가면 고물상은 닫힌다");
        }

        [Test]
        public void ClearingBossStage_ShowsVictory_AndRestartBeginsNewRun()
        {
            GameRules rules = TestData.RichRules();
            rules.Map.TotalStages = 1;
            GameFlow flow = NewFlow(new TestCatalog(), rules);
            Assert.IsTrue(_views.StagePreview.Model.Room.IsBoss, "스테이지가 하나뿐이면 첫 방이 보스 방이다");
            Assert.AreEqual("보스 방", _views.StagePreview.Model.Room.Title);
            Assert.IsNotNull(_views.StagePreview.Model.Room.Boss);
            _views.StagePreview.Listener.OnDepart();

            TickUntil(flow, () => flow.CurrentState is ResultState);

            Assert.AreEqual(RunStatus.Victory, flow.Run.Status);
            Assert.IsTrue(_views.Result.Model.Victory);
            Assert.AreEqual(SoundCue.Victory, _views.Sounds.Last);
            CollectionAssert.DoesNotContain(_views.Sounds.Played, SoundCue.StageCleared, "마지막 스테이지는 클리어음 대신 승리음");

            RunSession finished = flow.Run;
            _views.Result.Listener.OnRestart();

            Assert.AreNotSame(finished, flow.Run);
            Assert.IsInstanceOf<StagePreviewState>(flow.CurrentState, "새 런도 첫 방을 보여 주며 시작한다");
            Assert.AreEqual(1, _views.StagePreview.Model.StageNumber);
        }

        /// <summary>새 런을 시작한다. 첫 방 보기 화면(UC-02)에 멈춰 있다.</summary>
        [Test]
        public void Title_PicksADifficulty_AndTheRunKeepsIt()
        {
            // UC-11, R-84: 시작 화면에서 난이도를 고르고 시작하면 그 판은 끝까지 그 난이도다. 기본은 배수 1인 단계다.
            var progress = new InMemoryProgressStore();
            var flow = new GameFlow(new TestCatalog(), TestData.RichRules(), _views.ToGameViews(), _input, 1234, progress);
            Assert.AreSame(DifficultyDefinition.Normal, flow.Difficulty, "저장된 것이 없으면 보통");

            flow.OpenTitle();
            Assert.IsInstanceOf<TitleState>(flow.CurrentState);
            Assert.IsNull(flow.Run, "시작 화면에는 런이 없다");
            TitleViewModel title = _views.Title.Model;
            Assert.AreEqual(2, title.Difficulties.Length);
            Assert.AreEqual(0, title.SelectedIndex);
            Assert.IsTrue(title.Difficulties[0].Selected);
            Assert.AreEqual(0, title.Difficulties[0].Changes.Length, "보통은 달라지는 것이 없다");
            CollectionAssert.AreEqual(
                new[] { "적 체력 +100%", "적이 나오는 빠르기 +100%", "받는 피해 +200%", "적 빠르기 +50%", "적 탄 빠르기 +100%" },
                title.Difficulties[1].Changes);
            Assert.AreEqual("아직 기록 없음", title.Difficulties[1].RecordLine);

            // Tab(총 정보)은 런이 없을 때 아무 일도 하지 않는다.
            _input.PressGunInfo();
            flow.Tick(0.05f);
            Assert.IsInstanceOf<TitleState>(flow.CurrentState);

            ITitleListener listener = _views.Title.Listener;
            listener.OnSelectDifficulty(7);
            Assert.AreEqual(SoundCue.Denied, _views.Sounds.Last, "없는 번호");
            Assert.AreSame(DifficultyDefinition.Normal, flow.Difficulty);

            listener.OnSelectDifficulty(1);
            Assert.AreSame(TestCatalog.Hard, flow.Difficulty);
            Assert.AreEqual(1, _views.Title.Model.SelectedIndex);
            Assert.AreEqual("어려움으로 시작", _views.Title.Model.StartText);
            Assert.AreEqual("hard", progress.LastDifficultyId, "고른 것을 기억해 둔다");

            listener.OnStart();
            Assert.IsInstanceOf<StagePreviewState>(flow.CurrentState);
            Assert.IsFalse(_views.Title.Visible);
            Assert.AreSame(TestCatalog.Hard, flow.Run.Difficulty);
            Assert.AreEqual("어려움", _views.StagePreview.Model.DifficultyName);

            // 떠난 시작 화면에서 늦게 온 입력은 버린다.
            RunSession run = flow.Run;
            listener.OnSelectDifficulty(0);
            listener.OnStart();
            Assert.AreSame(run, flow.Run);
            Assert.AreSame(TestCatalog.Hard, flow.Difficulty);

            _views.StagePreview.Listener.OnDepart();
            StringAssert.EndsWith(" · 어려움", _views.Hud.Model.StageTitle, "보통이 아니면 HUD에 난이도 이름이 붙는다");

            // 다음에 켜면 마지막에 고른 난이도로 시작한다.
            var next = new GameFlow(new TestCatalog(), TestData.RichRules(), new FakeViews().ToGameViews(), _input, 1, progress);
            Assert.AreSame(TestCatalog.Hard, next.Difficulty);
        }

        [Test]
        public void Result_RecordsTheRunForItsDifficulty_AndCanGoBackToTitle()
        {
            // R-84: 끝난 판은 그 난이도의 기록에 들어간다(판 수, 이긴 판, 가장 빠른 승리, 가장 멀리 간 스테이지).
            var progress = new InMemoryProgressStore();
            GameRules rules = TestData.RichRules();
            rules.Map.TotalStages = 1;
            var flow = new GameFlow(new TestCatalog(), rules, _views.ToGameViews(), _input, 1234, progress);
            flow.OpenTitle();
            _views.Title.Listener.OnStart();
            _views.StagePreview.Listener.OnDepart();
            TickUntil(flow, () => flow.CurrentState is ResultState);

            Assert.IsTrue(_views.Result.Model.Victory);
            Assert.AreEqual("보통", _views.Result.Model.DifficultyName);
            StringAssert.StartsWith("이긴 판 1/1 · 가장 빠른 승리 0:", _views.Result.Model.RecordLine);
            DifficultyRecord record = progress.Load("normal");
            Assert.AreEqual(1, record.Runs);
            Assert.AreEqual(1, record.Wins);
            Assert.Greater(record.BestSeconds, 0f);
            Assert.AreEqual(1, record.BestStage);
            Assert.AreEqual(0, progress.Load("hard").Runs, "다른 난이도의 기록은 그대로다");

            // 총 정보를 열었다 닫아도(결과 화면이 다시 보여도) 한 판을 두 번 세지 않는다.
            _input.PressGunInfo();
            flow.Tick(0.05f);
            _input.PressGunInfo();
            flow.Tick(0.05f);
            Assert.IsInstanceOf<ResultState>(flow.CurrentState);
            Assert.AreEqual(1, progress.Load("normal").Runs);

            // 바로 다시: 같은 난이도. 이번에는 진다.
            IResultListener result = _views.Result.Listener;
            result.OnRestart();
            result.OnBackToTitle();
            Assert.IsInstanceOf<StagePreviewState>(flow.CurrentState, "다시 시작한 뒤에 온 '시작 화면으로'는 버린다");
            _views.StagePreview.Listener.OnDepart();
            ((CombatState)flow.CurrentState).World.Player.Health = 0f;
            TickUntil(flow, () => flow.CurrentState is ResultState);
            Assert.IsFalse(_views.Result.Model.Victory);
            StringAssert.StartsWith("이긴 판 1/2", _views.Result.Model.RecordLine);

            _views.Result.Listener.OnBackToTitle();
            Assert.IsInstanceOf<TitleState>(flow.CurrentState);
            Assert.IsFalse(_views.Result.Visible);
            Assert.IsNull(flow.Run);
            Assert.IsTrue(_views.Title.Model.Difficulties[0].Cleared);
            StringAssert.StartsWith("이긴 판 1/2 · 가장 빠른 승리", _views.Title.Model.Difficulties[0].RecordLine);
            Assert.IsFalse(_views.Title.Model.Difficulties[1].Cleared);
        }

        [Test]
        public void Pause_StopsCombat_AndResumes()
        {
            // UC-12: 진행 중인 판 위에 일시 정지를 얹는다. 떠 있는 동안 전투 시간이 흐르지 않는다.
            GameRules rules = TestData.RichRules();
            rules.Map.StageDurationSeconds = 30f;
            GameFlow flow = NewFlowInCombat(new TestCatalog(), rules);
            var combat = (CombatState)flow.CurrentState;
            flow.Tick(0.05f);
            float before = combat.World.Elapsed;

            _input.PressPause();
            flow.Tick(0.05f);
            Assert.IsInstanceOf<PauseState>(flow.CurrentState);
            Assert.IsTrue(_views.Pause.Visible);
            Assert.AreEqual("1/7 스테이지 · 보통", _views.Pause.Model.Progress);
            float paused = combat.World.Elapsed;
            for (int i = 0; i < 20; i++) flow.Tick(0.05f);
            Assert.AreEqual(paused, combat.World.Elapsed, "멈춘 동안 전투는 흐르지 않는다");
            Assert.GreaterOrEqual(paused, before);

            // 총 정보를 얹었다가, 일시 정지 키로 그것부터 닫는다.
            _input.PressGunInfo();
            flow.Tick(0.05f);
            Assert.IsInstanceOf<GunInfoState>(flow.CurrentState);
            _input.PressPause();
            flow.Tick(0.05f);
            Assert.IsInstanceOf<PauseState>(flow.CurrentState);

            // 같은 키로 닫는다.
            _input.PressPause();
            flow.Tick(0.05f);
            Assert.IsInstanceOf<CombatState>(flow.CurrentState);
            Assert.IsFalse(_views.Pause.Visible);
            flow.Tick(0.05f);
            Assert.Greater(combat.World.Elapsed, paused, "닫으면 다시 흐른다");

            // 버튼으로도 닫는다. 닫힌 뒤에 온 입력은 버린다.
            _input.PressPause();
            flow.Tick(0.05f);
            IPauseListener listener = _views.Pause.Listener;
            listener.OnResume();
            Assert.IsInstanceOf<CombatState>(flow.CurrentState);
            RunSession run = flow.Run;
            listener.OnQuitToTitle();
            listener.OnRestart();
            Assert.AreSame(run, flow.Run);
            Assert.IsInstanceOf<CombatState>(flow.CurrentState);
        }

        [Test]
        public void Pause_CanAbandonTheRun_WithoutRecordingIt()
        {
            // UC-12, R-84: 일시 정지에서 판을 버리면(다시 시작, 시작 화면으로) 기록에 넣지 않는다. 끝까지 간 판만 센다.
            var progress = new InMemoryProgressStore();
            var flow = new GameFlow(new TestCatalog(), TestData.RichRules(), _views.ToGameViews(), _input, 1234, progress);
            flow.OpenTitle();

            // 시작 화면에서는 일시 정지가 없다.
            _input.PressPause();
            flow.Tick(0.05f);
            Assert.IsInstanceOf<TitleState>(flow.CurrentState);

            _views.Title.Listener.OnSelectDifficulty(1);
            _views.Title.Listener.OnStart();

            // 다음 방 보기 위에서도 멈출 수 있다. 다시 시작하면 같은 난이도의 새 판이다.
            _input.PressPause();
            flow.Tick(0.05f);
            Assert.IsInstanceOf<PauseState>(flow.CurrentState);
            RunSession first = flow.Run;
            _views.Pause.Listener.OnRestart();
            Assert.IsInstanceOf<StagePreviewState>(flow.CurrentState);
            Assert.AreNotSame(first, flow.Run);
            Assert.AreSame(TestCatalog.Hard, flow.Run.Difficulty);
            Assert.IsFalse(_views.Pause.Visible);
            Assert.AreEqual(1, flow.StateDepth);

            _views.StagePreview.Listener.OnDepart();
            _input.PressPause();
            flow.Tick(0.05f);
            _views.Pause.Listener.OnQuitToTitle();
            Assert.IsInstanceOf<TitleState>(flow.CurrentState);
            Assert.IsNull(flow.Run);
            Assert.IsNull(_views.Combat.World, "전투 화면이 해제됐다");
            Assert.AreEqual(0, progress.Load("hard").Runs, "버린 판은 기록에 없다");
            Assert.AreEqual("아직 기록 없음", _views.Title.Model.Difficulties[1].RecordLine);
        }

        [Test]
        public void Pause_IsNotOfferedOnTheResultScreen()
        {
            GameFlow flow = NewFlowInCombat(new TestCatalog());
            ((CombatState)flow.CurrentState).World.Player.Health = 0f;
            TickUntil(flow, () => flow.CurrentState is ResultState);

            _input.PressPause();
            flow.Tick(0.05f);

            Assert.IsInstanceOf<ResultState>(flow.CurrentState);
            Assert.IsFalse(_views.Pause.Visible);
        }

        private GameFlow NewFlow(TestCatalog catalog, GameRules rules = null)
        {
            var flow = new GameFlow(catalog, rules ?? TestData.RichRules(), _views.ToGameViews(), _input, 1234);
            flow.StartNewRun(77);
            return flow;
        }

        /// <summary>새 런을 시작하고 첫 방에 출발해 전투에 들어간다.</summary>
        private GameFlow NewFlowInCombat(TestCatalog catalog, GameRules rules = null)
        {
            GameFlow flow = NewFlow(catalog, rules);
            _views.StagePreview.Listener.OnDepart();
            return flow;
        }

        private static void TickUntil(GameFlow flow, System.Func<bool> condition, int maxTicks = 200)
        {
            for (int i = 0; i < maxTicks && !condition(); i++) flow.Tick(0.05f);
            Assert.IsTrue(condition(), "원하는 상태에 도달하지 못했다");
        }
    }

    // ───────────────────────── 가짜 뷰 ─────────────────────────

    internal sealed class FakeViews
    {
        public readonly FakeStagePreviewView StagePreview = new FakeStagePreviewView();
        public readonly FakeCombatView Combat = new FakeCombatView();
        public readonly FakeHudView Hud = new FakeHudView();
        public readonly FakeRewardView Reward = new FakeRewardView();
        public readonly FakeWorkbenchView Workbench = new FakeWorkbenchView();
        public readonly FakeShopView Shop = new FakeShopView();
        public readonly FakeResultView Result = new FakeResultView();
        public readonly FakeGunInfoView GunInfo = new FakeGunInfoView();
        public readonly FakeSounds Sounds = new FakeSounds();
        public readonly FakeTitleView Title = new FakeTitleView();
        public readonly FakePauseView Pause = new FakePauseView();

        public GameViews ToGameViews() => new GameViews(StagePreview, Combat, Hud, Reward, Workbench, Shop, Result, GunInfo, Sounds, Title, Pause);
    }

    internal sealed class FakeSounds : ISoundEffects
    {
        public readonly List<SoundCue> Played = new List<SoundCue>();

        /// <summary>마지막으로 낸 소리. 아직 없으면 실패한다.</summary>
        public SoundCue Last
        {
            get
            {
                Assert.IsNotEmpty(Played, "아직 낸 소리가 없다");
                return Played[Played.Count - 1];
            }
        }

        public void Play(SoundCue cue) => Played.Add(cue);
    }

    internal sealed class FakeInput : IInputSource
    {
        private bool _gunInfoPressed;

        public Vec2 Move { get; set; }

        public Vec2 ReadMove() => Move;

        /// <summary>다음 Tick에서 총 정보 키를 한 번 누른 것으로 친다.</summary>
        public void PressGunInfo() => _gunInfoPressed = true;

        public bool WasGunInfoPressed()
        {
            bool pressed = _gunInfoPressed;
            _gunInfoPressed = false;
            return pressed;
        }

        private bool _pausePressed;

        /// <summary>다음 Tick에서 일시 정지 키를 한 번 누른 것으로 친다.</summary>
        public void PressPause() => _pausePressed = true;

        public bool WasPausePressed()
        {
            bool pressed = _pausePressed;
            _pausePressed = false;
            return pressed;
        }
    }

    internal sealed class FakePauseView : IPauseView
    {
        public bool Visible { get; private set; }

        public PauseViewModel Model { get; private set; }

        public IPauseListener Listener { get; private set; }

        public void Show(PauseViewModel model, IPauseListener listener)
        {
            Model = model;
            Listener = listener;
            Visible = true;
        }

        public void Hide() => Visible = false;
    }

    internal sealed class FakeStagePreviewView : IStagePreviewView
    {
        public bool Visible { get; private set; }

        public StagePreviewViewModel Model { get; private set; }

        public IStagePreviewListener Listener { get; private set; }

        public void Show(StagePreviewViewModel model, IStagePreviewListener listener)
        {
            Model = model;
            Listener = listener;
            Visible = true;
        }

        public void Hide() => Visible = false;
    }

    internal sealed class FakeCombatView : ICombatView
    {
        public CombatWorld World { get; private set; }

        public int PresentCalls { get; private set; }

        public void Bind(CombatWorld world) => World = world;

        public void Unbind() => World = null;

        public void Present(IReadOnlyList<CombatEvent> events) => PresentCalls++;
    }

    internal sealed class FakeHudView : IHudView
    {
        public bool Visible { get; private set; }

        public HudViewModel Model { get; private set; }

        public void Show() => Visible = true;

        public void Hide() => Visible = false;

        public void Render(HudViewModel model) => Model = model;
    }

    internal sealed class FakeRewardView : IRewardView
    {
        public bool Visible { get; private set; }

        public RewardViewModel Model { get; private set; }

        public IRewardListener Listener { get; private set; }

        public void Show(RewardViewModel model, IRewardListener listener)
        {
            Model = model;
            Listener = listener;
            Visible = true;
        }

        public void Hide() => Visible = false;
    }

    internal sealed class FakeWorkbenchView : IWorkbenchView
    {
        public bool Visible { get; private set; }

        public WorkbenchViewModel Model { get; private set; }

        public IWorkbenchListener Listener { get; private set; }

        public void Show(WorkbenchViewModel model, IWorkbenchListener listener)
        {
            Model = model;
            Listener = listener;
            Visible = true;
        }

        public void Hide() => Visible = false;
    }

    internal sealed class FakeShopView : IShopView
    {
        public bool Visible { get; private set; }

        public ShopViewModel Model { get; private set; }

        public IShopListener Listener { get; private set; }

        public void Show(ShopViewModel model, IShopListener listener)
        {
            Model = model;
            Listener = listener;
            Visible = true;
        }

        public void Hide() => Visible = false;
    }

    internal sealed class FakeTitleView : ITitleView
    {
        public bool Visible { get; private set; }

        public TitleViewModel Model { get; private set; }

        public ITitleListener Listener { get; private set; }

        public void Show(TitleViewModel model, ITitleListener listener)
        {
            Model = model;
            Listener = listener;
            Visible = true;
        }

        public void Hide() => Visible = false;
    }

    internal sealed class FakeResultView : IResultView
    {
        public bool Visible { get; private set; }

        public ResultViewModel Model { get; private set; }

        public IResultListener Listener { get; private set; }

        public void Show(ResultViewModel model, IResultListener listener)
        {
            Model = model;
            Listener = listener;
            Visible = true;
        }

        public void Hide() => Visible = false;
    }

    internal sealed class FakeGunInfoView : IGunInfoView
    {
        public bool Visible { get; private set; }

        public GunInfoViewModel Model { get; private set; }

        public IGunInfoListener Listener { get; private set; }

        public void Show(GunInfoViewModel model, IGunInfoListener listener)
        {
            Model = model;
            Listener = listener;
            Visible = true;
        }

        public void Hide() => Visible = false;
    }
}

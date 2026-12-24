using System;
using System.Collections.Generic;
using TapedLoaded.App.Models;
using TapedLoaded.App.Views;
using TapedLoaded.Domain.Catalog;
using TapedLoaded.Domain.Combat;
using TapedLoaded.Domain.Common;
using TapedLoaded.Domain.Runs;

namespace TapedLoaded.App.Flow
{
    /// <summary>게임 화면 하나(State 패턴). 상태 객체는 해당 화면의 프레젠터 역할도 한다.</summary>
    public interface IGameState
    {
        void Enter();

        void Exit();

        void Tick(float deltaTime);

        /// <summary>위에 다른 상태가 쌓였을 때(예: 전투 위에 보상).</summary>
        void OnCovered();

        /// <summary>위에 쌓였던 상태가 빠졌을 때.</summary>
        void OnUncovered();
    }

    public abstract class GameStateBase : IGameState
    {
        protected GameStateBase(GameFlow flow)
        {
            Flow = flow ?? throw new ArgumentNullException(nameof(flow));
        }

        protected GameFlow Flow { get; }

        protected RunSession Run => Flow.Run;

        protected GameViews Views => Flow.Views;

        protected ScreenModelFactory Models => Flow.Models;

        protected ISoundEffects Sounds => Views.Sounds;

        /// <summary>
        /// 이 상태가 지금 맨 위에 있는가. 화면이 보내는 행동(리스너 메서드)은 이것부터 본다.
        /// 한 프레임에 눌린 행동은 큐에 쌓였다가 차례로 실행되므로, 첫 행동이 이 상태를 끝냈는데 둘째 행동이 뒤따라올 수 있다
        /// (숫자 키 둘을 같이 누름, 키와 클릭이 겹침). 끝났거나 다른 상태에 덮인 상태는 그런 행동을 조용히 버린다.
        /// 버리지 않으면 끝난 보상 화면이 전투 위에 다시 떠서 다음 보상까지 안 사라졌다.
        /// </summary>
        protected bool IsCurrent => ReferenceEquals(Flow.CurrentState, this);

        /// <summary>행동 결과에 맞는 소리를 낸다. 성공이면 그 행동의 소리, 실패면 거절음.</summary>
        protected void PlayResult(RunActionResult result, SoundCue success) =>
            Sounds.Play(result == RunActionResult.Success ? success : SoundCue.Denied);

        public virtual void Enter()
        {
        }

        public virtual void Exit()
        {
        }

        public virtual void Tick(float deltaTime)
        {
        }

        public virtual void OnCovered()
        {
        }

        public virtual void OnUncovered()
        {
        }
    }

    /// <summary>
    /// 화면 흐름(애플리케이션 계층의 컨트롤러). 상태를 스택으로 관리하는 푸시다운 오토마타라서
    /// "전투 위에 보상 화면"처럼 잠깐 덮었다가 돌아오는 흐름을 자연스럽게 표현한다.
    /// 유니티를 모르므로 테스트에서 가짜 뷰로 그대로 돌릴 수 있다.
    /// </summary>
    public sealed class GameFlow
    {
        private readonly List<IGameState> _stack = new List<IGameState>();
        private readonly SplitMix64Random _seeds;

        public GameFlow(IContentCatalog catalog, GameRules rules, GameViews views, IInputSource input, ulong masterSeed, IProgressStore progress = null)
        {
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            Views = views ?? throw new ArgumentNullException(nameof(views));
            Input = input ?? throw new ArgumentNullException(nameof(input));
            Models = new ScreenModelFactory(rules.Guns);
            _seeds = new SplitMix64Random(masterSeed);
            Progress = progress ?? new InMemoryProgressStore();
            Difficulty = FindDifficulty(Progress.LastDifficultyId) ?? DefaultDifficulty();
        }

        /// <summary>판과 판 사이에 남는 기록(난이도마다 이긴 판 수 등, R-84).</summary>
        public IProgressStore Progress { get; }

        /// <summary>R-84: 다음 판에 쓸 난이도. 시작 화면에서 고른다. 처음에는 마지막에 고른 것, 없으면 보통이다.</summary>
        public DifficultyDefinition Difficulty { get; private set; }

        /// <summary>난이도를 고른다(카탈로그 순서의 번호). 없는 번호면 false.</summary>
        public bool SelectDifficulty(int index)
        {
            IReadOnlyList<DifficultyDefinition> all = Catalog.Difficulties;
            if (all == null || index < 0 || index >= all.Count) return false;
            Difficulty = all[index];
            Progress.LastDifficultyId = Difficulty.Id;
            return true;
        }

        /// <summary>시작 화면으로 간다. 진행 중인 런은 버린다.</summary>
        public void OpenTitle()
        {
            // 떠나는 상태들이 Exit에서 런을 볼 수 있게, 상태를 먼저 바꾸고 런을 놓는다.
            ChangeState(new TitleState(this));
            Run = null;
        }

        private DifficultyDefinition FindDifficulty(string id)
        {
            IReadOnlyList<DifficultyDefinition> all = Catalog.Difficulties;
            if (all == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Id == id) return all[i];
            }

            return null;
        }

        /// <summary>배수가 모두 1인 단계. 카탈로그에 없으면 첫째, 그것도 없으면 내장 보통.</summary>
        private DifficultyDefinition DefaultDifficulty()
        {
            IReadOnlyList<DifficultyDefinition> all = Catalog.Difficulties;
            if (all == null || all.Count == 0) return DifficultyDefinition.Normal;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].IsNormal) return all[i];
            }

            return all[0];
        }

        public IContentCatalog Catalog { get; }

        public GameRules Rules { get; }

        public GameViews Views { get; }

        public IInputSource Input { get; }

        public ScreenModelFactory Models { get; }

        public RunSession Run { get; private set; }

        public IGameState CurrentState => _stack.Count > 0 ? _stack[_stack.Count - 1] : null;

        public int StateDepth => _stack.Count;

        /// <summary>마스터 시드에서 다음 런 시드를 뽑아 새 런을 시작한다(UC-01).</summary>
        public void StartNewRun() => StartNewRun(_seeds.NextULong());

        public void StartNewRun(ulong seed)
        {
            Run = new RunSession(Catalog, Rules, seed, Difficulty);
            ChangeState(new StagePreviewState(this));
        }

        /// <summary>UC-02, R-68: 런이 정해 둔 다음 방에 들어가 전투를 시작한다. 방은 고르지 않는다. 들어가지 못하면 false.</summary>
        public bool EnterNextStage()
        {
            if (Run.EnterNextStage() != RunActionResult.Success) return false;
            ChangeState(new CombatState(this));
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (Input.WasPausePressed()) TogglePause();
            if (Input.WasGunInfoPressed()) ToggleGunInfo();

            IGameState state = CurrentState;
            if (state != null) state.Tick(deltaTime);
        }

        /// <summary>
        /// UC-10: 총 정보를 열거나 닫는다. 런이 있으면 어느 화면 위에든 얹을 수 있고(끝난 런의 결과 화면 위에도, R-50),
        /// 떠 있는 동안 아래 상태는 Tick을 받지 않으므로 전투도 멈춘다.
        /// </summary>
        /// <summary>
        /// UC-12: 일시 정지를 열거나 닫는다. 판이 진행 중일 때만 열린다(시작 화면·결과 화면에서는 아무 일도 없다).
        /// 총 정보가 떠 있으면 그것부터 닫는다.
        /// </summary>
        public void TogglePause()
        {
            if (CurrentState is PauseState || CurrentState is GunInfoState)
            {
                PopState();
                return;
            }

            if (Run == null || Run.Status != RunStatus.InProgress || CurrentState == null) return;
            PushState(new PauseState(this));
        }

        public void ToggleGunInfo()
        {
            if (CurrentState is GunInfoState)
            {
                PopState();
                return;
            }

            if (Run == null || CurrentState == null) return;
            PushState(new GunInfoState(this));
        }

        /// <summary>쌓인 상태 가운데 진행 중인 전투의 세계(보상·총 정보가 그 위에 떠 있어도). 전투가 없으면 null.</summary>
        public CombatWorld LiveCombatWorld
        {
            get
            {
                for (int i = _stack.Count - 1; i >= 0; i--)
                {
                    if (_stack[i] is CombatState combat) return combat.World;
                }

                return null;
            }
        }

        /// <summary>쌓인 상태를 모두 빼고 새 상태 하나로 바꾼다.</summary>
        public void ChangeState(IGameState next)
        {
            if (next == null) throw new ArgumentNullException(nameof(next));
            while (_stack.Count > 0)
            {
                int last = _stack.Count - 1;
                IGameState top = _stack[last];
                _stack.RemoveAt(last);
                top.Exit();
            }

            _stack.Add(next);
            next.Enter();
        }

        /// <summary>지금 상태 위에 새 상태를 얹는다. 아래 상태는 Tick을 받지 않는다.</summary>
        public void PushState(IGameState next)
        {
            if (next == null) throw new ArgumentNullException(nameof(next));
            IGameState covered = CurrentState;
            if (covered != null) covered.OnCovered();
            _stack.Add(next);
            next.Enter();
        }

        /// <summary>맨 위 상태를 빼고 아래 상태로 돌아간다.</summary>
        public void PopState()
        {
            if (_stack.Count == 0) return;
            int last = _stack.Count - 1;
            IGameState top = _stack[last];
            _stack.RemoveAt(last);
            top.Exit();
            IGameState uncovered = CurrentState;
            if (uncovered != null) uncovered.OnUncovered();
        }
    }
}

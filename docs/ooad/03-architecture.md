# 03. 아키텍처

> OOAD 3단계(설계 상위): 시스템을 어떤 덩어리로 나누고, 덩어리끼리 어느 방향으로만 의존하게 할지 정한다.

## 1. 계층과 의존 방향

```mermaid
flowchart TB
    subgraph Unity["Unity에 의존"]
        Editor["TapedLoaded.Editor<br/>씬 생성 · URP 설정"]
        Presentation["TapedLoaded.Presentation<br/>부트스트랩 · 렌더링 · 효과음 · IMGUI · 입력"]
        Tests["TapedLoaded.Tests.EditMode<br/>NUnit 테스트"]
    end
    subgraph Pure["순수 C# (noEngineReferences)"]
        App["TapedLoaded.App<br/>화면 흐름 · 뷰 계약 · 화면 모델"]
        Content["TapedLoaded.Content<br/>기본 콘텐츠"]
        Domain["TapedLoaded.Domain<br/>게임 규칙 · 전투 시뮬레이션"]
    end
    Editor --> Presentation
    Presentation --> App
    Presentation --> Content
    Presentation --> Domain
    App --> Domain
    Content --> Domain
    Tests --> App
    Tests --> Content
    Tests --> Domain
```

의존 규칙은 세 가지다. 어셈블리 정의(.asmdef)로 강제하므로 어기면 컴파일이 안 된다.

1. **안쪽으로만 의존한다.** Domain은 아무것도 참조하지 않는다.
2. **규칙 계층은 엔진을 모른다.** Domain·Content·App은 `noEngineReferences: true`라 `UnityEngine`을 쓸 수 없다(NFR-05).
3. **App은 Content를 모른다.** 콘텐츠는 `IContentCatalog`로 주입된다(DIP). 구체 클래스를 모두 아는 곳은 합성 루트인 `GameBootstrapper` 하나뿐이다.

## 2. 어셈블리별 책임

| 어셈블리 | 책임 | 바뀌는 이유 |
|---|---|---|
| `TapedLoaded.Domain` | 게임 규칙 전부: 스탯 계산, 부품 효과, 무게·열기·고장, 경제, 보상, 상점, 경로, 전투 시뮬레이션 | 게임 규칙이 바뀔 때 |
| `TapedLoaded.Content` | 기본 부품·총·적·방·희귀도 데이터 | 콘텐츠·밸런스가 바뀔 때 |
| `TapedLoaded.App` | 화면 흐름(상태 스택), 뷰가 지켜야 할 계약, 도메인 → 화면 모델 변환과 문구(총 이름 짓기 `GunNamer` 포함, R-35) | 화면 구성이나 흐름이 바뀔 때 |
| `TapedLoaded.Presentation` | Unity 쪽 구현: 조립, 입력, 스프라이트 렌더링, 코드로 만든 효과음, IMGUI 화면 | 그래픽·소리·UI 기술이 바뀔 때 |
| `TapedLoaded.Editor` | 프로토타입 씬 생성, URP 에셋 생성·지정 | 에디터 작업 흐름이 바뀔 때 |
| `TapedLoaded.Tests.EditMode` | 규칙·전투·흐름 테스트. 그림 파일이 콘텐츠 id마다 있는지, 제 픽셀 그대로 들어왔는지 보는 `ArtAssetTests`만 `Resources`·`AssetDatabase`를 읽는다 | 위 모두 |

"바뀌는 이유"가 서로 다르게 나눈 것이 핵심이다(SRP를 어셈블리 단위로 적용). 예를 들어 IMGUI를 UI Toolkit으로 바꿔도 Presentation만 바뀐다.

## 3. Domain 안의 패키지

네임스페이스가 패키지다. 순환이 없게 나눴다.

```mermaid
flowchart LR
    Common --> Stats
    Stats --> Effects
    Effects --> Parts
    Parts --> Guns
    Guns --> Inventory
    Parts --> Economy
    Inventory --> Rewards
    Parts --> Shops
    Effects --> Combat
    Inventory --> Combat
    Combat --> Map
    Rewards --> Map
    Map --> Catalog
    Catalog --> Runs
    Economy --> Runs
    Shops --> Runs
    Combat --> Runs
```

화살표는 "왼쪽을 오른쪽이 쓴다"는 뜻이다. 예를 들어 Effects는 Combat을 모르고, Combat이 Effects의 `IHitContext`를 구현한다.

같은 총의 다른 부품 수나 태그를 세는 효과(R-33)는 태그(`PartTag`)를 알아야 해서 Effects가 아니라 Parts에 둔다. 빌드 통로도 `IBuildSink`를 넓힌 `IPartBuildSink`를 Parts에 정의하고 Guns의 `GunBuildCalculator`가 구현한다. 그래서 Effects → Parts 방향이 그대로다.

| 패키지 | 주요 타입 |
|---|---|
| Common | `Vec2`, `IRandom`, `SplitMix64Random`, `WeightedPicker`, `MathUtil`, `Guard` |
| Stats | `GunStat`, `ModifierOp`, `StatModifier`, `StatSheet`, `StatLimits`, `GunStats` |
| Effects | `IPartEffect`, `IBuildSink`, `IHitTrigger`, `IHitContext`, `ICombatTarget`, `StatEffect`, `OnHit*Effect`, `*Trigger` |
| Parts | `PartDefinition`, `PartInstance`, `RarityDefinition`, `PartTag`, `PartMinter`, `IPartBuildSink`, `PerTagStatEffect`, `LeanBuildEffect` |
| Guns | `GunDefinition`, `Gun`, `GunBuild`, `GunBuildCalculator`, `GunRules`, `IWeightPenaltyCurve`, `ShotBoostEstimate` |
| Inventory | `Loadout`, `Bag` |
| Economy | `Wallet`, `EconomyRules` |
| Rewards | `RewardOffer`, `OfferGenerator`, `OfferRequest`, `PartSampler`, `RewardRules` |
| Shops | `Shop`, `ShopItem` |
| Combat | `CombatWorld`, `DifficultyDefinition`, `GunMount`, `ShotBoost`, `Enemy`, `EnemyShot`, `Projectile`, `Pickup`, `PlayerAvatar`, `CombatEvent`, `ArenaBounds`, `IEnemyBehavior`, `IEnemyContext`, `*Behavior`, `SpawnTable`, `StageGoal`, `CombatRules`, `CombatSetup` |
| Map | `RoomDefinition`, `StageNode`, `RouteGenerator`, `MapRules` |
| Catalog | `IContentCatalog` |
| Runs | `RunSession`, `GameRules`, `RunStatus`, `RunActionResult`, `RunStatistics` |

판과 판 사이에 남는 것(난이도마다의 기록과 마지막에 고른 난이도, R-84)은 App의 포트 `IProgressStore`를 거친다. Unity에서는 `PlayerPrefsProgressStore`(Presentation)가, 테스트와 기본값은 `InMemoryProgressStore`가 맡는다. 도메인은 기록을 모른다: `RunSession`은 난이도를 받아 그 판에 쓸 뿐이고, 끝난 판을 기록에 넣는 것은 `ResultState`다.

Presentation은 폴더(네임스페이스)로 나눈다. 그림·소리·UI는 서로 모르고 각자 App의 계약을 구현한다. 예외는 하나로, UI가 M 키와 HUD 안내 때문에 Audio의 `ISoundSwitch`만 안다.

그림 에셋은 `Assets/Art/Resources/Art/<id>.png`에 둔다. 모습이 여럿이면 `<id>-<번호>.png`(잡동사니 `junk-1`~`junk-9`)다. 코드에서 이름(id)으로 찾으려고 Resources를 쓴다. 씬이나 프리팹에 그림을 걸지 않아서 `GameBootstrapper` 하나로 게임이 서는 지금 구조가 그대로다.

| 폴더 | 주요 타입 |
|---|---|
| (바로 아래) | `GameBootstrapper`(합성 루트), `UnityInputSource` |
| Rendering | `CombatRenderer`, `SpriteFactory`, `ArtLibrary`, `SpritePool`, `CameraRig` |
| Audio | `SoundSynth`, `SoundBank`, `SfxPlayer`, `SoftClipper`, `CombatAudio`, `FlowSounds` |
| UI | `ImGuiScreenHost`, `ImGuiScreen`과 화면들, `ImGuiStyles` |

## 4. 실행 모델

```mermaid
sequenceDiagram
    participant U as Unity
    participant B as GameBootstrapper
    participant H as ImGuiScreenHost
    participant F as GameFlow
    participant C as CombatState
    participant W as CombatWorld
    participant G as CombatViewGroup
    participant R as CombatRenderer
    participant A as CombatAudio
    U->>B: Update()
    B->>H: FlushPendingActions()
    Note over H: 지난 프레임 OnGUI에서 눌린 버튼을 여기서 실행
    B->>F: Tick(deltaTime)
    Note over F: 먼저 총 정보 키(Tab/I)를 보고 총 정보를 얹거나 뺀다(R-27)
    F->>C: Tick(deltaTime)
    loop 누적 시간이 1/60초 이상인 동안
        C->>W: Step(1/60, 입력)
        C->>G: Present(Events)
        G->>R: Present(Events) — 연출 고리 등
        G->>A: Present(Events) — 효과음
    end
    U->>R: LateUpdate() — 세계를 읽어서 그림
    U->>H: OnGUI() — 모델을 읽어서 그림
```

- **고정 시간 간격**: 전투는 화면 프레임과 무관하게 1/60초씩 진행한다. 같은 시드와 같은 입력이면 결과가 같다.
- **단방향 데이터**: 세계 → 이벤트·읽기 전용 접근 → 렌더러·전투 소리. 둘 다 세계를 바꾸지 않는다.
- **입력 지연 실행**: IMGUI는 한 프레임에 OnGUI를 여러 번(레이아웃·그리기) 부른다. 그 사이에 화면이 바뀌면 레이아웃이 깨지므로, 버튼 결정은 큐에 넣었다가 다음 Update에서 실행한다.
- **단축키**: 선택지 단축키(숫자·←/→·Enter 등)도 OnGUI의 KeyDown 이벤트로 받아 버튼과 같은 큐에 넣는다. 키를 누르고 있으면 KeyDown이 반복해서 오므로, `ImGuiScreenHost`가 눌려 있는 키를 기억해 두고 새로 눌린 한 번만 화면에 넘긴다(`ConsumeKey`). 창이 포커스를 잃으면 기억을 비운다.
- **소리**: 전투 소리는 렌더러처럼 전투 이벤트만 보고 낸다(`CombatAudio`, `CombatViewGroup`으로 렌더러와 나란히 붙인다). 화면 흐름 소리는 상태 객체가 행동 결과를 보고 `ISoundEffects` 포트로 신호(`SoundCue`)를 보낸다. 소리는 시작할 때 코드로 만든 AudioClip을 AudioSource 24개로 돌려 쓴다. 출력 끝(AudioListener)에 붙은 `SoftClipper`는 오디오 스레드에서 돌기 때문에 유니티 API를 쓰지 않는다. M 키(음소거)는 IMGUI 호스트가 받는다. 소리가 안 나는 까닭(에디터 음소거, 출력 장치 없음 등)은 `SfxPlayer.Problem`으로 알아내 화면 오른쪽 위와 콘솔에 알린다.

## 5. 결정성(NFR-02)

```mermaid
flowchart LR
    M["마스터 시드<br/>(Inspector 또는 시각)"] --> F["GameFlow<br/>SplitMix64"]
    F -->|런마다 하나| S["RunSession 시드"]
    S -->|줄기 1| RT["방 난수<br/>(스테이지마다 하나씩 차례로)"]
    S -->|"줄기 2, n번째 보상"| OF["보상 후보·리롤 난수"]
    S -->|"줄기 3, s번째 스테이지"| SH["고물상 난수"]
    S -->|"줄기 4, s번째 스테이지"| CR["전투 난수"]
```

난수 줄기를 넷으로 나눴다(2026-12-25, `SplitMix64Random.Keyed(씨앗, 줄기, 번호)`). 방은 제 줄기에서 스테이지마다 하나씩 뽑고, 보상은 n번째 보상마다(리롤은 그 흐름을 이어 쓴다), 고물상과 전투는 스테이지 번호마다 새 흐름을 만든다. 그래서 **같은 씨앗이면 무엇을 고르든 방 순서, n번째 보상의 첫 후보, 고물상 진열대, 전투 난수의 시작이 같다.** ~~다음 방·보상·상점이 줄기 하나를 차례로 쓰고 전투만 Fork로 떼었다~~ → 리롤 한 번, 고물상 한 번이 그 뒤의 방과 후보를 모두 바꿔서, 런 시뮬레이션이 "같은 씨앗끼리" 견준다는 말이 첫 선택 뒤로는 맞지 않았다.


전투 난수를 따로 떼어 내서(Fork), 전투에서 난수를 몇 번 쓰든 다음 보상 후보와 다음 방은 흔들리지 않는다. 다음 방(R-68)은 런을 만들 때와 스테이지를 끝낼 때 정해 두므로, 작업대가 다음 방 이름을 묻든 말든 난수 흐름이 같다. 강해지는 탄(R-31)과 벽 튕김(R-32)은 열·발 수·위치로만 정해지고 난수를 쓰지 않으므로, 그런 부품이 없는 판의 결과는 예전과 같다. 엘리트(R-36)는 전투 난수로 종류와 자리를 고르므로 버티기 방의 전투는 예전과 달라지지만, 보상 후보와 방 순서는 그대로다. 효과음의 음높이 흔들기는 화면 쪽 난수를 따로 쓰므로 전투 난수를 건드리지 않고, 쏨(`GunFired`) 이벤트도 난수를 쓰지 않는다.

## 6. 성능 전략(NFR-01)

| 위험 | 대응 |
|---|---|
| 개체마다 GameObject·MonoBehaviour | 시뮬레이션은 순수 C# 객체. 화면은 `SpritePool`이 렌더러를 재사용 |
| 탄·적 생성/파괴 GC | 적·탄·잡동사니 모두 풀에서 꺼내 쓴다. 죽은 개체는 swap-back으로 지운다 |
| 충돌 검사 O(탄 × 적) | `SpatialHashGrid`로 주변 칸만 검사 |
| 빠른 탄이 작은 적을 통과 | 한 스텝 이동을 최대 4번으로 나눠 충돌 검사 |
| 검색 버퍼 할당 | 용도별 버퍼를 미리 만들어 재사용(충돌·튕김·적중 효과·밀어내기) |
| 효과음 폭주(한 스텝에 맞음 수십 개) | 같은 소리는 최소 간격과 동시 개수로 거르고, 목소리 24개를 돌려 쓴다(넘치면 가장 오래된 것을 끊는다). 소리는 시작할 때 한 번만 만든다(NFR-07) |

## 7. 호환성(NFR-06)

| 항목 | 처리 |
|---|---|
| Unity 버전 | Unity 6(6000.0) 이상. URP 17이 필요해서다. 문법은 Unity가 지원하는 C# 9 이하만 쓴다(record·init·파일 범위 네임스페이스 없음) |
| 입력 | `ENABLE_LEGACY_INPUT_MANAGER` / `ENABLE_INPUT_SYSTEM` 정의를 보고 켜진 쪽을 쓴다. 둘 다 못 쓰는 설정이면 시작할 때 경고를 남긴다 |
| 패키지 | `Packages/manifest.json`에는 실제로 쓰는 것만 적는다: Test Framework, IMGUI 모듈, 오디오 모듈(효과음), IDE 연동. URP는 버전을 손으로 적지 않고 `UrpSetup`이 에디터에 맞는 버전으로 설치한다. 내장 모듈 목록은 에디터 버전마다 달라서(예: VR 모듈은 6.3부터 obsolete이고 제거될 예정) 안 쓰는 모듈까지 적으면 새 버전에서 패키지를 못 찾을 수 있다. 물리 등은 필요할 때 Package Manager > Built-in에서 켠다 |
| 렌더 파이프라인 | URP + 2D 렌더러. Built-In Render Pipeline은 Unity 6.5부터 지원 중단이라 쓰지 않는다. 파이프라인 에셋은 GUID가 박힌 YAML이라 손으로 쓰지 않고, `UrpSetup`이 처음 열 때 URP 패키지가 없으면 Package Manager로 설치하고(버전은 에디터가 고른다), URP API로 에셋을 만들어 지정한다. URP 코드는 `TL_URP` 정의 안에 있어서 패키지가 없어도 컴파일된다(이미 다른 파이프라인이 지정돼 있으면 건드리지 않는다). 스프라이트는 `Sprite-Unlit-Default`를 쓰고, 셰이더가 빌드에서 빠져도 렌더러 기본 재질로 보인다 |
| 한글 | UI는 픽셀 글꼴 Galmuri11 Bold·보통(`Resources/Fonts/`, SIL OFL 1.1)를 쓴다(04-design 4.3). 파일이 없을 때만 `GameBootstrapper.uiFont`로 돌아가고, 그것도 없으면 IMGUI 기본 폰트(OS 폰트)다 |
| 씬 | `Assets/Scenes/Prototype.unity` 하나. 카메라와 `GameBootstrapper`만 있고 나머지는 코드가 조립한다. 빌드 설정에 등록돼 있다. 같은 씬을 `Taped-Loaded > Create Prototype Scene`으로 다시 만들 수 있다 |

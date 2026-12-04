# Taped & Loaded

잡동사니를 테이프로 덕지덕지 붙여 총 3자루를 개조하며 버티는 탑뷰 뱀서라이크(불릿 헤븐). Unity 프로젝트다.

> **상태: v0.1 프로토타입.** 한 판을 처음부터 끝까지 할 수 있다. 주인공·적·보스·잡동사니·총·바닥·벽은 AI(Retro Diffusion)로 뽑은 망가풍 픽셀아트이고(모두 1유닛 = 32px), 탄·효과·파편은 코드로 그린 도트다. 새 적 여덟(토스터·식빵·서빙 로봇·스프링클러·전자레인지·무선 충전기·다리미·세탁기)은 아직 코드로 그린 임시 그림이다(`tools/art/placeholders.py`). UI는 임시(IMGUI)다.

## 실행하기

1. Unity Hub → **Add** → **Add project from disk** → 이 레포 폴더를 고른다.
2. 에디터 버전은 `6000.3 LTS`로 적어 뒀다. 다른 버전만 있으면 Hub가 물어보는데, **Unity 6(6000.0) 이상**이면 골라도 된다.
3. 처음 열면 URP 패키지가 없을 때 자동으로 설치되고, URP(2D 렌더러) 설정이 `Assets/Settings`에 만들어진다. 안 되면 메뉴 **Taped-Loaded > Setup URP**.
4. `Assets/Scenes/Prototype.unity`를 열고 **Play**. (씬이 망가지면 **Taped-Loaded > Create Prototype Scene**으로 다시 만든다.)

처음 열면 Unity가 `.meta` 파일, `ProjectSettings/`의 나머지 설정, `Packages/packages-lock.json`, URP 에셋(`Assets/Settings`, `UniversalRenderPipelineGlobalSettings`)을 만든다. **모두 커밋한다.** 특히 `.meta`는 에셋의 GUID라서, 사람마다 따로 생기면 씬과 프리팹의 참조가 깨진다.

| 입력 | 동작 |
|---|---|
| WASD / 방향키 | 이동 |
| Tab / I | 총 정보(총 3자루의 전체 성능과 붙은 부품). 보는 동안 게임이 멈춘다 |
| (자동) | 총 3자루가 각자 가장 가까운 적을 조준해서 쏜다 |
| 1 · 2 · 3 | 선택 화면에서 그 방·총·상품 고르기 |
| ← / → (A / D) | 방·보상·가방·상품 카드 고르기 |
| Enter / Space | 다음으로(방 고르기 "여기로 간다", 작업대 "다음 방으로", 상점 "나가기", 결과 "다시 시작") |
| B · R · X | 보상: 가방에 넣기 · 리롤 · 건너뛰기. 작업대: X 분해 |
| S | 작업대: 고물상 들르기 |
| M | 소리 끄기/켜기. 껐는지는 다음 실행에도 남는다 |
| 마우스 | 화면 버튼 (버튼에 단축키가 적혀 있다) |

`Game` 오브젝트의 `GameBootstrapper`에서 **Seed**를 0이 아닌 수로 두면 같은 판(같은 방·보상 후보)이 다시 나온다.

## 한 판의 흐름

```mermaid
flowchart LR
    A[방 고르기] -->|전투 방| B[전투: 60초 버티기]
    A -->|7번째 스테이지| F[보스: 셋 중 하나]
    B -->|잡동사니 게이지가 차면| C[3택1 보상]
    C -->|고르면 전투 계속| B
    B -->|버티면| D[작업대]
    D -->|들르기| E[고물상]
    E -->|나가기| D
    D --> A
    F -->|처치| G[승리]
    B -->|쓰러지면| H[패배]
    F -->|쓰러지면| H
```

- 부품은 총 하나에 **개수 제한 없이** 붙인다. 대신 **무게**(한도를 넘으면 공속이 제곱으로 떨어짐)와 **열기**(과열되면 못 쏨)가 견제한다. 둘 다 붙이기 전에 미리보기 숫자로 보인다. 적재 한도는 작업대에서 **고철로 늘릴 수 있다**(같은 총은 할수록 비쌈).
- 부품마다 **희귀도**가 정해져 있다: 흔함 < 드묾 < 희귀 < 전설. 희귀도는 수치를 키우지 않는다. 희귀할수록 능력 자체가 독특하고(전설: 전동 드릴, 자동차 배터리, 소화기, 믹서기 칼날, 가스 토치), 뒤 스테이지로 갈수록 자주 나온다.
- 부품은 45종이다. 부품마다 하는 일(관통, 폭발, 화상, 밀치기, 치명타…)은 정해져 있고, **수치는 범위 안에서 굴려진다**. 카드에 `피해 −6 [−7~−5]`, `공속 +3 [2~4]`처럼 굴린 값과 범위가 함께 보인다. 보이는 수치는 모두 정수다(공속 1 = 초당 0.1발, 탄 크기 = 탄 지름 도트).
- 총의 리듬이나 조건을 바꾸는 부품도 있다: 뜨거울수록 세지는 숯 덩어리, 과열이 풀리면 세 발을 크게 쏘는 압력솥 추, 다 식기 전에 과열을 풀어 주는 온도 조절기(과열은 원래 열이 0이 되어야 풀린다), 4발마다 큰 탄을 쏘는 태엽 장치, 벽에 튕기는 고무 타이어 조각, 다른 부품이 적을 때만 켜지는 고무 패킹, 다른 전기 부품을 모을수록 세지는 멀티탭.
- 공격 방식을 통째로 바꾸는 부품도 있다: 가스 토치를 붙인 총은 화염방사기가 되어 짧고 굵은 불길을 쉼 없이 뿜는다(관통, 화상, 대신 사거리 4). 방식은 한 총에 하나만 켜지고, 다른 부품은 그대로 섞인다.
- 총 이름은 붙인 부품을 따라 바뀐다. 처음엔 "노란 고물총"이고, 가장 많이 붙은 태그에 따라 "노란 산탄총", "노란 대포"처럼 된다.
- 효과음은 에셋 없이 코드로 만든 임시 소리다(28가지). 부품을 붙이면 테이프 찢는 소리가 나고, 잡동사니를 연달아 주우면 음이 올라간다. 바꾸고 싶은 소리는 `Assets/Scripts/Presentation/Audio/SoundBank.cs` 한 파일에 모여 있다.
- 전투는 **벽이 있는 방**에서 한다. 적은 고장 나서 폭주한 집 안 기계들이고, 저마다 움직임과 공격이 다르다(이리저리 내달리는 미니 청소봇, 물결치듯 날아오는 드론, 거리를 두고 쏘는 경비 로봇, 굴러서 돌진하는 쇠공 로봇, 부수면 식빵 두 장으로 나뉘는 토스터, 쟁반으로 앞을 막는 서빙 로봇, 바닥 밑에 숨었다 솟아올라 물을 뿌리는 스프링클러, 코앞에서 "띵" 하고 터지는 전자레인지, 둘레의 적을 고치는 무선 충전기, 뜨거운 자국을 남기는 다리미, 탄을 나선으로 뿜는 세탁기…). 서빙 로봇은 둘레를 돌거나 폭발·화상·벽 튕김으로 뚫고, 스프링클러는 흙 둔덕으로 숨어 있는 동안 맞지 않고, 전자레인지는 무리 쪽으로 끌고 가면 같이 터진다. 방마다 나오는 적 구성이 다르다. 공격 직전에는 붉게 달아오르며 방향 선이나 고리로 예고한다. 보스는 로봇 경비견·로봇청소기·3D 프린터 중 하나가 무작위로 나온다. 버티기 방에는 중간에 금색 테두리의 **엘리트**가 두 번 나온다(크고 질기지만 잡동사니를 많이 준다).
- 탄이 적을 맞히면 그 자리에 **피해 숫자**가 떠오른다(치명타는 노랑 + "!", 방패에 막히면 회청색, 주인공이 다치면 빨강). 모양과 시간은 `Presentation/Rendering/DamageNumbers.cs`에 모여 있다.
- 붙인 부품은 떼지 않는다. 그래서 붙이기 전에 미리보기를 보고 고른다. 가방에 있는 부품은 **분해**해서 고철로 바꾼다.
- 고철은 보상 리롤, 고물상, 적재 보강에 쓴다. 고물상은 스테이지를 끝낼 때마다 작업대에서 들를 수 있고(스테이지를 쓰지 않는다), 부품 3개를 부품 값의 60%에 판다.

## 테스트

**Window > General > Test Runner > EditMode > Run All.** 테스트는 188개다. 규칙과 전투가 순수 C#이라 씬이나 Play 모드 없이 몇 초 안에 끝난다.

GitHub에 푸시하면 **CI**(GitHub Actions)가 Unity 없이 같은 테스트를 돌린다. 순수 C# 계층(Domain·Content·App)을 C# 9·.NET Standard 2.1로 컴파일하고, 그림 파일을 보는 `ArtAssetTests` 3개를 뺀 185개를 돌린다. 결과는 커밋 옆 ✅/❌로 보이고, 실패하면 테스트 이름·메시지나 컴파일 오류가 주석으로 남는다. Presentation·Editor는 CI에서 컴파일하지 않으므로 Unity에서 본다. 프로젝트 파일은 `ci/`, 워크플로는 `.github/workflows/ci.yml`이다.

## 소리가 안 나면

효과음은 처음 방을 고를 때부터 난다. 안 들리면 먼저 화면 오른쪽 위를 본다. 게임이 알아낼 수 있는 까닭(Unity 음소거, Disable Unity Audio, 출력 장치 없음 등)이면 거기에 빨간 글씨로 뜨고 Console에도 `[Taped & Loaded]`로 남는다.

- **Unity 음소거**: Game 창 위쪽의 스피커 단추(Mute Audio)를 끈다.
- **음소거 중 · M으로 켜기**: 게임 안에서 M으로 꺼 둔 것이다. M을 누르면 확인음과 함께 켜진다.
- 아무것도 안 뜨는데 안 들리면 Unity 밖의 문제다: 운영체제 볼륨 믹서에서 Unity가 꺼져 있지 않은지, Unity가 지금 듣고 있는 출력 장치(스피커·이어폰)로 소리를 내는지 확인한다. Unity를 켠 뒤에 장치를 바꿨다면 Unity를 다시 켠다.

## 글꼴과 한글

UI는 한글 픽셀 글꼴 **Galmuri11 Bold·보통**(© Lee Minseo, SIL Open Font License 1.1)를 쓴다. 파일과 라이선스는 `Assets/Art/Resources/Fonts/`에 있다. 픽셀 글꼴이라 UI 배율이 1 이상(게임 창이 1280×720 이상)일 때 가장 또렷하다. 에디터 Game 창을 작게 두면 글자가 부드럽게 줄어든다.

글꼴 파일이 없어져서 한글이 네모로 보이면 `Game` 오브젝트 → `GameBootstrapper` → **UI Font**에 한글 폰트(.ttf/.otf)를 넣는다.

## 구조

```text
Assets/
├─ Scripts/
│  ├─ Domain/        게임 규칙·전투 시뮬레이션 (순수 C#, UnityEngine 참조 불가)
│  ├─ Content/       기본 콘텐츠: 부품·총·적·방·희귀도 (순수 C#)
│  ├─ App/           화면 흐름(상태 스택)·뷰 계약·화면 모델과 문구 (순수 C#)
│  ├─ Presentation/  Unity 쪽: 조립(GameBootstrapper)·입력·스프라이트 렌더링·효과음·IMGUI
│  └─ Editor/        프로토타입 씬 생성·URP 설치/설정
├─ Tests/EditMode/   NUnit 테스트
├─ Art/Resources/Art/ AI로 뽑은 스프라이트 <id>.png (적은 EnemyDefinition.Id, 그 밖에 player·gun·floor·wall, 잡동사니는 junk-1~9, 바닥 얼룩은 decal-1(모양만 옅게 쓴다). 모두 1유닛 = 32px로 뽑는다)
├─ Scenes/          Prototype.unity (카메라 + GameBootstrapper)
└─ Settings/        URP 에셋 (처음 열 때 생성)
docs/ooad/           설계 문서
tools/               Unity 밖 도구(Python): C# 정적 점검, Mermaid 검사, 효과음 미리듣기, 그림 생성, CI 결과 읽기, 부품 어림 표 (tools/README.md)
ci/                  CI용 .NET 프로젝트: asmdef를 따라 Domain·Content·App·EditMode 테스트를 Unity 없이 컴파일 (.github/workflows/ci.yml)
                     TapedLoaded.Balance: 실제 전투를 돌려 부품마다 장면별 DPS를 재는 측정 (docs/balance-notes.md 4절)
```

의존은 안쪽으로만 간다: `Presentation → App → Domain ← Content`. 어셈블리 정의(.asmdef)로 강제하므로 Domain에서 `UnityEngine`을 쓰거나 App에서 Content를 참조하면 컴파일이 안 된다.

## 어디를 고치나

| 하고 싶은 것 | 고칠 곳 |
|---|---|
| 규칙 수치(가격, 열기, 보상 게이지 등) | `Domain/*/…Rules.cs` (`GameRules`가 모아 둔다) |
| 콘텐츠 수치, 부품 추가 | `Content/BuiltInParts.cs`, `BuiltInGuns.cs`, `BuiltInWorld.cs` |
| 새 효과 종류 | `Domain/Effects`에 클래스 추가 + `App/Models/TextFormatting.cs`에 설명 등록 ([설계 §10](docs/ooad/04-design.md#10-확장하는-방법)) |
| UI 교체 | `App/Views/ViewContracts.cs`의 인터페이스를 새로 구현 |
| 효과음 | `Presentation/Audio/SoundBank.cs` (Unity 없이 들어 보기·대조는 `tools/sfx`) |
| 임시 그림(돈 안 듦) | `tools/art/placeholders.py`에 그리는 함수를 더하고 돌린다. 같은 id로 AI 그림을 `--pick`하면 덮어쓴다 |
| 그림 추가·다시 뽑기 | `tools/art/recipes.py`에 id·크기·설명을 적고 `tools/art/generate.py`로 후보를 뽑아(값을 먼저 보여 준다) `--pick`으로 넣는다. 잡동사니처럼 모습이 여럿인 것은 시트를 뽑아 `--cut`으로 자른 뒤 고른다. 그림은 1유닛 = 32px 밀도로 뽑는다(게임이 늘이지 않는다). 그림이 없으면 도형으로 그린다 |

## 설계 문서

OOAD 순서대로 썼다. [docs/ooad/README.md](docs/ooad/README.md)부터 읽으면 된다.

1. [요구사항](docs/ooad/01-requirements.md): 범위, 확정 규칙, 유스케이스
2. [도메인 모델](docs/ooad/02-domain-model.md): 개념, 용어집, 공식, 불변식
3. [아키텍처](docs/ooad/03-architecture.md): 계층, 어셈블리, 결정성, 성능
4. [상세 설계](docs/ooad/04-design.md): 클래스·시퀀스·상태 다이어그램, 패턴, 추적성
5. [반복 계획](docs/ooad/05-roadmap.md): 다음 할 일과 위험

## 요구 사항

- Unity 6(6000.0) 이상
- 렌더 파이프라인: URP(2D 렌더러). Built-In Render Pipeline은 Unity 6.5부터 지원 중단(deprecated)이라 쓰지 않는다
- 입력: 구 Input Manager 또는 Input System 패키지(둘 다 켜져 있어도 됨)
- 패키지는 꼭 필요한 것만 넣었다(URP, Test Framework, IMGUI 모듈, 오디오 모듈, IDE 연동). 물리 같은 다른 내장 모듈은 쓸 때 **Package Manager > Built-in**에서 켠다.

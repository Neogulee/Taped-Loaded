# Taped & Loaded 작업 안내

잡동사니를 총 3자루에 테이프로 붙여 가며 버티는 Unity 서바이버라이크 프로토타입이다. 사용자와는 한국어로 이야기한다.

## 먼저 읽을 것

- `README.md`: 실행, 조작, 구조, 어디를 고치나, 테스트 개수, 소리가 안 날 때
- `docs/ooad/01~05`: 요구사항(규칙 번호·UC·NFR) → 도메인 모델(R-xx 공식·불변식) → 아키텍처 → 상세 설계(다이어그램·결정·추적성) → 반복 계획(끝낸 것·남은 것·열린 문제)
- 지금 열린 문제와 다음 할 일은 `docs/ooad/05-roadmap.md`의 "남은 것"과 "열린 문제"에 있다.

## 지켜 온 규칙

- 기능이나 규칙을 바꾸면 같은 커밋에서 `docs/ooad` 문서와 README도 고친다. 새 규칙에는 R-번호를 붙이고, 없앤 규칙은 지우지 않고 ~~취소선~~과 까닭을 남긴다. 테스트는 04-design의 추적성 표에 잇는다.
- 계층: Domain·Content·App은 순수 C#이다(UnityEngine 금지, asmdef가 강제). Unity 코드는 Presentation과 Editor에만 둔다.
- 문법은 C# 9 이하, 그중 Unity가 지원하는 것만 쓴다(record·init·파일 범위 네임스페이스 없음).
- 새 `.cs` 파일마다 `.meta`를 같이 만든다(`fileFormatVersion: 2`와 고유한 `guid` 두 줄). 새 폴더에도 폴더 `.meta`를 만든다.
- MonoBehaviour는 파일 하나에 하나만 두고, 파일 이름을 클래스 이름과 같게 한다.
- 테스트 개수(`[Test]` + `[TestCase]`)를 README와 05-roadmap에 적어 둔다. 바뀌면 같이 고친다.
- 요청 범위를 넘는 일은 하기 전에 묻는다. 커밋 메시지는 한국어로 쓴다. 지금까지는 작업 묶음마다 main에 커밋하고 푸시했다.

## main에 올리는 법 (여러 세션이 같은 main에 올린다)

다른 세션이 같은 시각에 main에 올릴 수 있다. 2026-12-07에 두 세션이 서로의 커밋을 한 번씩 덮어썼다(6fc95e3 → 507479c, 507479c·fc66c58 → 979ad5f). 둘 다 강제 푸시가 아니었는데도 일어났다. 작업 폴더의 파일 전체를 새 main으로 올리면 그 사이 남이 바꾼 것이 통째로 빠지기 때문이다.

- **내 변경만 최신 main 위에 얹는다.** `git fetch` 뒤 `git rebase origin/main`(또는 내 커밋을 `git cherry-pick`)으로 합친다. 충돌은 양쪽 내용을 다 살려서 푼다.
- **쓰지 않는다**: `git reset --soft origin/main` 뒤 커밋, 다른 브랜치 트리를 그대로 커밋(`commit-tree`), `checkout <브랜치> -- .`, 강제 푸시. 모두 남의 변경을 지운다.
- **푸시 직전에 `python3 tools/git/push_check.py`를 돌린다.** main이 앞서 있으면(끝 코드 2) rebase부터, 앞 커밋들이 넣은 줄을 지운다고 나오면(1) 일부러 고친 것인지 보고 아니면 되살린다. 손으로 볼 때는: `git fetch` 뒤 `git log HEAD..origin/main`이 비어 있지 않으면 main이 바뀐 것이다. 다시 rebase하고, 코드가 겹쳤으면 CI를 다시 본 뒤 올린다. 올린 뒤 `git diff <올리기 전 origin/main> HEAD --stat`에 내가 건드리지 않은 파일이나 지운 줄이 있으면 바로 고친다. CI의 "main 덮어쓰기 점검"이 경고 주석을 남겼는지도 `tools/ci/status.py`로 본다.
- 규칙 번호(R-xx)·테스트 개수도 겹칠 수 있다. 합칠 때 최신 main의 마지막 번호와 개수를 보고 내 것을 그 뒤로 옮긴다.
- main을 덮어쓴 것을 알게 되면 되돌리지 말고, 지워진 쪽 내용을 되살리고 내 변경을 그 위에 다시 얹는 커밋을 올린 뒤 사용자에게 알린다.

## 이 환경의 한계와 도구

- 이 작업 환경에는 C# 컴파일러가 기본으로는 없다. `apt-get install -y --no-install-recommends dotnet-sdk-8.0`이 되는 곳이면 `tools/localtest/run.sh`로 순수 C# 계층을 컴파일하고 테스트를 돌린다(NuGet 없이, NUnit 대역으로. `--sim N`은 런 시뮬레이션). 대역은 진짜 NUnit과 다를 수 있으니 마지막 확인은 CI다. 설치가 안 되는 곳에서는 CI만 쓴다. **CI**(GitHub Actions, `.github/workflows/ci.yml`)가 푸시마다 Domain·Content·App을 진짜 컴파일러로 컴파일하고(C# 9, .NET Standard 2.1) EditMode 테스트를 돌린다(Unity가 필요한 `ArtAssetTests` 4개는 뺀다). C#을 고치면 `python3 tools/check_csharp.py`로 먼저 보고, 푸시한 뒤 `python3 tools/ci/status.py`로 결과를 기다려 실패(테스트 이름·메시지, 컴파일 오류 파일:줄)를 고친다. 프록시가 Actions API(로그)를 막아서 이 도구는 Checks API의 주석만 읽는다. 결과를 보려고 main에 시험 커밋을 쌓지 말고, 여러 번 고쳐야 할 것 같으면 브랜치에서 돌린 뒤 합쳐서 올린다.
- CI의 "부품 밸런스 측정" 작업(`ci/TapedLoaded.Balance`)은 푸시마다 실제 전투로 부품 68종 × 장면 10개의 DPS를 잰다. 결과는 `python3 tools/ci/status.py --save "부품 밸런스 측정" <파일>`로 받고, 수치를 바꿨으면 `docs/balance-notes.md` 4절 표를 갈아 끼운다.
- 런 시뮬레이션으로 규칙을 정할 때: 손잡이는 환경변수 실험 스위치(`TL_*`, `tools/README.md`의 표)로 바꿔 잰다. 탄·예고처럼 피하는 솜씨에 달린 위협은 기본 봇과 `TL_BOT=sidestep` **둘 다** 돌려서, 한쪽에서만 나오는 효과는 봇 탓으로 보고 규칙으로 켜지 않는다(balance-notes 9-1). 방 사건별 표처럼 칸마다 수십 판인 표는 15 %p 아래 차이를 읽지 않는다. 견줄 기준은 balance-notes 11절이다.
- CI가 덜 보는 것: Presentation은 진짜 UnityEngine 대신 손으로 적은 대역(`tools/unitystub/UnityStub/`)으로 컴파일한다(`tools/unitystub/check.sh`, CI도 돌린다). 없는 이름·인자·CS0120은 잡지만 대역에 잘못 적은 Unity API와 실행 중 동작은 못 잡으니 마지막 확인은 사용자의 Unity다. 대역에 없는 Unity 멤버를 새로 쓰면 진짜 API에 있는지 확인하고 대역에 더한다. Editor 폴더는 대역이 없어 `check_csharp.py`만 본다. UnityEngine·UnityEditor를 쓰는 테스트 파일을 새로 만들면 `ci/TapedLoaded.Tests.EditMode/*.csproj`의 Remove에 더하고, asmdef 참조를 바꾸면 `ci/`의 프로젝트 참조도 같이 바꾼다.
- 정적 점검기(`check_csharp.py`)는 `static` 메서드 안에서 인스턴스 멤버를 부르는 실수(CS0120)를 못 잡는다. Presentation은 `tools/unitystub/check.sh`가 잡는다. Editor 폴더에서 `static`을 붙이거나 뗄 때는 본문을 직접 본다.
- 그림 생성은 Retro Diffusion API를 쓴다. 키는 환경변수 `RETRO_DIFFUSION_API_KEY`(Cursor Runtime Secret)로 들어온다. 주인공·보스의 방향별 그림이나 애니메이션처럼 PixelLab이 나은 것에는 `PIXELLAB_API_KEY`도 있다(API v2 `https://api.pixellab.ai/v2`, `Authorization: Bearer`). 생성은 돈이 드니 `check_cost`로 값을 먼저 사용자에게 보여 준다. 계획과 API 요약은 05-roadmap "남은 것" 5번. 뽑기는 `tools/art/generate.py`(`--yes` 없이 돌리면 값만 본다). Retro Diffusion API는 달러 잔액만 쓰고 웹의 무료 크레딧은 못 쓴다.
- Mermaid 다이어그램을 고치면 `python3 tools/check_mermaid.py`를 돌린다.
- 효과음을 고치면 `tools/sfx/`를 쓴다: `recipes.py`에서 고쳐 `preview.py`로 듣고, `SoundBank.cs`에 옮긴 뒤 `verify_cs.py`로 대조한다.
- 도구 설명과 알려진 오탐 유형은 `tools/README.md`에 있다.

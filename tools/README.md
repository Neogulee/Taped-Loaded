# tools

Unity 밖에서 쓰는 개발 도구. 모두 Python 3.9 이상이고, Unity는 이 폴더를 읽지 않는다(Assets 밖).
결과물(`tools/out/`, `tools/sfx/out/`, `tools/art/out/`)은 git에 올리지 않는다.

| 도구 | 언제 | 하는 일 |
|---|---|---|
| `ci/status.py` | 푸시한 뒤 | 그 커밋의 CI(컴파일·EditMode 테스트) 결과를 기다렸다가 보여 준다. 실패한 테스트 이름·메시지, 컴파일 오류 파일:줄, 정적 점검 새 지적. Checks API를 `gh`로 읽는다 |
| `ci/status.py --save 제목 파일` | 밸런스 측정 결과를 받을 때 | 그 제목의 notice 조각을 순서대로 붙여 파일로 쓴다. 예) `--save "부품 밸런스 측정" /tmp/balance.md`, `--save "부품 조합 측정" /tmp/pairs.md` |
| `ci/TapedLoaded.Balance/focus.txt`, `builds.txt` | 새 부품을 넣거나 빌드를 견줄 때 | "부품 조합 측정"(CI, `--pairs`)이 읽는다. `focus.txt`의 부품은 짝 전체를 시너지 순서로 따로 적고, `builds.txt`의 빌드(`이름 \| 1번 총 \| 2번 총 \| 3번 총`, 부품 id는 쉼표로)는 총 셋이 함께 쏘게 해서 잰다. 결과 읽는 법은 `docs/balance-notes.md` 5절 |
| `ci/status.py --save "런 시뮬레이션" 파일` | 런 시뮬레이션 결과를 받을 때 | 커밋 메시지에 `[sim]`(판 수를 바꾸려면 `[sim 200]`)을 넣고 푸시하면 CI가 봇으로 한 판 전체를 돌린다(`ci/TapedLoaded.Balance --runs`, `docs/balance-simulator.md`). 결과 읽는 법은 `docs/balance-notes.md` 7절. main에 시험 커밋을 쌓지 말고 브랜치에서 돌린다 |
| `git/push_check.py` | main에 푸시하기 직전 | `git fetch` 뒤 최신 main이 HEAD의 조상인지(아니면 rebase부터), 내 커밋 묶음이 바로 앞 8커밋이 넣은 줄·파일을 지우는지 본다. 2026-12-07의 덮어쓰기 두 번(507479c, 979ad5f)을 모두 잡는다. 일부러 고친 줄도 걸리니 목록을 보고 판단한다. CI의 "main 덮어쓰기 점검"이 main 푸시마다 같은 것을 경고 주석으로 남긴다 |
| `ci/notice_file.py` | CI 안에서 | 파일 내용을 notice 주석으로 남긴다. 주석 하나가 4KB 남짓에서 잘려서 줄 단위로 나눈다 |
| `ci/trx_annotations.py` | CI 안에서 | `dotnet test`의 .trx를 GitHub 주석(통과 수, 실패마다 한 줄)으로 바꾼다. 직접 돌릴 일은 없다 |
| `check_csharp.py` | C# 코드를 고친 뒤 | 정적 점검 셋을 돌리고, 알려진 오탐을 뺀 **새 지적만** 보여 준다 |
| `check_mermaid.py` | 설계 문서의 다이어그램을 고친 뒤 | `docs/ooad/*.md`, `README.md`의 Mermaid 블록이 그려지는지 본다 |
| `sfx/preview.py` | 효과음을 고치거나 들어 볼 때 | Unity 없이 같은 소리를 wav/mp3로 만든다. 크기 표와 제안 크기도 보여 준다 |
| `sfx/verify_cs.py` | `SoundBank.cs`를 고친 뒤 | C# 레시피·크기 표가 파이썬 판(`sfx/recipes.py`)과 같은지 대조한다 |
| `balance/part_audit.py` | 부품 수치를 고친 뒤, 밸런스를 볼 때 | 부품 하나를 시작 총에 붙였을 때의 DPS 배율·초당 열·값을 표로 뽑는다(파이썬으로 옮긴 어림). 결과는 `docs/balance-notes.md` 3절에 붙인다 |
| `art/generate.py` | 그림을 새로 뽑을 때 | 값을 먼저 보여 주고, `--yes`면 Retro Diffusion(또는 PixelLab)으로 후보를 뽑아 `tools/art/out/`에 쌓는다. `--pick`으로 고른 것만 `Assets/Art/Resources/Art/`에 `.meta`와 함께 넣는다 |
| `art/placeholders.py` | AI로 뽑기 전 임시 그림이 필요할 때 | 돈 없이 코드로 도트 그림을 그려(ENDESGA 32, 1px 외곽선) `generate.py`와 같은 다듬기·`.meta`로 넣는다. `--preview 파일.png`는 넣지 않고 8배 미리보기만 만든다. 지금은 토스터·식빵·서빙 로봇·스프링클러 |

## C# 정적 점검

```sh
python3 tools/check_csharp.py            # 새 지적만. 없으면 0으로 끝난다
python3 tools/check_csharp.py --all      # 알려진 오탐까지
python3 tools/check_csharp.py --update   # 지금 지적을 모두 오탐으로 기록
```

이 환경에는 C# 컴파일러가 없어서 만든 어림 점검이다. 괄호 짝, Unity가 못 쓰는 문법(record·init·파일 범위 네임스페이스),
우리 타입을 쓰는데 using이 없는 곳, 인터페이스 멤버 누락, MonoBehaviour 이름과 파일 이름, asmdef JSON, 인자 개수 등을 본다.
통과해도 컴파일된다는 보장은 없다. 순수 C# 계층(Domain·Content·App)의 실제 컴파일과 테스트는 CI와 `localtest/run.sh`가 하고,
Presentation은 아래 `unitystub/`이 대역으로 컴파일해 본다. Editor와 실행 중 동작은 Unity에서 본다.

## Presentation 대역 컴파일(`unitystub/`)

```bash
tools/unitystub/check.sh    # 오류가 없으면 "Build succeeded" 한 줄
```

Presentation(UnityEngine을 쓰는 코드 23개 파일)을 진짜 C# 컴파일러로 컴파일한다. UnityEngine 자리에는 `UnityStub/UnityEngine.cs`를 넣는다:
이 코드가 쓰는 Unity 멤버만 손으로 적은 빈 껍데기다(본문은 형식만 맞추고 실행하지 않는다). CI의 "컴파일과 EditMode 테스트" 작업도 이것을 돌린다.

- 잡는 것: 없는 이름, 인자 개수·형식, 빠진 using, `static` 메서드에서 인스턴스 멤버 부르기(CS0120), 우리 코드끼리의 형식 어긋남. 정적 점검기가 못 잡던 것들이다.
- 못 잡는 것: 대역에 잘못 적은 Unity API(진짜에는 없는 멤버를 적으면 거짓 통과), 실행 중 동작(그림·소리·입력), Editor 폴더(UnityEditor 대역은 없다), 새 입력 시스템 쪽 `#if`(옛 입력 쪽만 컴파일한다).
- 대역에 없는 Unity 멤버를 새로 쓰면 CS0117·CS1061이 난다. **진짜 Unity API에 그 이름과 인자로 있는지 확인한 뒤** 대역에 더한다. 확인 없이 더하면 이 점검의 뜻이 없어진다.

## 로컬 테스트(`localtest/`)

작업 환경에 .NET SDK를 깔 수 있으면 푸시하지 않고 컴파일과 테스트를 돌린다.

```
apt-get update && apt-get install -y --no-install-recommends dotnet-sdk-8.0   # 한 번
tools/localtest/run.sh              # 순수 C# 계층 컴파일 + EditMode 테스트 전부(ArtAssetTests 빼고)
tools/localtest/run.sh GameFlow     # 이름에 GameFlow가 든 테스트만
tools/localtest/run.sh --sim 30     # 런 시뮬레이션, 전략마다 30판(10판에 30초쯤). 결과는 ci/out/sim.md
```

- nuget.org에 못 닿는 곳에서 돌리려고 패키지 원본을 빈 폴더로 준다. `.NET Standard 2.1` 참조는 Ubuntu의 SDK 패키지에 딸려 온다.
- NUnit을 못 받으므로 `NUnitShim.cs`가 테스트에서 쓰는 것만 흉내 낸다(`Assert`·`CollectionAssert`·`StringAssert`·`Is.InRange`, `[Test]`·`[TestCase]`·`[SetUp]`).
  새 테스트가 다른 NUnit 기능을 쓰면 여기서 컴파일 오류가 난다. 대역에 더하거나 CI에 맡긴다.
- 대역의 비교 규칙이 진짜 NUnit과 다를 수 있다. 여기서 통과해도 마지막 확인은 CI다.
- 만든 파일은 모두 `ci/out/` 아래에 생긴다(.gitignore).

측정 도구(`ci/TapedLoaded.Balance`)를 직접 부를 때: 인자 없이 부르면 부품 68종 × 장면 10개(4초쯤), `--builds [파일]`은 builds.txt의 총 셋 빌드만(3초쯤),
`--pairs [파일]`은 부품 짝 전부와 빌드(오래 걸린다), `--runs [판 수] [파일] [시작 선물 판 수]`는 런 시뮬레이션이다.
규칙 손잡이를 바꿔 재려면 환경변수 실험 스위치를 쓴다(`Tuning.cs`). 게임은 이 변수를 읽지 않는다. 쓴 스위치는 보고서 첫 줄에 찍힌다.

| 변수 | 뜻 |
|---|---|
| `TL_HARVEST_WINDOW=0` | R-81 조준 창(기본 3, 0이면 끔) |
| `TL_DIFFICULTY=overtime` | 런 시뮬레이션을 그 난이도(R-84, `BuiltInDifficulties`의 id)로 |
| `TL_DIFF=1.5,1.3,1.5,1.2,1.5` | 난이도 배수를 직접: 적 체력, 등장, 받는 피해, 적 속도, 적 탄 속도(빈 자리는 1) |
| `TL_GROW=0.1,0.04,0` | 스테이지마다 느는 비율: 적 탄 속도, 적 속도, 받는 피해(게임 기본은 모두 0) |
| `TL_STRATEGIES=탐욕,고르게` | 그 전략만 돌린다(둘이면 100판에 45초쯤) |
| `TL_ORDER=eager` | "탐욕+주문" 봇이 스테이지마다 고물상 주문(R-86)부터 한다(주문을 마구 써도 쉬워지지 않는지 볼 때) |
| `TL_GIFT_PARTS=fire_extinguisher,glue` | "부품: 하나 들고 시작하면" 표를 그 부품만 잰다(부품 하나에 400판이면 2분쯤. 전부는 한 시간 넘게 걸린다) |
| `TL_BOT=sidestep` | 움직이는 봇이 적 탄을 옆으로 피한다(기본은 탄에서 곧장 멀어진다). 탄으로 주는 위협을 잴 때는 **둘 다** 돌려 본다: 한쪽 봇에서만 나오는 효과는 봇 탓이다(balance-notes 9-1) |

새 지적은 하나씩 보고, 진짜 문제면 고치고, 오탐이 확실할 때만 `--update`한다. 지금까지 나온 오탐 유형:

- `[member?]`: Unity·.NET·NUnit 멤버(`AudioSource.panStereo`, `Mathf.Clamp`, `CollectionAssert.DoesNotContain` 등). 점검기는 우리 코드에 선언된 멤버만 안다.
- `[visibility]`: 다른 네임스페이스의 타입과 이름이 같은 멤버나 enum 값(`Sfx.Bag`, 속성 `Shop` 등).
- `[using]`: 필드 이름 `Type`(`CombatEvent.Type`)을 `System.Type`으로 착각.
- `[arity]`: 이름이 같은 다른 메서드(`AudioSource.Play()`와 `SfxPlayer.Play(…)`, NUnit `Is.InRange`).
- `[balance]`: 보간 문자열 구멍 안의 문자열(`$"{(a ? "x" : "y")}"`)을 잘못 읽음. 문법은 맞지만 지역 변수로 먼저 빼 두면 점검기도 통과한다.

오탐 목록(`csharp/baseline.txt`)은 줄 번호를 뺀 모양이라, 같은 파일에서 같은 모양의 진짜 문제가 새로 생기면 가려질 수 있다.

## Mermaid 검사

```sh
python3 tools/check_mermaid.py                 # 블록마다 그려 보고 실패한 것만
python3 tools/check_mermaid.py --png 04-design 4   # 04-design.md의 다섯 번째 블록을 tools/out/에 PNG로
```

Mermaid CLI(`mmdc`)가 있어야 한다. PATH, `~/.npm-global/bin`, 환경 변수 `MMDC` 순서로 찾고, 없으면 `npm i -g @mermaid-js/mermaid-cli`.

## 효과음(sfx)

게임의 효과음은 에셋이 아니라 `Assets/Scripts/Presentation/Audio/`의 코드가 시작할 때 만든다.
`sfx/synth.py`는 `SoundSynth.cs`와 같은 계산, `sfx/recipes.py`는 `SoundBank.cs`와 같은 레시피와 크기 표다.

```sh
python3 tools/sfx/preview.py            # 전부: 소리별 wav, 전체_미리듣기(+순서표), 전투_6초_예시, 스펙트로그램, 크기 표
python3 tools/sfx/preview.py shot hit   # 몇 개만
python3 tools/sfx/verify_cs.py          # SoundBank.cs ↔ recipes.py 대조. 같으면 0으로 끝난다
```

소리 하나를 고치는 순서:

1. `sfx/recipes.py`에서 레시피를 고친다.
2. `preview.py 이름`으로 들어 보고 스펙트로그램을 본다. 크기 표의 "제안 크기"가 귀 기준 목표(`TARGET_LOUDNESS`)에 맞춘 값이다.
3. 같은 숫자를 `SoundBank.cs`의 레시피와 `Add(…)` 줄에 옮기고, `recipes.SETTINGS`도 맞춘다.
4. `verify_cs.py`로 두 쪽이 표본 하나까지 같은지 확인한다.

`SoundSynth.cs`의 계산 자체를 바꾸면 `sfx/synth.py`도 똑같이 바꾼다. 필요한 것: numpy, scipy. matplotlib(스펙트로그램)과 ffmpeg(mp3)는 있으면 쓴다.

## 그림(art)

`art/recipes.py`에 그림 목록(id·크기·대상 설명), 물건 여러 개를 한 장에 그리는 시트 목록(`SHEETS`), 그림마다 쓸 스타일, 공통 팔레트(ENDESGA 32)를, `art/generate.py`에 제공자 호출과 다듬기를 둔다.
id는 게임이 찾는 이름이다: `player`, `gun`, `floor`, 적은 `EnemyDefinition.Id`. 모습이 여럿인 것은 `<id>-<번호>`(잡동사니 `junk-1`~`junk-9`)로 넣는다. 필요한 것: Pillow(`pip install pillow`).

```sh
python3 tools/art/generate.py                                  # 전부: 값과 잔액만(청구 없음)
python3 tools/art/generate.py drone gun --count 2 --yes        # 후보 2장씩 뽑기(Retro Diffusion)
python3 tools/art/generate.py drone --style rd_pro__topdown    # 스타일을 바꿔 값 보기
python3 tools/art/generate.py player --count 2 --reference Assets/Art/Resources/Art/player.png --yes   # 지금 그림을 참고로 같은 모습 지키기
python3 tools/art/generate.py --outpaint robot_dog=1 --expand right=24 --yes   # 잘린 쪽 넓히기($0.12)
python3 tools/art/generate.py --pick drone=2 gun=0             # 고른 후보를 게임에 넣기
python3 tools/art/generate.py junk --yes                       # 시트 한 장 뽑기(rd_pro__inventory_items, $0.18)
python3 tools/art/generate.py --cut junk=4                     # 시트를 물건마다 잘라 junk_4-1.png … 와 모아 보기
python3 tools/art/generate.py --pick junk=4-1,4-2,4-3          # 고른 물건을 junk-1, junk-2 …로 넣기(예전 것은 지운다)
python3 tools/art/generate.py --metas                          # 넣은 그림의 .meta를 다시 쓰기(머지 충돌 표시가 남았을 때, guid는 지킨다)
python3 tools/art/generate.py --provider pixellab drone --yes  # PixelLab
```

- 키는 환경변수 `RETRO_DIFFUSION_API_KEY`, `PIXELLAB_API_KEY`.
- 키가 없고 셸 네트워크가 `api.retrodiffusion.ai`·S3를 막는 환경(2026-12 Claude 작업 환경)에서는 Retro Diffusion MCP 커넥터로 뽑았다. 커넥터는 그림을 S3 주소로만 돌려주므로, 사용자의 Chrome(Claude in Chrome)에서 그 주소를 열고 캔버스로 픽셀을 읽어 받아 왔다. 받은 후보를 `tools/art/out/retrodiffusion/<id>_<번호>.png`에 두면 `--pick`은 그대로 쓴다. 자바스크립트 결과는 1000자 안팎에서 잘리므로, 7차에는 그림을 페이지에 1점 = 10px로 크게 그리고(반투명은 128에서 끊고 투명은 마젠타 #ff00ff) 확대 스크린숏(`zoom`, 무손실 PNG로 작업 환경에 남는다)에서 점 가운데 색을 읽었다. 점마다 3×3 표본이 같은지, 브라우저에서 잰 불투명 점 수·색 합이 같은지로 확인했다.
- 흐름: 뽑은 후보는 `tools/art/out/<제공자>/<id>_<번호>.png`와 8배 확대판으로 쌓이고(git에 안 올린다), 번호는 이어서 붙는다. 어떻게 뽑았는지는 같은 폴더의 `<id>.json`에 남는다. 눈으로 보고 `--pick`으로 고른 것만 `Assets/Art/Resources/Art/<id>.png`가 된다.
- Retro Diffusion은 `check_cost`로 값을 본다. **API는 미리 넣은 달러 잔액만 쓴다.** 웹사이트의 무료 크레딧(`credits`)은 API에서 못 쓰고, 잔액이 0이면 `would_use: blocked`, 실제 요청은 `insufficient_balance`로 실패한다(청구 없음). 실패한 요청(예: 시간 초과 504)은 청구가 취소되고, 도구는 나머지 그림을 이어서 뽑는다.
- 스타일: 작은 그림은 `rd_pro__simple`(장당 $0.18)이 가장 깔끔했다. 큰 그림은 몸을 화면 밖으로 자르기도 해서, 그럴 때는 `--outpaint`로 잘린 쪽을 넓힌다. 흰 바탕에 얹어 보내고, 돌아오면 가장자리에서 이어진 흰색과 몸 안에 갇힌 흰 덩어리(7칸 이상)를 지운 뒤 팔레트 색으로 맞춘다. `rd_pro__topdown`은 여백을 많이 남기고 때로 방 한 칸을 통째로 그린다. 바닥은 `rd_tile__single_tile`(장당 $0.06, 이음매 없음)이고 밝은 회색으로 뽑아 게임이 방 색을 곱한다. 총도 밝은 회색으로 뽑아 총 색을 곱한다.
- PixelLab은 `create-image-pixen`을 쓴다. 미리 값을 묻는 API가 없어서 잔액만 보여 준다. 재 보니 체험판에서 그림 한 장에 생성 1회였다.
- 게임에 넣는 판은 반투명을 끊고 투명 바깥을 잘라 정사각형으로 맞춘 것이다(타일은 그대로). `.meta`는 점 필터·압축 없음·2의 거듭제곱 맞추기 없음(`nPOTScale: 0`)으로 쓰고(타일은 FullRect·Repeat), 이미 있으면 guid를 지킨다. `.meta`가 머지 충돌 등으로 깨지면 Unity가 말없이 기본 설정으로 들여 그림이 뭉개진다. `ArtAssetTests`가 이를 잡는다.
- `.meta`는 Unity(6000.5)가 다시 쓰는 모양 그대로 쓴다. 예전에는 필요한 줄만 썼더니 Unity가 열면서 제 모양으로 고쳐 썼고, 그 사이 도구가 같은 파일을 고치자 머지 충돌 표시가 두 번 커밋됐다. Unity를 올리면 모양이 바뀔 수 있으니, Unity가 고쳐 쓴 `.meta`로 `META_TEMPLATE`를 맞춘다.
- 참고 그림(`--reference`): Retro Diffusion Pro는 참고 그림을 9장까지 받아 같은 모습을 지킨다. 작은 그림은 점 그대로 128px 이상으로 키우고 흰 바탕에 얹어 보낸다. 값은 그대로였다.
- 부품 카드 아이콘: `part-<부품 id>`(`recipes.PART_ICONS`, 대상 설명 끝에 `ICON_SUFFIX`가 붙는다), `rd_lite__simple` 32px, 장당 $0.05. `--pick`은 다듬은 뒤 다시 32px 판 가운데에 둔다(UI가 1배·2배 정수 배로 그린다). 2026-12에는 키도 Chrome도 없어서 MCP 커넥터로 뽑고, 결과 주소를 `fix_pixel_art`(engine neural, width·height 32, $0.005)에 넘겨 base64 PNG를 받았다(standard 엔진은 격자를 잘못 잡아 10px로 줄였다). 이렇게 받으면 투명 바탕이 흰색으로 채워져 오므로 `remove_white` → `snap_to_palette`를 거쳐 후보 자리(`tools/art/out/retrodiffusion/part-<id>_<번호>.png`)에 두고 `--pick`했다. base64를 손으로 옮기다 몇 번 깨졌는데, 저장할 때 PNG로 열어 보면 바로 잡힌다.
- 시트: `rd_pro__inventory_items`는 256×256만 되고, 물건을 격자에 맞춰 크기가 제각각으로 그린다(잡동사니는 26~36px). `--cut`은 8방향으로 이어진 덩어리마다 자르고 2px 안에 붙은 덩어리는 하나로 합친다. `--pick`은 시트 물건만 칸 크기(`SHEETS`, 잡동사니 16px)에 맞게 줄인다: 면적 평균 → 팔레트 색 → 안쪽 외곽선. 칸마다 가장 많은 색을 고르는 정수 배 줄이기는 외곽선과 가는 선을 잃었다. 시트를 뽑으면 물건 자리표(`downloadable_data`)도 `<id>.json`에 남는다.

## 테스트 개수 세기

README와 `docs/ooad/05-roadmap.md`에 적어 둔 테스트 개수는 `[Test]`와 `[TestCase]`를 더한 수다.

```sh
grep -ho '\[Test\]\|\[TestCase' Assets/Tests/EditMode/*.cs | wc -l
```

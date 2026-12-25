# 그림 방향 재검토 (2026-12-25, 8차 후보)

7차(모에풍, 05-roadmap) 뒤에도 사용자가 "그림이 굉장히 별로"라고 해서 화풍을 다시 잡아 본 기록이다. **게임에 들어 있는 그림(`Assets/Art`)은 아직 하나도 바꾸지 않았다.** 후보 그림과 뽑는 법, 손보는 법만 올려 두었다. 다음에 이 일을 잇는 세션은 이 문서부터 읽는다.

## 1. 한눈에

| 대상 | 방향 | 상태 |
|---|---|---|
| 잡몹(가전제품) | **일본 문구 마스코트풍**: 각진 몸, 파스텔 단색, 음영 한 단계, 낮고 넓게 벌어진 점 눈, ω 입, 볼터치 | 사용자가 "그나마 낫다"고 고름. 후보 4장 |
| 보스·정예 | **의인화 소녀**: 그 기계를 옷과 모자로 입은 2~2.5등신 소녀 | 사용자가 "귀여운데", "죄다 기계면 칙칙하다"며 동의. 보스 3장 + 작은 것 3장 |
| 주인공 | 두 안 중 **미정** | A 지금 디자인을 깔끔하게, B 테이프·고물 소재를 입힌 새 안 |

후보는 [`docs/art-candidates/2026-12-25/`](art-candidates/2026-12-25)에 있다. 지금 그림과 나란히 놓은 것:

- [`sheet-mascots.png`](art-candidates/2026-12-25/sheet-mascots.png): 토스터·전자레인지·다리미·세탁기(각각 왼쪽이 지금, 오른쪽이 후보)
- [`sheet-bosses.png`](art-candidates/2026-12-25/sheet-bosses.png): 윗줄 지금 보스 셋, 아랫줄 의인화 보스 셋 + 크기 비교용 주인공 B·마스코트 둘
- [`sheet-girls-player.png`](art-candidates/2026-12-25/sheet-girls-player.png): 윗줄 토스터·미니 청소봇·드론(각각 왼쪽이 지금, 오른쪽이 작은 의인화 소녀), 아랫줄 주인공 지금·A·B

뽑을 때 쓴 프롬프트 12개는 [`prompts.md`](art-candidates/2026-12-25/prompts.md)에 그대로 있다.

## 2. 왜 다시 보나

지금 화면에서 걸리는 것(레포의 그림을 확대해 보고 정리):

- **화풍이 셋 섞여 있다.** AI로 뽑은 적, `placeholders.py`가 코드로 그린 임시 적(토스터·식빵·서빙 로봇·스프링클러·전자레인지·무선 충전기·다리미·세탁기), 기계에 모에 얼굴을 붙인 큰 보스(7e92fe4).
- **주인공이 작다.** 37px 캔버스(몸 34×36)에 양갈래·고글·공구가 다 들어가 얼굴이 작게 나온다.
- 이번에 처음 다시 뽑은 토스터(`raw/mascot-toaster.png`)는 사용자가 **"일본 아니메 귀여움이 아니라 양키 감성, AI 느낌"**이라고 했다. 내가 본 까닭: 진한 원색에 여러 단계 음영(덩어리감), 가운데 몰린 화난 얼굴, 프롬프트의 "angry", "grumpy", "storybook".

## 3. 정한 화풍

### 3.1 잡몹: 문구 마스코트
- 모양은 그 물건 그대로 **각지고 단순하게**. 둥근 덩어리로 만들면 동물처럼 읽힌다(`mascot-toaster.png`가 그 실패 예: 둥근 원본을 손으로 다시 칠한 것이라 귀 달린 동물 같다. 각지게 다시 뽑아야 한다).
- 색은 종류마다 **파스텔 한 색**(전자레인지 버터색, 다리미 살구색, 세탁기 하늘색, 토스터 민트). 수십 마리가 몰려올 때 색으로 종류를 가른다.
- 음영 한 단계, 그라데이션·질감 없음, 외곽선은 검정이 아니라 몸 색의 어두운 톤.
- 얼굴은 **전부 같은 틀**을 손으로 찍는다(5절). 생성본 얼굴은 그림마다 달라서 가족처럼 안 보인다.

### 3.2 보스·정예: 의인화 소녀
- 그 기계를 **모자·옷·소품**으로 입은 소녀. 경비견 = 처진 귀 + 경비 모자 + 주황 갑옷 재킷 + 꼬리, 로봇청소기 = 고양이 귀 센서와 경고등이 달린 원반 모자 + 메이드복 + 빗자루, 3D 프린터 = 필라멘트 실패 모양 머리 + 보안경 + 층층이 치마 + 노즐.
- 보스는 2.5등신에 96px, 작은 것은 2등신에 48px. 같은 문장 틀이라 화풍이 맞는다.
- 사람은 보스·정예와 주인공뿐이라 잡몹 크기·판정은 그대로 둘 수 있다.

### 3.3 주인공 (미정)
- **A `player-a.png`**: 지금 설정(분홍 양갈래, 쥐귀, 고글, 주황 앞치마) 그대로 깔끔하게. 분홍 눈이 살결에 묻혀서 어두운 눈으로 바꿨다.
- **B `player-b.png`**: 하늘색 양갈래를 은색 테이프로 묶고, 소매에 경고 줄무늬가 있는 노란 작업 점퍼, 허리에 테이프 한 롤. 쥐귀와 고글은 유지. 게임 소재(테이프·고물)가 드러나고 어두운 바닥에서 눈에 띈다.
- 내 의견은 B. 분홍 머리에 노란 점퍼를 입히는 절충도 가능하다고 말해 두었다. 사용자 답은 아직 없다.

## 4. 뽑는 법

이번 후보는 채팅의 Retro Diffusion 커넥터로 뽑았다. `tools/art/generate.py`로 뽑아도 같은 설정이면 된다.

- 스타일 `rd_lite__default`, `remove_bg: true`, 한 번에 한 장, **팔레트 없이**(ENDESGA 32에 맞추면 파스텔이 죽는지는 확인하지 않았다 — 게임에 넣기 전에 볼 것).
- 값은 장당 $0.05(크기와 무관). 뽑기 전에 장수와 값을 사용자에게 말한다.
- 프롬프트에 "pixel art"는 쓰지 않는다. 바탕은 몸 색과 대비되는 밝은 단색으로 적는다.

| 대상 | 캔버스 | 나온 몸 크기(잰 값) |
|---|---|---|
| 잡몹 마스코트 | 36×36 (세탁기는 48×48) | 전자레인지 30×25, 다리미 31×30, 세탁기 34×40 |
| 작은 의인화 소녀 | 48×48 | 폭 33~38, 키 42~44 |
| 보스 의인화 소녀 | 96×96 | 폭 62~68, 키 85~87 |
| 주인공 | 48×48 | A 40×44, B 36×46 |

견줄 지금 그림: 주인공 34×36, 잡몹 18~45px(식빵 18, 미니 청소봇 20, 드론 22, 전자레인지 30×25, 다리미 31×25, 세탁기 42×45), 보스 83~92 × 85~94.

### 4.1 마스코트 틀
`[ ]`만 바꾼다. 실제로 쓴 문장은 `prompts.md`의 mascot-microwave·iron·washer.
```
A tiny [물건] mascot enemy sprite for a cute top-down 2D game, [front view | side view facing left], drawn like a
very simple Japanese stationery mascot character. [모양: 각진 몸, 색, 눈에 띄는 부분 두셋, two tiny stubby feet]. Its
face is on [얼굴 자리]: two small solid dot eyes set low and very wide apart, a tiny w-shaped mouth between them, and
soft pink oval blush marks under the eyes. No eyebrows, calm blank [sleepy | dizzy] expression. Flat pastel colors
with only one shade step, no gradients, no texture, one small white shine on the top corner, a soft outline in a
darker tone of the body color, minimal detail. The mascot fills the canvas and rests on the bottom edge, never
cropped. On a plain light [pink | blue] background, no ground, no shadow.
```

### 4.2 의인화 소녀 틀
실제로 쓴 문장은 `prompts.md`의 girl-\*·boss-\*.
```
[Super-deformed chibi | Chibi] moe anime girl [enemy | boss] sprite for a cute top-down 2D survivor game, seen from
the front. She is a human girl with a human face and pale peach skin, [a 성격 household-appliance spirit dressed as |
the 성격 boss spirit of] [기계]. [등신 문장] She wears [모자와 옷]. [머리]. Huge round sparkling [색] anime eyes that
fill a third of the face, set low and wide apart, each with one big white highlight; no nose at all; [입]; round pink
blush spots. [자세와 소품 하나]. Flat pastel colors with only one shade step, soft dark-brown colored outlines, no
gradients, minimal detail, classic Japanese moe mascot look. The character fills the canvas from [맨 위] to [맨 아래],
centered, never cropped. On a plain light [색] background, no ground, no floor, no shadow under feet.
```
- 2등신(작은 것, 48px): `Only 2 heads tall: a huge round head that takes up half of her total height, on a tiny short stubby body with short arms and very short legs.`
- 2.5등신(보스, 96px): `About 2.5 heads tall: a very big round head on a small short body with short arms and short legs.`

### 4.3 주인공
4.2와 같되 사람임을 못 박는다: `… not an animal: a kemonomimi girl who simply has two small round mouse ears on top of her head, light gray outside and pink inside.` 끝은 `the tops of her ears almost touch the top edge and her boots almost touch the bottom edge`. 실제 문장은 `prompts.md`의 player-a·player-b. A는 화풍 문장이 옛것이라, 다시 뽑는다면 B의 "Flat pastel colors with only one shade step …"로 바꾼다.

### 4.4 프롬프트에서 배운 것
- "mouse girl", "mascot", "fur"를 사람에게 쓰면 옷 없는 동물이 나온다 → "a human girl … not an animal: a kemonomimi girl".
- "three-quarter view"는 작은 캔버스에서 얼굴이 쏠린다 → 정면.
- 손 소품은 하나만. 작은 소품은 아예 안 나올 수 있다.
- "storybook", "grumpy", "angry"는 서양 만화 쪽으로 끈다. "flat pastel colors with only one shade step, no gradients"가 AI 느낌을 가장 많이 줄였다.
- 128px 이상은 몸이 길어지고 일러스트처럼 된다. 96px까지는 2.5등신이 유지됐다.
- `recipes.py` 머리말에 적힌 대로 "fang" 같은 날카로운 낱말은 검열에 걸린다(이번에는 걸린 적 없다).

## 5. 손보는 법 (돈이 안 든다)

`python3 tools/art/touchup.py`가 `raw/`의 생성본을 읽어 손본 그림을 쓴다. 지금 후보는 모두 이걸로 다시 만들 수 있다(민트 토스터만 손으로 다시 칠한 것이라 예외).

1. **외곽선**: 검은 선을 `3a2420`으로. 모든 그림에.
2. **마스코트 얼굴**: 옛 얼굴을 지우고 같은 틀을 찍는다. 점 눈 2×3 둘(흰 점 하나), 그 사이 아래에 5픽셀짜리 ω 입, 눈 바깥 아래에 3픽셀 볼터치. 어두운 면(전자레인지 창)에는 밝은 색으로 찍는다.
3. **소녀 눈**: 눈 색이 살결에 묻힐 때만. 속눈썹 줄 + 어두운 눈 + 흰 점 하나 + 맨 아래 눈 색 한 줄.

새 그림은 먼저 8배쯤 확대해서 보고, 좌표를 `touchup.py`의 `RECIPES`에 한 줄 더한다.

## 6. 게임에 넣을 때 걸리는 것
- **크기와 판정**: 1유닛 = 32px. 마스코트 후보는 지금 그림과 크기가 거의 같다(4절 표). 의인화 보스는 키는 지금과 비슷한데(85~87) 폭이 62~68로 지금(83~92)보다 좁아서 판정 원과 어긋나는지 본다. 작은 의인화 소녀(키 42~44)를 잡몹으로 쓰면 미니 청소봇(20)·드론(22)의 두 배가 된다.
- **팔레트**: `generate.py`는 주인공(`no_palette`) 말고는 ENDESGA 32를 주고 뽑는다. 후보는 팔레트 없이 뽑은 색이다.
- **애니메이션**: 후보는 모두 서 있는 한 장이다. 주인공 걷기 8프레임(`playerwalk-1~8`)을 새 주인공으로 다시 만들어야 한다. RatRpg 레포에서는 기본 한 장만 뽑고 숨쉬기·걷기·표정을 코드로 파생했다(그 레포 `tools/heroes_tea.py`).
- **위협감**: 셋 다 귀엽기만 하다. 보스전 긴장은 패턴과 연출로.
- **`.meta`**: 그림을 `Assets/Art/Resources/Art`에 넣을 때는 `generate.py --metas`의 규칙을 따른다(05-roadmap 4차의 충돌 사고).
- **목록**: `tools/art/recipes.py`의 설명은 아직 옛 화풍이다. 방향이 확정되면 4절의 문장으로 바꾼다.

## 7. 남은 일
1. **사용자에게 확인**: 주인공 A/B(또는 절충), 잡몹을 전부 마스코트로 갈지, 정예도 의인화로 할지, 작은 의인화 소녀 셋의 쓰임(정예? 안 씀?).
2. 토스터를 각지게 다시 뽑기(4.1 틀). 나머지 잡몹(식빵·미니 청소봇·드론·먼지 뭉치·서빙 로봇·경비 로봇·쇠공 로봇·스프링클러·무선 충전기)도 같은 틀로.
3. 방 네 곳 바닥 색 위에 놓고 읽힘 확인(팔레트 적용 여부 포함).
4. 주인공 걷기와 보스 움직임.
5. 확정되면 `recipes.py`, README 첫머리의 그림 설명, 05-roadmap "남은 것" 5번을 고친다.

## 8. 쓴 돈
이 재검토에 12장 $0.60(장당 $0.05, API 기록으로 확인). 주인공 A와 둥근 토스터 $0.10, 작은 의인화 셋과 주인공 B $0.20(내가 사용자의 "두 번째"를 잘못 알아듣고 뽑은 것인데 사용자가 마음에 들어 했다), 마스코트 셋 $0.15, 보스 셋 $0.15. 잔액은 다른 세션도 쓰니 뽑기 전에 다시 본다.

"""그림 목록. 이름은 게임 안 id(적은 EnemyDefinition.Id)와 같아야 ArtLibrary가 찾는다.

크기 기준(플레이테스트 6차부터): 1유닛 = 32px. 게임은 그림을 늘이거나 줄이지 않고 이 밀도 그대로 그린다
(CombatRenderer.WorldPixelsPerUnit). 그래서 모든 그림의 도트 크기가 같다. 예전에는 그림마다 1유닛에 16~32px로 달라
굵은 도트와 가는 도트가 한 화면에 섞였다. 뽑는 크기는 "몸 지름 × 1.25 × 32px"이고, 투명 여백을 자르면
칠해진 부분이 대개 판정 지름과 비슷해진다.
"""

# 대상 설명(prompt)에는 무엇을 그릴지만 쓴다. 화풍은 스타일이, 색은 팔레트가 정한다.
# 6차: 주인공을 망가풍 치비로 바꾸면서 적도 같은 화풍(rd_pro__default, "cute ... in anime manga style")으로 다시 뽑았다.
# 7차("더 일본 덕후스럽게"): 주인공을 쥐귀 메카닉 소녀로 바꾸고, 적을 모에풍(반짝이는 큰 눈, 볼터치)으로 다시 뽑았다.
# 먼지 뭉치는 후보 둘 다 해골처럼 보여 6차 그림을 두었다. 보스 셋은 잔액이 모자라 6차 그림 그대로다(아래 설명은 7차용).
# "fang"처럼 날카로운 낱말을 넣으면 검열(content_rejected)에 걸렸다. 흰 바탕을 대고 remove_bg를 켠다.
ASSETS = [
    # id, 설명(사람용), 크기, 대상 설명
    # "tinkerer"·"tool belt"를 넣으면 옆에 작업대를 같이 그렸다.
    # 24px(다듬으면 22px)는 픽셀이 적다고 해서 32px로 다시 뽑았다. 그때 22px 그림을 --reference로 줘서 같은 생쥐로 그리게 했다.
    # 6차: "못생겼다, 망가 스타일로 귀엽게"라서 2등신 치비로 다시 뽑았다(rd_pro__default). 회청색 털은 어두운 바닥에 묻혀서 크림색으로.
    # 넣은 그림은 손에 든 스패너를 지우고(왼쪽 반을 거울로 옮김) 초록 입을 갈색으로 칠한 것이다.
    # 7차: 크림금발 쥐귀 소녀(RD Pro) → "카와이이한 일본 소녀로, 저런 피부색 말고" → 검은 양갈래 소녀(RD Lite) →
    # "못생겼어. 라비리비 등장인물처럼 귀엽귀엽게"라서 분홍 양갈래·흰 살결·큰 분홍 눈의 소녀로 다시 뽑았다.
    # 32px로는 얼굴이 안 살아 48px 캔버스로 뽑고(다듬으면 36px, 게임에서 1.1칸), 팔레트를 걸지 않는다(no_palette).
    # 특정 게임·캐릭터 이름은 넣지 않았고(검열·저작권), 쥐귀로 우리 캐릭터를 지킨다. 바탕은 흰 옷과 안 섞이게 초록.
    # 걷기: 이 그림의 48px 원본(out/retrodiffusion/player_9.png)을 input_image로 rd_advanced_animation__walking,
    # frames_duration 8, return_spritesheet(4×2 시트) → playerwalk-1~8. 서 있는 그림과 같은 상자(5,5,42,42)로 자른다.
    # 숨쉬기(rd_advanced_animation__idle)는 눈을 감아 버려 안 넣었다.
    ("player", "주인공(땜장이 소녀)", 48,
     "super cute chibi anime girl mechanic in a cheerful 2D platformer game style, very round big head, huge glossy "
     "pink eyes with big white sparkle highlights, very pale milky white skin, rosy blush, small open happy smile, fluffy "
     "bright pastel pink hair in two bouncy twin tails with a little ahoge, small round mouse ears on her head, white and "
     "pink frilly dress with a little orange tool apron, goggles resting on her hair, short legs and round little boots, "
     "happy pose, the whole body visible from head to feet with a small margin, front view, on a plain bright green "
     "background"),
    ("mini_cleaner", "미니 청소봇", 26,
     "small cute round robot vacuum cleaner enemy in kawaii anime style, pastel blue-grey plastic shell, a small face "
     "screen with big shiny grumpy eyes and pink blush marks, two little ear-shaped bumps on top, tiny spinning side "
     "brushes, front three-quarter view, full body, on a plain white background"),
    # 20px로 뽑으면 14px밖에 안 돼서(판정 지름 16px보다 작다) "filling the whole frame"을 넣어 26px로 다시 뽑았다(다듬으면 20px).
    # 바탕 지우기가 흰 바탕을 못 지워서 generate.remove_white로 지웠다.
    ("drone", "드론", 26,
     "small kawaii green quadcopter drone enemy in moe anime style filling the whole frame, four little propellers, one "
     "huge round sparkling eye with star highlights and long eyelashes, pink blush, hovering, front view, full body, "
     "on a plain white background"),
    ("security_bot", "경비 로봇", 36,
     "kawaii boxy orange security robot enemy in moe anime style, a visor screen showing big sparkling determined anime "
     "eyes, pink blush marks, a little police cap, stubby little legs, holding a small toy-like blaster pistol, front "
     "view, full body, on a plain white background"),
    ("ball_bot", "쇠공 로봇", 44,
     "cute purple-grey steel ball robot enemy in kawaii anime style, curled up into a round armored ball, one big "
     "sparkling cyan anime eye with a star highlight peeking out, pink blush mark, riveted metal plates, front view, "
     "full body, on a plain white background"),
    ("dust_bunny", "먼지 뭉치", 24,
     "cute fluffy grey-beige dust bunny enemy in anime manga style, a round ball of dust and lint with stray fluffy wisps, "
     "tiny angry black eyes, front view, full body"),
    # 새 적 넷(R-43~45). 지금 들어 있는 그림은 tools/art/placeholders.py가 코드로 그린 임시판이다(돈이 안 든다).
    # AI로 바꿀 때는 아래 설명으로 뽑아 --pick한다. 서빙 로봇의 쟁반은 보는 쪽(오른쪽)에 세워 들어야 방패로 읽힌다.
    ("toaster", "토스터(부서지면 식빵 둘)", 34,
     "cute angry red toaster robot enemy in anime manga style, two slices of bread poking out of the top slots, "
     "chrome lever on the side, big angry eyes on the front, tiny stubby feet, front view, full body"),
    ("toast", "식빵(토스터 조각)", 20,
     "cute angry slice of toast bread enemy in anime manga style filling the whole frame, golden brown crust, "
     "tiny angry black eyes, front view, full body"),
    ("serving_bot", "서빙 로봇(쟁반 방패)", 40,
     "cute silver restaurant serving robot enemy in anime manga style, round dome head with a glowing cyan visor, "
     "holding a big round metal tray upright on its right side like a shield, small wheels, front view, full body"),
    ("sprinkler", "스프링클러(숨었다 솟음)", 30,
     "cute angry pop-up lawn sprinkler robot enemy in anime manga style rising out of a hole in the floor, blue "
     "nozzle head with angry eyes, metal riser pipe, water droplets spraying out, front view, full body"),
    # 둘째 묶음(R-46~48). 이것도 지금은 placeholders.py의 임시판이다.
    ("microwave", "전자레인지(코앞에서 터짐)", 32,
     "cute angry cream-colored microwave oven robot enemy in anime manga style, glowing orange light behind the dark "
     "door window with angry eyes inside, control panel with buttons on the right, tiny feet, front view, full body"),
    ("wireless_charger", "무선 충전기(둘레를 고침)", 32,
     "cute round flat wireless charging pad robot enemy in anime manga style, dark navy disc with a glowing green ring "
     "and a green lightning bolt in the middle, small eyes, short cable tail, front three-quarter view, full body"),
    ("iron", "다리미(뜨거운 자국)", 34,
     "cute angry red clothes iron robot enemy in anime manga style, silver soleplate pointing right, black handle on "
     "top, puffs of white steam, angry eyes on its side, side view, full body"),
    ("washer", "세탁기(나선 탄)", 48,
     "cute angry white front-loading washing machine robot enemy in anime manga style, round glass door with swirling "
     "blue water and angry eyes inside, control panel with a dial on top, short feet, front view, full body"),
    # 104px로 뽑으면 개를 작게(45px) 그리고 흰 판 위에 얹었다. "filling the whole frame"을 넣자 꽉 차게 그렸다.
    # 바탕 지우기가 흰 판을 못 지워서 generate.remove_white로 지웠다.
    ("robot_dog", "보스: 로봇 경비견", 104,
     "a big orange robot guard dog boss in kawaii moe anime style filling the whole frame, chibi proportions with a big "
     "round head, floppy metal ears, huge sparkling angry anime eyes with star highlights, pink blush marks, a cute "
     "pouting mouth, metal armor plates, a spiked collar with a bell, standing on four legs, front three-quarter view, "
     "full body, large and centered, on a plain white background"),
    ("robot_vacuum", "보스: 로봇청소기", 96,
     "huge round robot vacuum cleaner boss in cute anime manga style, silver metal body, a big angry cartoon face with "
     "glowing red eyes on the front, red warning lights, two spinning side brushes, front three-quarter view, full body, "
     "centered"),
    ("printer_3d", "보스: 3D 프린터", 100,
     "big purple 3D printer machine boss in cute anime manga style, boxy frame with a nozzle print head, a glowing red eye "
     "light and an angry cartoon expression on its front panel, front view, full body, centered"),
    ("gun", "총(색은 게임이 총마다 곱한다)", 16,
     "small scrap pistol made of junk wrapped in tape, light grey and white, side view, pointing right"),
    # 바닥 얼룩. 게임은 그림의 색은 버리고 모양(흰 실루엣)만 검게 아주 옅게(알파 0.1) 드문드문 깐다(CombatRenderer.ScatterDecals).
    # 처음에는 제 색 그대로 넓이 1유닛²당 0.07개를 깔았더니 얼룩이 적처럼, 나사가 잡동사니처럼 보여 화면이 지저분했다(6차).
    # 그래서 "흩어진 나사"(decal-2)는 지웠다. 주울 것과 헷갈리는 바닥 장식은 넣지 않는다. 스타일은 rd_tile__tile_object.
    # 기름 얼룩은 바탕 지우기가 남긴 흰 테두리와 밝은 점을 지웠다.
    ("decal-1", "바닥 얼룩(모양만 쓴다)", 32,
     "a dark oil stain puddle on the floor, irregular splat shape, seen from directly above"),
]

# 이어 붙이는 타일. 밝은 회색으로 뽑고 방마다 색을 곱한다. 한 장이 2유닛(64px)이다.
# rd_tile__single_tile은 팔레트를 주면 2~3색만 썼다. 곱하는 색이 명암을 맡으니 오히려 깔끔하다.
TILES = [
    ("floor", "바닥 타일", 64,
     "light grey square ceramic kitchen floor tiles with thin grout lines, subtle scuffs and tiny chips, flat even "
     "lighting, seen from directly above"),
    ("wall", "벽 타일(방 벽 색을 곱한다)", 64, "light grey painted brick wall texture with a few cracks, flat even lighting"),
]

# 한 장에 물건 여러 개를 그리는 시트. 잘라서 <id>-1, <id>-2 …로 넣고, 게임은 주울 것마다 하나를 고른다.
# 잘린 물건은 한 변이 칸 크기(px)인 정사각형 가운데에 둔다. 모두 같은 칸이라 화면에서 픽셀 크기가 같다.
# 12px "나사 더미" 한 장은 무엇인지 안 읽혔다(플레이테스트 4차). 한눈에 아는 물건 하나씩이 작아도 읽힌다.
SHEETS = [
    # id, 설명(사람용), 시트 크기, 칸 크기, 대상 설명
    ("junk", "잡동사니(줍는 것) 여러 가지", 256, 16,
     "small scrap junk pickups dropped by broken household robots: a steel hex nut, a silver screw, "
     "a brass gear cog, a coiled copper spring, a AA battery with a copper top, a green circuit chip, "
     "a roll of grey duct tape, a bent nail, a metal washer, a red bottle cap. "
     "Each item small and simple with a bold dark outline"),
]

# 제공자별 설정. 값은 generate.py로 먼저 본다(--yes 없으면 청구 없음).
RETRO_DIFFUSION = {
    "endpoint": "https://api.retrodiffusion.ai/v2/inferences",
    "edit_endpoint": "https://api.retrodiffusion.ai/v2/edit",
    # rd_pro: 장당 $0.18, 12~256px. 싸게 볼 때는 rd_lite__topdown(장당 $0.05).
    # rd_pro__simple이 색 6~20개의 깔끔한 덩어리를 그렸다. rd_pro__topdown은 여백을 많이 남겨서 프린터에만 썼다.
    # 6차부터 캐릭터는 rd_pro__default(주인공과 같은 화풍). 예전 적·보스는 rd_pro__simple·rd_pro__topdown이었다.
    "style": "rd_pro__default",
    "styles": {"decal-1": "rd_tile__tile_object"},
    "no_palette": ("player",),
    "tile_style": "rd_tile__single_tile",
    # 256×256만 되고 장당 $0.18. 물건마다 크기가 제각각으로 나온다.
    "sheet_style": "rd_pro__inventory_items",
}

PIXELLAB = {
    "endpoint": "https://api.pixellab.ai/v2/create-image-pixen",
    "view": "high top-down",
    "outline": "single color black outline",
    "detail": "low detail",
}

# 모든 그림이 같은 색을 쓰게 하는 팔레트(ENDESGA 32). 시험판은 그림마다 색이 34~67개씩 섞였다.
PALETTE = [
    "be4a2f", "d77643", "ead4aa", "e4a672", "b86f50", "733e39", "3e2731", "a22633",
    "e43b44", "f77622", "feae34", "fee761", "63c74d", "3e8948", "265c42", "193c3e",
    "124e89", "0099db", "2ce8f5", "ffffff", "c0cbdc", "8b9bb4", "5a6988", "3a4466",
    "262b44", "181425", "ff0044", "68386c", "b55088", "f6757a", "e8b796", "c28569",
]

SEED = 7

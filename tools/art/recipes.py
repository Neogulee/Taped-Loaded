"""그림 목록. 이름은 게임 안 id(적은 EnemyDefinition.Id)와 같아야 ArtLibrary가 찾는다.

크기 기준: 1유닛 = 24px. 그림은 화면에서 몸 지름 × 1.25 유닛으로 그려지므로 한 변 ≈ 반지름 × 60px이다.
작게 뽑을수록 모델이 잔 디테일을 못 넣어서 덩어리가 또렷해진다(1차 시험판의 "AI 티"가 줄었다).
"""

# 대상 설명(prompt)에는 무엇을 그릴지만 쓴다. 화풍은 스타일이, 색은 팔레트가 정한다.
ASSETS = [
    # id, 설명(사람용), 크기, 대상 설명
    # "tinkerer"·"tool belt"를 넣으면 옆에 작업대를 같이 그렸다.
    # 24px(다듬으면 22px)는 픽셀이 적다고 해서 32px로 다시 뽑았다. 그때 22px 그림을 --reference로 줘서 같은 생쥐로 그리게 했다.
    # 6차: "못생겼다, 망가 스타일로 귀엽게"라서 2등신 치비로 다시 뽑았다(rd_pro__default). 회청색 털은 어두운 바닥에 묻혀서 크림색으로.
    # 넣은 그림은 손에 든 스패너를 지우고(왼쪽 반을 거울로 옮김) 초록 입을 갈색으로 칠한 것이다.
    ("player", "주인공(생쥐 땜장이)", 32,
     "cute chibi mouse mechanic in anime manga style, oversized round head, huge shiny black eyes with white sparkle "
     "highlights, small pink blush cheeks, big round pink ears, cream white fur, welding goggles pushed up on the forehead, "
     "short orange work apron, tiny body and small feet, cheerful smile, standing alone, full body, front view"),
    ("mini_cleaner", "미니 청소봇", 20,
     "small round robot vacuum, blue-grey plastic, one red eye light"),
    ("drone", "드론", 16,
     "small green quadcopter drone with four propellers, seen from above"),
    ("security_bot", "경비 로봇", 28,
     "boxy orange-brown security robot holding a small blaster"),
    ("ball_bot", "쇠공 로봇", 32,
     "purple-grey steel ball robot rolled up, one glowing cyan eye"),
    # 바닥 한 조각이 같이 나와서 회색 덩어리만 남기고 외곽선을 다시 둘렀다.
    ("dust_bunny", "먼지 뭉치", 18,
     "fluffy grey-beige dust bunny with tiny angry eyes"),
    # 큰 그림은 rd_pro__simple이 몸을 화면 밖으로 잘랐다(두 장 모두 머리). 잘린 쪽을 --outpaint로 넓혀 살렸다.
    # rd_pro__topdown은 개 대신 방 한 칸을 통째로 그렸다.
    ("robot_dog", "보스: 로봇 경비견", 72,
     "big orange robot guard dog, metal armor plates, glowing red eyes, seen from above"),
    # 넣은 것은 사용자가 웹에서 같은 설명으로 뽑은 그림을 팔레트에 맞춘 것이다. API로는 바탕을 못 지운 채 나왔다.
    ("robot_vacuum", "보스: 로봇청소기", 72,
     "huge round robot vacuum cleaner with an angry face, silver body, red lights, side brushes"),
    # rd_pro__topdown은 테두리 여백을 남겨서 96px로 뽑는다(다듬으면 한 변 80px쯤).
    ("printer_3d", "보스: 3D 프린터", 96,
     "big purple 3D printer machine with a nozzle head and a glowing red light, full body, centered"),
    ("gun", "총(색은 게임이 총마다 곱한다)", 16,
     "small scrap pistol made of junk wrapped in tape, light grey and white, side view, pointing right"),
]

# 이어 붙이는 바닥 타일. 밝은 회색으로 뽑고 방마다 바닥 색을 곱한다. 한 장이 2유닛(48px)이다.
TILES = [
    ("floor", "바닥 타일", 48, "light grey concrete floor tiles, subtle cracks and scuffs, flat even lighting"),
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
    "style": "rd_pro__simple",
    "styles": {"printer_3d": "rd_pro__topdown", "player": "rd_pro__default"},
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

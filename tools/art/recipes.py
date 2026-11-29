"""그림 목록. 이름은 게임 안 id(적은 EnemyDefinition.Id)와 같아야 ArtLibrary가 찾는다.

크기 기준: 1유닛 = 24px. 그림은 화면에서 몸 지름 × 1.25 유닛으로 그려지므로 한 변 ≈ 반지름 × 60px이다.
작게 뽑을수록 모델이 잔 디테일을 못 넣어서 덩어리가 또렷해진다(1차 시험판의 "AI 티"가 줄었다).
"""

# 대상 설명(prompt)에는 무엇을 그릴지만 쓴다. 화풍은 스타일이, 색은 팔레트가 정한다.
ASSETS = [
    # id, 설명(사람용), 크기, 대상 설명
    # "tinkerer"·"tool belt"를 넣으면 옆에 작업대를 같이 그렸다.
    ("player", "주인공(생쥐 땜장이)", 24,
     "small grey mouse with big round pink ears and welding goggles, standing alone, full body, front view"),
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
    # 어두운 갈색으로 나와서 어두운 바닥에서 안 보였다. 같은 모양을 팔레트의 금색 쪽으로 옮기고 외곽선을 둘렀다.
    ("junk", "잡동사니(줍는 것)", 12,
     "small pile of scrap, screws and bolts, yellow"),
    ("gun", "총(색은 게임이 총마다 곱한다)", 16,
     "small scrap pistol made of junk wrapped in tape, light grey and white, side view, pointing right"),
]

# 이어 붙이는 바닥 타일. 밝은 회색으로 뽑고 방마다 바닥 색을 곱한다. 한 장이 2유닛(48px)이다.
TILES = [
    ("floor", "바닥 타일", 48, "light grey concrete floor tiles, subtle cracks and scuffs, flat even lighting"),
]

# 제공자별 설정. 값은 generate.py로 먼저 본다(--yes 없으면 청구 없음).
RETRO_DIFFUSION = {
    "endpoint": "https://api.retrodiffusion.ai/v2/inferences",
    "edit_endpoint": "https://api.retrodiffusion.ai/v2/edit",
    # rd_pro: 장당 $0.18, 12~256px. 싸게 볼 때는 rd_lite__topdown(장당 $0.05).
    # rd_pro__simple이 색 6~20개의 깔끔한 덩어리를 그렸다. rd_pro__topdown은 여백을 많이 남겨서 프린터에만 썼다.
    "style": "rd_pro__simple",
    "styles": {"printer_3d": "rd_pro__topdown"},
    "tile_style": "rd_tile__single_tile",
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

"""그림 목록. 이름은 게임 안 id(적은 EnemyDefinition.Id)와 같아야 ArtLibrary가 찾는다.

size는 만들 그림의 한 변(px)이다. 화면에서는 몸 지름 × ArtScale(1.25) 유닛으로 그려지고,
카메라가 720p에서 1유닛 = 40px이라 일반 적(지름 0.5~1.1)은 32px, 쇠공은 48px, 보스(지름 2.4)는 64px쯤이 맞는다.
"""

# 모든 그림에 붙이는 화풍. 대상 설명(prompt)에는 무엇을 그릴지만 쓴다.
STYLE = "cute chunky game sprite, top-down view, bold dark outline, bright readable colors, plain background"

ASSETS = [
    # id, 설명(사람용), 크기, 대상 설명
    ("player", "주인공(생쥐 땜장이)", 32,
     "tiny grey mouse tinkerer wearing welding goggles and a leather tool belt"),
    ("mini_cleaner", "미니 청소봇", 32,
     "small round mini robot vacuum, blue-grey plastic, single red eye light"),
    ("drone", "드론", 32,
     "tiny quadcopter drone, green body, four spinning propellers"),
    ("security_bot", "경비 로봇", 32,
     "boxy security robot with a small blaster arm, orange-brown metal"),
    ("ball_bot", "쇠공 로봇", 48,
     "rolling steel ball robot curled up, purple-grey armor plates, glowing eye"),
    ("robot_vacuum", "보스: 로봇청소기", 64,
     "huge angry robot vacuum cleaner boss, silver disc, glowing red lights, spinning side brushes"),
    ("junk", "잡동사니(줍는 것)", 16,
     "small pile of scrap junk, screws bolts and a spring, yellow-brown"),
]

# 제공자별 설정. 값은 generate.py --cost로 먼저 본다.
PIXELLAB = {
    "endpoint": "https://api.pixellab.ai/v2/create-image-pixen",
    "view": "high top-down",
    "outline": "single color black outline",
    "detail": "medium detail",
}

RETRO_DIFFUSION = {
    "endpoint": "https://api.retrodiffusion.ai/v2/inferences",
    # rd_lite: 장당 $0.05, 12~512px. 더 좋은 것은 rd_pro__topdown(장당 $0.18).
    "style": "rd_lite__topdown",
}

SEED = 7

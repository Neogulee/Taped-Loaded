"""AI로 뽑기 전에 쓰는 임시 그림을 코드로 그려 Assets/Art/Resources/Art/<id>.png로 넣는다(돈이 들지 않는다).

    python3 tools/art/placeholders.py                 # 전부 그려 넣는다
    python3 tools/art/placeholders.py toaster toast   # 몇 개만
    python3 tools/art/placeholders.py --preview out.png   # 넣지 않고 8배로 키운 미리보기 한 장만 만든다

그림은 recipes.PALETTE(ENDESGA 32)만 쓰고, 칠한 다음 바깥에 1px 어두운 외곽선을 두른다. 크기는 recipes와 같은
"몸 지름 × 1.25 × 32px"이고, 넣을 때 generate.py와 같은 다듬기(tidy)와 .meta를 쓴다.
나중에 AI 그림으로 바꿀 때는 recipes.ASSETS에 적어 둔 설명으로 generate.py를 돌려 --pick하면 이 파일을 덮어쓴다(guid는 지킨다).
"""

import argparse
import os
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import generate  # noqa: E402

# ENDESGA 32에서 쓰는 색 이름.
INK = (0x18, 0x14, 0x25, 255)
NAVY = (0x26, 0x2B, 0x44, 255)
SLATE = (0x3A, 0x44, 0x66, 255)
STEEL_DARK = (0x5A, 0x69, 0x88, 255)
STEEL = (0x8B, 0x9B, 0xB4, 255)
SILVER = (0xC0, 0xCB, 0xDC, 255)
WHITE = (0xFF, 0xFF, 0xFF, 255)
RED_DARK = (0xA2, 0x26, 0x33, 255)
RED = (0xBE, 0x4A, 0x2F, 255)
RED_LIGHT = (0xE4, 0x3B, 0x44, 255)
CRUST = (0xB8, 0x6F, 0x50, 255)
CRUST_DARK = (0x73, 0x3E, 0x39, 255)
BREAD = (0xE4, 0xA6, 0x72, 255)
CRUMB = (0xEA, 0xD4, 0xAA, 255)
BLUSH = (0xF6, 0x75, 0x7A, 255)
CYAN = (0x2C, 0xE8, 0xF5, 255)
SKY = (0x00, 0x99, 0xDB, 255)
BLUE = (0x12, 0x4E, 0x89, 255)
GREEN = (0x3E, 0x89, 0x48, 255)
GREEN_DARK = (0x26, 0x5C, 0x42, 255)
GREEN_LIGHT = (0x63, 0xC7, 0x4D, 255)
ORANGE = (0xF7, 0x76, 0x22, 255)
YELLOW = (0xFE, 0xAE, 0x34, 255)
CREAM = (0xEA, 0xD4, 0xAA, 255)
TAN = (0xE4, 0xA6, 0x72, 255)


def canvas(size):
    image = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    return image, ImageDraw.Draw(image)


def outline(image, color=INK):
    """칠한 픽셀 바깥(상하좌우로 맞닿은 투명 픽셀)에 1px 외곽선을 두른다. 가장자리에 닿으면 캔버스를 1px 넓힌다."""
    w, h = image.size
    padded = Image.new("RGBA", (w + 2, h + 2), (0, 0, 0, 0))
    padded.paste(image, (1, 1))
    src = padded.load()
    out = padded.copy()
    dst = out.load()
    for y in range(h + 2):
        for x in range(w + 2):
            if src[x, y][3] >= 128:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w + 2 and 0 <= ny < h + 2 and src[nx, ny][3] >= 128:
                    dst[x, y] = color
                    break
    return out


def angry_eyes(d, left_x, right_x, y, size=2):
    """흰자에 검은 눈동자, 위에 찌푸린 눈썹 한 줄씩."""
    for x in (left_x, right_x):
        d.rectangle([x, y, x + size, y + size], fill=WHITE)
        d.rectangle([x + size - 1, y + 1, x + size, y + size], fill=INK)
    d.line([left_x - 1, y - 2, left_x + size, y - 1], fill=INK)
    d.line([right_x, y - 1, right_x + size + 1, y - 2], fill=INK)


def toaster():
    """토스터(34px): 빨간 몸통, 위 홈에서 식빵 두 장이 빼꼼, 옆에 손잡이, 앞에 화난 얼굴."""
    image, d = canvas(32)
    # 몸통(둥근 상자)과 밝은 윗면.
    d.rounded_rectangle([3, 10, 28, 28], radius=4, fill=RED)
    d.rounded_rectangle([3, 10, 28, 15], radius=3, fill=RED_LIGHT)
    d.rectangle([4, 25, 27, 28], fill=RED_DARK)
    d.line([6, 12, 10, 12], fill=WHITE)  # 반짝임
    # 식빵 두 장이 홈 위로.
    for x in (8, 17):
        d.rounded_rectangle([x, 3, x + 7, 12], radius=2, fill=CRUST)
        d.rectangle([x + 1, 4, x + 6, 12], fill=BREAD)
        d.point((x + 2, 5), fill=CRUMB)
    # 홈 테두리.
    d.rectangle([7, 11, 15, 12], fill=RED_DARK)
    d.rectangle([16, 11, 24, 12], fill=RED_DARK)
    # 옆 손잡이.
    d.rectangle([29, 15, 30, 21], fill=STEEL_DARK)
    d.rectangle([29, 15, 31, 16], fill=SILVER)
    # 얼굴.
    angry_eyes(d, 9, 19, 17, 3)
    d.line([12, 23, 19, 23], fill=INK)  # 입꼬리가 내려간 입
    d.point((11, 24), fill=INK)
    d.point((20, 24), fill=INK)
    d.point((7, 22), fill=BLUSH)
    d.point((24, 22), fill=BLUSH)
    # 발.
    d.rectangle([5, 29, 8, 30], fill=SLATE)
    d.rectangle([23, 29, 26, 30], fill=SLATE)
    return outline(image)


def toast():
    """식빵(20px): 윗부분이 볼록한 빵 한 장, 짙은 껍질, 화난 눈."""
    image, d = canvas(18)
    d.ellipse([1, 1, 16, 10], fill=CRUST)
    d.rectangle([2, 6, 15, 16], fill=CRUST)
    d.ellipse([3, 3, 14, 10], fill=BREAD)
    d.rectangle([4, 7, 13, 14], fill=BREAD)
    d.rectangle([4, 4, 7, 5], fill=CRUMB)
    d.line([2, 16, 15, 16], fill=CRUST_DARK)
    angry_eyes(d, 5, 10, 8, 2)
    d.line([7, 13, 10, 13], fill=CRUST_DARK)
    return outline(image)


def serving_bot():
    """서빙 로봇(40px): 은색 원통 몸, 하늘색 눈 띠, 오른쪽(보는 쪽)으로 큰 은쟁반을 방패처럼 든다, 아래 바퀴."""
    image, d = canvas(38)
    # 바퀴 받침.
    d.rounded_rectangle([7, 31, 25, 35], radius=2, fill=SLATE)
    d.ellipse([8, 33, 12, 37], fill=NAVY)
    d.ellipse([20, 33, 24, 37], fill=NAVY)
    # 몸통.
    d.rounded_rectangle([6, 13, 26, 32], radius=4, fill=STEEL)
    d.rectangle([8, 15, 11, 30], fill=SILVER)
    d.rectangle([22, 15, 25, 30], fill=STEEL_DARK)
    # 머리(돔)와 눈 띠.
    d.ellipse([7, 2, 25, 18], fill=SILVER)
    d.rectangle([9, 8, 23, 12], fill=NAVY)
    d.rectangle([16, 9, 21, 11], fill=CYAN)
    d.point((20, 9), fill=WHITE)
    d.line([15, 7, 22, 8], fill=INK)  # 찌푸린 눈썹
    d.line([14, 3, 14, 0], fill=STEEL_DARK)  # 안테나
    d.point((14, 0), fill=RED_LIGHT)
    # 팔과 쟁반: 쟁반은 옆에서 본 납작한 판이 아니라 앞으로 세워 든 둥근 판이다.
    d.rectangle([24, 19, 29, 21], fill=STEEL_DARK)
    d.ellipse([27, 8, 37, 30], fill=STEEL)
    d.ellipse([28, 9, 36, 29], fill=SILVER)
    d.ellipse([30, 12, 35, 26], fill=WHITE)
    d.line([31, 14, 31, 20], fill=SILVER)
    return outline(image)


def sprinkler():
    """스프링클러(29px): 바닥에 묻힌 초록 받침, 솟아오른 쇠기둥, 파란 머리에 화난 눈, 양옆으로 튀는 물방울."""
    image, d = canvas(28)
    # 받침(바닥 구멍 테두리).
    d.ellipse([3, 20, 24, 27], fill=GREEN_DARK)
    d.ellipse([5, 21, 22, 25], fill=GREEN)
    d.ellipse([9, 22, 18, 25], fill=NAVY)
    # 기둥.
    d.rectangle([11, 12, 16, 23], fill=STEEL)
    d.rectangle([11, 12, 12, 23], fill=SILVER)
    d.rectangle([16, 12, 16, 23], fill=STEEL_DARK)
    # 머리.
    d.rounded_rectangle([7, 5, 20, 14], radius=3, fill=SKY)
    d.rectangle([8, 12, 19, 14], fill=BLUE)
    d.rectangle([12, 2, 15, 5], fill=BLUE)  # 노즐
    angry_eyes(d, 9, 15, 8, 2)
    # 물방울.
    for x, y in ((3, 4), (1, 9), (24, 4), (26, 9), (5, 1), (22, 1)):
        d.rectangle([x, y, x + 1, y + 1], fill=CYAN)
    d.point((13, 0), fill=CYAN)
    d.point((14, 0), fill=WHITE)
    return outline(image, NAVY)


def microwave():
    """전자레인지(32px): 크림색 상자, 왼쪽 문 창 안에 노랗게 달아오른 눈, 오른쪽 버튼판, 짧은 발."""
    image, d = canvas(30)
    d.rounded_rectangle([1, 5, 28, 25], radius=3, fill=CREAM)
    d.rectangle([2, 22, 27, 25], fill=TAN)
    d.line([3, 6, 9, 6], fill=WHITE)
    # 문 창(어둡고 안이 노랗게 빛난다).
    d.rounded_rectangle([3, 8, 19, 21], radius=2, fill=NAVY)
    d.rectangle([5, 10, 17, 19], fill=SLATE)
    d.rectangle([6, 15, 16, 19], fill=YELLOW)
    d.rectangle([7, 16, 15, 19], fill=ORANGE)
    angry_eyes(d, 7, 12, 11, 2)
    # 버튼판.
    d.rectangle([21, 8, 26, 21], fill=SILVER)
    d.rectangle([22, 9, 25, 11], fill=GREEN_LIGHT)  # 시간 표시
    for y in (13, 16, 19):
        d.rectangle([22, y, 23, y + 1], fill=STEEL_DARK)
        d.rectangle([24, y, 25, y + 1], fill=STEEL_DARK)
    # 발.
    d.rectangle([4, 26, 7, 27], fill=SLATE)
    d.rectangle([22, 26, 25, 27], fill=SLATE)
    return outline(image)


def wireless_charger():
    """무선 충전기(32px): 비스듬히 본 납작한 원판, 초록으로 빛나는 테, 가운데 번개, 작은 눈, 꼬리 같은 선."""
    image, d = canvas(30)
    d.ellipse([1, 10, 28, 27], fill=NAVY)       # 옆면
    d.ellipse([1, 7, 28, 23], fill=SLATE)       # 윗면
    d.ellipse([3, 9, 26, 21], fill=GREEN)       # 빛나는 테
    d.ellipse([5, 10, 24, 20], fill=SLATE)
    # 번개.
    d.polygon([(15, 10), (11, 16), (14, 16), (12, 21), (18, 14), (15, 14), (17, 10)], fill=GREEN_LIGHT)
    d.point((15, 11), fill=WHITE)
    # 눈(번개 양옆).
    d.rectangle([7, 14, 8, 16], fill=WHITE)
    d.point((8, 15), fill=INK)
    d.rectangle([21, 14, 22, 16], fill=WHITE)
    d.point((21, 15), fill=INK)
    # 선.
    d.line([28, 18, 29, 18], fill=STEEL_DARK)
    d.line([29, 18, 29, 24], fill=STEEL_DARK)
    # 빛 알갱이.
    for x, y in ((4, 3), (25, 2), (14, 1)):
        d.point((x, y), fill=GREEN_LIGHT)
    return outline(image)


def iron():
    """다리미(34px): 오른쪽을 향한 다리미, 빨간 몸통과 은색 바닥판, 위 손잡이, 앞에서 피어오르는 김, 화난 눈."""
    image, d = canvas(32)
    # 바닥판(앞이 뾰족하다).
    d.polygon([(3, 23), (30, 23), (25, 27), (3, 27)], fill=SILVER)
    d.line([3, 27, 25, 27], fill=STEEL_DARK)
    d.line([5, 24, 26, 24], fill=WHITE)
    # 몸통.
    d.polygon([(3, 22), (3, 14), (8, 11), (20, 11), (29, 22)], fill=RED)
    d.polygon([(4, 15), (8, 12), (19, 12), (21, 14), (5, 16)], fill=RED_LIGHT)
    d.line([4, 22, 28, 22], fill=RED_DARK)
    # 손잡이.
    d.rectangle([6, 5, 19, 7], fill=NAVY)
    d.rectangle([6, 7, 8, 11], fill=NAVY)
    d.rectangle([17, 7, 19, 11], fill=NAVY)
    d.point((9, 5), fill=STEEL)
    # 눈과 다이얼.
    angry_eyes(d, 16, 21, 16, 2)
    d.ellipse([7, 16, 11, 20], fill=SILVER)
    d.point((9, 17), fill=RED_DARK)
    # 김.
    for x, y in ((27, 14), (29, 11), (26, 9), (30, 7)):
        d.rectangle([x, y, x + 1, y + 1], fill=WHITE)
    return outline(image)


def washer():
    """세탁기(48px): 흰 상자, 위 조작판과 다이얼, 가운데 둥근 문에 빙글 도는 물, 문 위 찌푸린 눈썹, 짧은 발."""
    image, d = canvas(46)
    d.rounded_rectangle([3, 2, 42, 42], radius=4, fill=WHITE)
    d.rectangle([4, 37, 41, 42], fill=SILVER)
    d.rectangle([40, 4, 41, 40], fill=SILVER)
    # 조작판.
    d.rectangle([5, 4, 40, 10], fill=SILVER)
    d.ellipse([33, 4, 39, 10], fill=STEEL)
    d.point((36, 5), fill=WHITE)
    d.rectangle([7, 6, 16, 8], fill=NAVY)
    d.rectangle([8, 7, 10, 7], fill=CYAN)
    d.rectangle([19, 6, 21, 8], fill=RED_LIGHT)
    d.rectangle([24, 6, 26, 8], fill=GREEN_LIGHT)
    # 문.
    d.ellipse([8, 13, 37, 41], fill=STEEL)
    d.ellipse([10, 15, 35, 39], fill=SLATE)
    d.ellipse([12, 17, 33, 37], fill=SKY)
    d.pieslice([12, 17, 33, 37], 200, 340, fill=BLUE)
    d.arc([15, 20, 30, 34], 20, 250, fill=CYAN)
    d.arc([18, 23, 27, 31], 200, 70, fill=WHITE)
    d.rectangle([15, 21, 16, 22], fill=WHITE)  # 유리 반짝임
    # 눈(문 안)과 눈썹(문 위).
    d.rectangle([16, 26, 18, 28], fill=WHITE)
    d.point((18, 27), fill=INK)
    d.rectangle([27, 26, 29, 28], fill=WHITE)
    d.point((27, 27), fill=INK)
    d.line([14, 12, 20, 14], fill=INK)
    d.line([25, 14, 31, 12], fill=INK)
    # 발.
    d.rectangle([6, 43, 10, 44], fill=SLATE)
    d.rectangle([35, 43, 39, 44], fill=SLATE)
    return outline(image)


# ───────── 부품 아이콘(32px 판, R-72~75 몸을 지키는 부품). AI로 뽑기 전 임시판이다. ─────────

def part_wood_plank():
    """나무 판자: 비스듬히 놓인 갈색 판자, 나뭇결과 못 두 개."""
    image, d = canvas(30)
    d.polygon([(3, 21), (21, 3), (27, 9), (9, 27)], fill=CRUST)
    d.polygon([(3, 21), (21, 3), (23, 5), (5, 23)], fill=TAN)
    d.line([(8, 20), (19, 9)], fill=CRUST_DARK)
    d.line([(11, 22), (21, 12)], fill=CRUST_DARK)
    d.polygon([(9, 27), (27, 9), (27, 10), (9, 28)], fill=CRUST_DARK)
    for x, y in ((8, 18), (19, 7)):
        d.rectangle([x, y, x + 1, y + 1], fill=SILVER)
    return outline(image)


def part_cork_coaster():
    """코르크 받침: 둥근 황갈색 판에 짙은 점들."""
    image, d = canvas(30)
    d.ellipse([3, 5, 26, 26], fill=CRUST)
    d.ellipse([3, 3, 26, 24], fill=TAN)
    d.ellipse([7, 7, 22, 20], outline=CRUST)
    for x, y in ((9, 10), (14, 8), (19, 11), (11, 15), (17, 16), (14, 19), (21, 15), (7, 14)):
        d.point((x, y), fill=CRUST_DARK)
    return outline(image)


def part_vitamin_bottle():
    """비타민 통: 주황 약병, 흰 뚜껑과 흰 딱지."""
    image, d = canvas(30)
    d.rectangle([8, 3, 21, 8], fill=WHITE)
    d.rectangle([8, 7, 21, 8], fill=SILVER)
    d.rounded_rectangle([7, 9, 22, 27], radius=2, fill=ORANGE)
    d.rectangle([7, 9, 9, 27], fill=YELLOW)
    d.rectangle([9, 14, 20, 21], fill=WHITE)
    d.rectangle([11, 16, 18, 16], fill=RED_LIGHT)
    d.rectangle([11, 18, 16, 18], fill=STEEL)
    return outline(image)


def part_trash_lid():
    """쓰레기통 뚜껑: 둥근 철판, 동심 골, 가운데 손잡이."""
    image, d = canvas(30)
    d.ellipse([2, 6, 27, 27], fill=STEEL_DARK)
    d.ellipse([2, 4, 27, 25], fill=STEEL)
    d.ellipse([6, 8, 23, 21], outline=SILVER)
    d.ellipse([9, 10, 20, 19], outline=STEEL_DARK)
    d.rectangle([11, 11, 18, 13], fill=SLATE)
    d.rectangle([12, 10, 17, 11], fill=SILVER)
    d.point((7, 9), fill=WHITE)
    return outline(image)


def part_frying_pan():
    """프라이팬: 검은 무쇠 팬과 짧은 손잡이, 비스듬히."""
    image, d = canvas(30)
    d.line([(17, 13), (28, 2)], fill=CRUST_DARK, width=3)
    d.ellipse([1, 9, 21, 29], fill=INK)
    d.ellipse([2, 10, 20, 28], fill=NAVY)
    d.ellipse([4, 12, 18, 26], fill=SLATE)
    d.arc([5, 13, 17, 25], 200, 260, fill=STEEL)
    return outline(image, NAVY)


def part_hard_hat():
    """공사장 안전모: 노란 반구와 앞 챙, 가운데 골."""
    image, d = canvas(30)
    d.pieslice([4, 6, 26, 30], 180, 360, fill=YELLOW)
    d.rectangle([1, 18, 29, 21], fill=YELLOW)
    d.rectangle([1, 20, 29, 21], fill=ORANGE)
    d.rectangle([14, 6, 16, 18], fill=TAN)
    d.arc([7, 9, 23, 27], 200, 250, fill=CREAM)
    return outline(image)


def part_band_aids():
    """반창고 묶음: 엇갈린 살구색 반창고 둘, 가운데 분홍 패드."""
    image, d = canvas(30)
    d.polygon([(2, 9), (8, 3), (28, 23), (22, 29)], fill=TAN)
    d.polygon([(22, 3), (28, 9), (8, 29), (2, 23)], fill=BREAD)
    d.polygon([(11, 15), (15, 11), (19, 15), (15, 19)], fill=BLUSH)
    for x, y in ((6, 9), (8, 7), (22, 23), (24, 21), (22, 7), (24, 9), (6, 21), (8, 23)):
        d.point((x, y), fill=CRUST)
    return outline(image)


def part_dropper():
    """스포이트: 빨간 고무 머리와 유리 대롱, 끝에 초록 방울."""
    image, d = canvas(30)
    d.ellipse([19, 2, 27, 10], fill=RED_LIGHT)
    d.ellipse([20, 3, 23, 6], fill=BLUSH)
    d.polygon([(18, 9), (21, 12), (8, 25), (5, 22)], fill=SILVER)
    d.line([(19, 10), (7, 22)], fill=WHITE)
    d.polygon([(10, 20), (13, 23), (8, 25), (5, 22)], fill=GREEN_LIGHT)
    d.ellipse([2, 25, 5, 28], fill=GREEN_LIGHT)
    return outline(image)


def part_barbed_wire():
    """가시 철사: 회색 철사 고리와 꼬인 가시."""
    image, d = canvas(30)
    d.ellipse([3, 5, 26, 26], outline=STEEL, width=2)
    d.ellipse([7, 9, 22, 22], outline=STEEL_DARK, width=1)
    for x, y in ((4, 12), (14, 4), (24, 12), (22, 22), (8, 23), (14, 26)):
        d.line([(x - 2, y - 2), (x + 2, y + 2)], fill=SILVER)
        d.line([(x - 2, y + 2), (x + 2, y - 2)], fill=SILVER)
    return outline(image)


DRAWINGS = {
    "toaster": toaster,
    "toast": toast,
    "serving_bot": serving_bot,
    "sprinkler": sprinkler,
    "microwave": microwave,
    "wireless_charger": wireless_charger,
    "iron": iron,
    "washer": washer,
    "part-wood_plank": part_wood_plank,
    "part-cork_coaster": part_cork_coaster,
    "part-vitamin_bottle": part_vitamin_bottle,
    "part-trash_lid": part_trash_lid,
    "part-frying_pan": part_frying_pan,
    "part-hard_hat": part_hard_hat,
    "part-band_aids": part_band_aids,
    "part-dropper": part_dropper,
    "part-barbed_wire": part_barbed_wire,
}


def preview(path, ids):
    scale = 8
    images = [DRAWINGS[i]() for i in ids]
    gap = 8
    width = sum(im.width * scale + gap for im in images) + gap
    height = max(im.height for im in images) * scale + gap * 2
    sheet = Image.new("RGBA", (width, height), (0x3D, 0x2B, 0x22, 255))
    x = gap
    for im in images:
        big = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        sheet.alpha_composite(big, (x, gap))
        x += big.width + gap
    sheet.save(path)
    print(f"미리보기 → {path}")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("ids", nargs="*", help="그릴 id. 비우면 전부")
    parser.add_argument("--preview", metavar="PNG", help="넣지 않고 미리보기 한 장만 만든다")
    args = parser.parse_args()

    ids = args.ids or list(DRAWINGS)
    unknown = [i for i in ids if i not in DRAWINGS]
    if unknown:
        raise SystemExit(f"모르는 id: {', '.join(unknown)} (있는 것: {', '.join(DRAWINGS)})")

    if args.preview:
        preview(args.preview, ids)
        return

    for asset_id in ids:
        image = generate.tidy(DRAWINGS[asset_id]())
        if asset_id.startswith(generate.ICON_PREFIX):
            image = generate.pad_to(image, generate.ICON_SIZE)  # 부품 아이콘은 모두 같은 32px 판(ArtAssetTests)
        generate.write_asset(asset_id, image, False, __file__)


if __name__ == "__main__":
    main()

#!/usr/bin/env python3
"""뽑은 후보 그림을 손보는 도구(2026-12-25 화풍 재검토, docs/art-direction.md).

    python3 tools/art/touchup.py                  # 아래 RECIPES 전부
    python3 tools/art/touchup.py mascot-iron      # 하나만
    python3 tools/art/touchup.py --dir docs/art-candidates/2026-12-25

`<dir>/raw/<이름>.png`(뽑은 그대로)를 읽어 `<dir>/<이름>.png`로 쓴다. 돈이 들지 않는다.
하는 일은 셋이다.
1. 외곽선: 생성본의 검은 선(거의 검정)을 짙은 갈색(3a2420)으로 바꾼다. 인상이 가장 많이 부드러워진다.
2. 마스코트 얼굴: 생성본의 얼굴은 흐리거나 한쪽 눈만 있거나 어두운 면에 묻힌다. 옛 얼굴을 지우고
   같은 틀(점 눈 2×3 둘을 낮고 넓게, ω 모양 입, 볼터치)을 다시 찍는다. 적들이 한 가족으로 보인다.
3. 소녀 눈: 연한 눈이 살결에 묻힐 때 어두운 눈(속눈썹 줄, 흰 점 하나, 아래에 눈 색 한 줄)으로 바꾼다.

좌표는 그림마다 다르니, 새 그림은 먼저 크게 확대해 보고 RECIPES에 한 줄을 더한다.
"""
import argparse
import os
import sys

from PIL import Image

OUT = (0x3A, 0x24, 0x20, 255)
DEFAULT_DIR = os.path.join("docs", "art-candidates", "2026-12-25")


def rgba(hex_color):
    return (int(hex_color[0:2], 16), int(hex_color[2:4], 16), int(hex_color[4:6], 16), 255)


def load(path):
    image = Image.open(path).convert("RGBA")
    pixels = image.load()
    for y in range(image.height):
        for x in range(image.width):
            if pixels[x, y][3] < 128:
                pixels[x, y] = (0, 0, 0, 0)
    return image


def outline(image, darker_than=60):
    """거의 검은 픽셀(가장 밝은 채널이 darker_than 미만)을 짙은 갈색으로."""
    pixels = image.load()
    for y in range(image.height):
        for x in range(image.width):
            r, g, b, a = pixels[x, y]
            if a and max(r, g, b) < darker_than:
                pixels[x, y] = OUT


def wipe(image, box, colors, to):
    """box(x0, y0, x1, y1) 안에서 colors에 든 색만 to로 칠한다(옛 얼굴 지우기)."""
    pixels = image.load()
    targets = {rgba(c) for c in colors}
    x0, y0, x1, y1 = box
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if pixels[x, y] in targets:
                pixels[x, y] = rgba(to)


def dot_face(image, eyes, eye_y, mouth, blush, color, blush_color, highlight=True):
    """마스코트 얼굴. eyes: 두 눈의 왼쪽 x, eye_y: 눈 윗줄, mouth: ω의 왼쪽 위 (x, y), blush: 볼터치 두 개의 왼쪽 (x, y)."""
    pixels = image.load()
    for ex in eyes:
        for y in range(eye_y, eye_y + 3):
            for x in (ex, ex + 1):
                pixels[x, y] = rgba(color)
        if highlight:
            pixels[ex, eye_y] = (255, 255, 255, 255)
    mx, my = mouth
    for dx, dy in ((0, 0), (1, 1), (2, 0), (3, 1), (4, 0)):
        pixels[mx + dx, my + dy] = rgba(color)
    for bx, by in blush:
        for x in range(bx, bx + 3):
            pixels[x, by] = rgba(blush_color)


def anime_eyes(image, boxes, eye_y, iris, skin):
    """소녀 눈. boxes: (x0, x1, 흰자가 있는 쪽 'L'/'R'). 높이는 5줄(속눈썹 1 + 눈 4)."""
    pixels = image.load()
    dark, white = rgba("3a2430"), (255, 255, 255, 255)
    for x0, x1, side in boxes:
        xs = list(range(x0, x1 + 1))
        sclera = x0 if side == "L" else x1
        for y in range(eye_y, eye_y + 5):
            for x in xs:
                pixels[x, y] = rgba(skin)
        for x in xs[1:-1]:
            pixels[x, eye_y] = OUT
        pixels[xs[0], eye_y + 1] = OUT
        pixels[xs[-1], eye_y + 1] = OUT
        for x in xs[1:-1]:
            pixels[x, eye_y + 1] = dark
        pixels[xs[1], eye_y + 1] = white
        for y in (eye_y + 2, eye_y + 3):
            for x in xs:
                pixels[x, y] = white if x == sclera else dark
        for x in xs[1:-1]:
            pixels[x, eye_y + 4] = rgba(iris)


def points(image, coords, color):
    pixels = image.load()
    for x, y in coords:
        pixels[x, y] = rgba(color)


# 이름 -> 순서대로 돌릴 (함수, 인자) 목록. 없는 이름은 외곽선만 바꾼다.
RECIPES = {
    # 어두운 창 안의 어두운 눈이 안 보였다 -> 표시등처럼 밝은 얼굴
    "mascot-microwave": [
        (wipe, dict(box=(6, 15, 22, 21), colors=("060b20", "f59ead"), to="141b35")),
        (dot_face, dict(eyes=(10, 18), eye_y=15, mouth=(12, 19), blush=((7, 19), (19, 19)),
                        color="fff2c0", blush_color="ff9ab0", highlight=False)),
    ],
    # 옆모습이라 눈이 하나뿐이었다 -> 옆면에 얼굴 전체
    "mascot-iron": [
        (wipe, dict(box=(6, 20, 14, 26), colors=("381912", "f07861"), to="feab81")),
        (points, dict(coords=((5, 24), (6, 24), (7, 25)), color="feab81")),
        (dot_face, dict(eyes=(10, 18), eye_y=20, mouth=(12, 23), blush=((7, 24), (20, 24)),
                        color="4a2a26", blush_color="f47488")),
    ],
    # 둥근 문 안의 얼굴이 흐렸다 -> 같은 자리에 또렷하게
    "mascot-washer": [
        (points, dict(coords=((23, 26), (22, 27), (24, 27)), color="c8e9f2")),
        (dot_face, dict(eyes=(19, 26), eye_y=22, mouth=(21, 26), blush=((17, 26), (27, 26)),
                        color="4f5770", blush_color="ff9ab0")),
    ],
    # 분홍 눈이 흰 살결에 묻혔다 -> 어두운 눈 + 분홍 눈 색 한 줄, 입도 조금 진하게
    "player-a": [
        (outline, dict()),
        (anime_eyes, dict(boxes=((17, 21, "L"), (26, 30, "R")), eye_y=19, iris="c8507a", skin="fcf1e9")),
        (points, dict(coords=((24, 25), (25, 25)), color="c0506a")),
    ],
}
OUTLINE_ONLY = ("player-b", "girl-toaster", "girl-mini_cleaner", "girl-drone",
                "boss-robot_dog", "boss-robot_vacuum", "boss-printer_3d")


def run(name, folder):
    source = os.path.join(folder, "raw", name + ".png")
    if not os.path.exists(source):
        print(f"없음: {source}")
        return False
    image = load(source)
    for function, arguments in RECIPES.get(name, [(outline, dict())]):
        function(image, **arguments)
    target = os.path.join(folder, name + ".png")
    image.save(target)
    print(f"{source} -> {target}")
    return True


def main():
    parser = argparse.ArgumentParser(description="후보 그림 손보기(외곽선, 마스코트 얼굴, 소녀 눈)")
    parser.add_argument("names", nargs="*", help="그림 이름(비우면 전부)")
    parser.add_argument("--dir", default=DEFAULT_DIR, help="후보 폴더(raw/ 가 들어 있는 곳)")
    options = parser.parse_args()
    names = options.names or list(RECIPES) + list(OUTLINE_ONLY)
    ok = all([run(name, options.dir) for name in names])
    sys.exit(0 if ok else 1)


if __name__ == "__main__":
    main()

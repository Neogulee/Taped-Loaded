"""AI로 스프라이트 후보를 뽑고, 고른 것을 Assets/Art/Resources/Art/<id>.png로 넣는다.

    python3 tools/art/generate.py                         # 전부: 값과 잔액만 본다(청구 없음)
    python3 tools/art/generate.py drone player --count 2 --yes   # 후보 2장씩 뽑는다
    python3 tools/art/generate.py mini_cleaner --style rd_pro__topdown --yes   # 스타일을 바꿔 본다
    python3 tools/art/generate.py --outpaint robot_dog=1 --expand right=24 --yes   # 잘린 쪽을 넓혀 그린다
    python3 tools/art/generate.py --pick drone=1 player=0        # 후보를 골라 게임에 넣는다
    python3 tools/art/generate.py player --count 2 --reference Assets/Art/Resources/Art/player.png --yes   # 지금 그림을 참고로 준다
    python3 tools/art/generate.py junk --yes                     # 시트(물건 여러 개 한 장)를 뽑는다
    python3 tools/art/generate.py --cut junk=0                   # 시트를 물건마다 잘라 본다
    python3 tools/art/generate.py --pick junk=0-2,0-5,0-7        # 잘린 물건을 골라 junk-1, junk-2 …로 넣는다
    python3 tools/art/generate.py part-fork part-dice --yes      # 부품 아이콘(rd_lite__simple 32px, 장당 $0.05)
    python3 tools/art/generate.py --metas                        # 넣은 그림의 .meta를 다시 쓴다(머지 충돌 표시가 남았을 때)
    python3 tools/art/generate.py --provider pixellab drone --yes

생성은 돈(또는 체험 횟수)이 든다. --yes 없이 돌리면 값만 보여 주고 끝난다.
스타일은 recipes.RETRO_DIFFUSION의 "styles"(그림마다)나 "style"(나머지)을 따르고, --style이 둘 다 덮는다.
후보는 tools/art/out/<제공자>/<id>_<번호>.png로 쌓이고(git에 안 올린다), 번호는 이어서 붙는다.
고를 때 투명 바깥을 잘라 정사각형으로 맞추고(타일은 그대로), 점 필터·압축 없음 .meta를 Unity가 쓰는 모양 그대로 쓴다. 픽셀은 늘이거나 줄이지 않는다.
시트에서 자른 물건만 예외다: 칸(recipes.SHEETS)보다 크면 칸에 맞게 줄이고(면적 평균 → 팔레트 → 안쪽 외곽선), 칸 가운데에 둔다.
"""

import argparse
import base64
import glob
import io
import json
import os
import sys
import time
import urllib.error
import urllib.request
import uuid

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import recipes  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "tools", "art", "out")
ASSET_DIR = os.path.join(ROOT, "Assets", "Art", "Resources", "Art")
PROVIDERS = ("retrodiffusion", "pixellab")

SPRITES = {a[0]: a for a in recipes.ASSETS}
# 부품 아이콘은 "part-<부품 id>"로 넣는다. 크기는 모두 32px이다.
ICON_PREFIX = "part-"
ICON_SIZE = 32
SPRITES.update({ICON_PREFIX + i: (ICON_PREFIX + i, name + " 아이콘", ICON_SIZE, subject + recipes.ICON_SUFFIX)
                for i, name, subject in recipes.PART_ICONS})
TILES = {t[0]: t for t in recipes.TILES}
SHEETS = {s[0]: s for s in recipes.SHEETS}


def http(method, url, headers, body=None, timeout=180):
    data = json.dumps(body).encode() if body is not None else None
    request = urllib.request.Request(url, data=data, method=method, headers=dict(headers, **{"Content-Type": "application/json"}))
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            return json.loads(response.read().decode())
    except urllib.error.HTTPError as e:
        raise SystemExit(f"{method} {url} → HTTP {e.code}: {e.read().decode()[:500]}")


def candidate_dir(provider):
    path = os.path.join(OUT, provider)
    os.makedirs(path, exist_ok=True)
    return path


def next_index(provider, asset_id):
    taken = glob.glob(os.path.join(candidate_dir(provider), f"{asset_id}_[0-9]*.png"))
    numbers = [int(os.path.basename(p)[len(asset_id) + 1:].split(".")[0].split("_")[0]) for p in taken
               if os.path.basename(p)[len(asset_id) + 1:].split(".")[0].isdigit()]
    return max(numbers) + 1 if numbers else 0


def palette_colors():
    return [tuple(int(h[k:k + 2], 16) for k in (0, 2, 4)) for h in recipes.PALETTE]


def png_base64(image):
    buffer = io.BytesIO()
    image.save(buffer, "PNG")
    return base64.b64encode(buffer.getvalue()).decode()


def palette_png_base64():
    image = Image.new("RGB", (len(recipes.PALETTE), 1))
    for i, color in enumerate(palette_colors()):
        image.putpixel((i, 0), color)
    return png_base64(image)


def reference_base64(path):
    """참고 그림. 작은 픽셀 그림은 점 그대로 128px 이상으로 키우고 흰 바탕에 얹어 보낸다."""
    image = Image.open(path).convert("RGBA")
    scale = max(1, -(-128 // max(image.size)))
    image = image.resize((image.width * scale, image.height * scale), Image.NEAREST)
    flat = Image.new("RGBA", image.size, (255, 255, 255, 255))
    flat.alpha_composite(image)
    return png_base64(flat.convert("RGB"))


def style_for(asset_id, override):
    if asset_id in TILES:
        return recipes.RETRO_DIFFUSION["tile_style"]
    if asset_id in SHEETS:
        return recipes.RETRO_DIFFUSION["sheet_style"]
    if asset_id.startswith(ICON_PREFIX):
        return override or recipes.RETRO_DIFFUSION["icon_style"]
    return override or recipes.RETRO_DIFFUSION["styles"].get(asset_id, recipes.RETRO_DIFFUSION["style"])


# ---------- Retro Diffusion ----------

def rd_headers():
    key = os.environ.get("RETRO_DIFFUSION_API_KEY")
    if not key:
        raise SystemExit("RETRO_DIFFUSION_API_KEY가 없습니다.")
    return {"X-RD-Token": key}


def rd_body(asset_id, count, style, seed, reference=None):
    if asset_id in TILES:
        _, _, size, subject = TILES[asset_id]
        body = {"prompt": subject, "prompt_style": style,
                "width": size, "height": size, "num_images": count, "tile_x": True, "tile_y": True}
    elif asset_id in SHEETS:
        _, _, size, _, subject = SHEETS[asset_id]
        body = {"prompt": subject, "prompt_style": style, "width": size, "height": size,
                "num_images": count, "remove_bg": True, "input_palette": palette_png_base64(),
                "include_downloadable_data": True}
    else:
        _, _, size, subject = SPRITES[asset_id]
        body = {"prompt": subject, "prompt_style": style, "width": size, "height": size,
                "num_images": count, "remove_bg": True}
        # 팔레트를 안 거는 그림(7차 주인공): ENDESGA 32에는 흰 살결·파스텔 분홍이 없어 피부가 까무잡잡해 보였다.
        if asset_id not in recipes.RETRO_DIFFUSION.get("no_palette", ()):
            body["input_palette"] = palette_png_base64()
    if reference:
        body["reference_images"] = [reference_base64(reference)]
    if seed is not None:
        body["seed"] = seed
    return body


def rd_balance_line():
    credits = http("GET", recipes.RETRO_DIFFUSION["endpoint"] + "/credits", rd_headers())
    return f"잔액 ${credits.get('balance', 0):.2f} (웹 전용 크레딧 {credits.get('credits')})"


def rd_cost(ids, count, override, reference=None):
    total = 0.0
    blocked = False
    by_style = {}
    for asset_id in ids:
        style = style_for(asset_id, override)
        body = rd_body(asset_id, count, style, None, reference)
        r = http("POST", recipes.RETRO_DIFFUSION["endpoint"], rd_headers(), dict(body, check_cost=True))
        total += r.get("balance_cost", 0.0)
        blocked |= r.get("would_use") == "blocked"
        by_style.setdefault(style, []).append(asset_id)
    styles = ", ".join(f"{s}({len(v)})" for s, v in by_style.items())
    print(f"Retro Diffusion {styles}: {len(ids)}종 × {count}장 = ${total:.2f}. {rd_balance_line()}")
    if blocked:
        print("  → 잔액이 모자라 지금은 뽑을 수 없습니다. API는 미리 넣은 달러 잔액만 쓴다(웹의 무료 크레딧은 못 쓴다).")
    return not blocked


def rd_generate(asset_id, count, style, seed, reference=None):
    """뽑은 PNG들과, 시트면 물건 자리표(downloadable_data)를 돌려준다."""
    headers = dict(rd_headers(), **{"Idempotency-Key": f"tl-{asset_id}-{uuid.uuid4().hex}"})
    r = http("POST", recipes.RETRO_DIFFUSION["endpoint"], headers, rd_body(asset_id, count, style, seed, reference))
    task = r["task_id"]
    for _ in range(200):
        time.sleep(3)
        t = http("GET", f"{recipes.RETRO_DIFFUSION['endpoint']}/tasks/{task}", rd_headers())
        status = t.get("status")
        if status in ("completed", "succeeded"):
            result = t.get("result") or {}
            print(f"  {asset_id}: 청구 ${result.get('balance_cost', '?')}, 남은 잔액 ${result.get('remaining_balance', '?')}")
            extra = result.get("downloadable_data") or t.get("downloadable_data")
            return [base64.b64decode(b) for b in result.get("base64_images", [])], extra
        if status in ("failed", "error", "cancelled"):
            # 실패한 요청은 Retro Diffusion이 돌려준다. 나머지 그림은 이어서 뽑는다.
            print(f"  {asset_id}: 실패(청구 취소됨) {t.get('error')}")
            return [], None
    print(f"  {asset_id}: 시간 초과(task {task}). 나중에 GET /v2/inferences/tasks/{task}로 받을 수 있다.")
    return [], None


# ---------- 넓혀 그리기(outpainting, 장당 $0.12) ----------

def parse_choice(choice):
    if "=" not in choice:
        raise SystemExit(f"id=번호 꼴이어야 한다: {choice}")
    asset_id, number = choice.split("=", 1)
    if asset_id not in SPRITES and asset_id not in TILES and asset_id not in SHEETS:
        raise SystemExit(f"모르는 id: {asset_id}")
    return asset_id, number


def parse_expand(items):
    expand = {}
    for item in items or []:
        side, _, amount = item.partition("=")
        if side not in ("left", "right", "top", "bottom") or not amount.isdigit():
            raise SystemExit(f"--expand는 left|right|top|bottom=픽셀 꼴이다: {item}")
        expand["expand_" + side] = int(amount)
    if not expand:
        raise SystemExit("--outpaint에는 --expand right=24처럼 넓힐 쪽을 준다.")
    return expand


def remove_white(image):
    """흰 바탕을 지운다: 가장자리에서 이어진 흰색과, 다리 사이처럼 갇힌 흰 덩어리(7칸 이상)."""
    width, height = image.size
    pixels = image.load()

    def white(x, y):
        return pixels[x, y][3] > 0 and min(pixels[x, y][:3]) >= 235

    def flood(start):
        found, stack = [], [start]
        while stack:
            x, y = stack.pop()
            if not (0 <= x < width and 0 <= y < height) or (x, y) in seen or not white(x, y):
                continue
            seen.add((x, y))
            found.append((x, y))
            stack.extend(((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))
        return found

    seen = set()
    edges = [(x, y) for x in range(width) for y in (0, height - 1)] + [(x, y) for y in range(height) for x in (0, width - 1)]
    for start in edges:
        for x, y in flood(start):
            pixels[x, y] = (0, 0, 0, 0)
    for y in range(height):
        for x in range(width):
            region = flood((x, y))
            if len(region) >= 7:
                for px, py in region:
                    pixels[px, py] = (0, 0, 0, 0)
    return image


def snap_to_palette(image):
    colors = palette_colors()
    pixels = image.load()
    for y in range(image.height):
        for x in range(image.width):
            p = pixels[x, y]
            if p[3] > 0:
                nearest = min(colors, key=lambda c: sum((a - b) ** 2 for a, b in zip(c, p[:3])))
                pixels[x, y] = nearest + (255,)
    return image


def outpaint(choice, expand_items, prompt, seed, yes):
    asset_id, number = parse_choice(choice)
    if asset_id not in SPRITES:
        raise SystemExit("넓혀 그리기는 낱장 그림만 한다(타일·시트는 안 한다).")
    path = os.path.join(candidate_dir("retrodiffusion"), f"{asset_id}_{number}.png")
    if not os.path.exists(path):
        raise SystemExit(f"후보가 없다: {os.path.relpath(path, ROOT)}")
    expand = parse_expand(expand_items)
    prompt = prompt or SPRITES[asset_id][3]

    # 투명 바탕을 모델이 무엇으로 이어 그릴지 몰라서, 흰 바탕에 얹어 보내고 돌아온 흰 바탕을 지운다.
    source = Image.open(path).convert("RGBA")
    flat = Image.new("RGBA", source.size, (255, 255, 255, 255))
    flat.alpha_composite(source)
    body = dict(expand, input_image=png_base64(flat.convert("RGB")), prompt=prompt + ", plain white background")
    if seed is not None:
        body["seed"] = seed

    tool = recipes.RETRO_DIFFUSION["edit_endpoint"] + "/tools/outpainting"
    estimate = http("POST", tool + "/estimate", rd_headers(), body)
    print(f"outpainting {asset_id}_{number} {expand}: ${estimate.get('balance_cost', 0):.2f}. {rd_balance_line()}")
    if not yes:
        print("값만 봤습니다. 넓히려면 --yes를 붙이세요.")
        return
    if estimate.get("would_use") == "blocked":
        raise SystemExit("잔액이 모자랍니다.")

    # 작업 번호(custom_id)가 같으면 다시 보내도 두 번 청구하지 않는다.
    task = http("POST", tool + "/tasks", rd_headers(), dict(body, custom_id=f"tl-{asset_id}-{uuid.uuid4().hex}"))["task_id"]
    for _ in range(100):
        time.sleep(3)
        t = http("GET", f"{recipes.RETRO_DIFFUSION['edit_endpoint']}/tasks/{task}", rd_headers())
        if t.get("status") == "succeeded":
            break
        if t.get("status") == "failed":
            raise SystemExit(f"실패(청구 취소됨): {t.get('error')}")
    else:
        raise SystemExit(f"시간 초과(task {task}). 24시간 안에 GET /v2/inferences/requests로 받을 수 있다.")

    result = t.get("result") or {}
    print(f"  청구 ${result.get('balance_cost', '?')}, 남은 잔액 ${result.get('remaining_balance', '?')}")
    # outpainting 결과는 base64_images가 비고 output_urls로만 올 때가 많다.
    if result.get("base64_images"):
        data = base64.b64decode(result["base64_images"][0])
    else:
        with urllib.request.urlopen(result["output_urls"][0], timeout=60) as response:
            data = response.read()
    image = snap_to_palette(remove_white(Image.open(io.BytesIO(data)).convert("RGBA")))
    buffer = io.BytesIO()
    image.save(buffer, "PNG")
    note = {"provider": "retrodiffusion", "made_from": f"{asset_id}_{number}", "tool": "outpainting",
            "expand": expand, "prompt": body["prompt"], "seed": seed}
    save_candidates("retrodiffusion", asset_id, [buffer.getvalue()], note)


# ---------- 시트 자르기 ----------

def item_boxes(sheet, gap=2, min_pixels=6):
    """불투명한 덩어리(8방향으로 이어진 것)마다 상자를 잡고, gap px 안에 붙은 상자는 한 물건으로 합친다."""
    width, height = sheet.size
    alpha = sheet.getchannel("A").load()
    seen = set()
    boxes = []
    for y0 in range(height):
        for x0 in range(width):
            if alpha[x0, y0] < 128 or (x0, y0) in seen:
                continue
            stack, count = [(x0, y0)], 0
            box = [x0, y0, x0, y0]
            while stack:
                x, y = stack.pop()
                if not (0 <= x < width and 0 <= y < height) or (x, y) in seen or alpha[x, y] < 128:
                    continue
                seen.add((x, y))
                count += 1
                box = [min(box[0], x), min(box[1], y), max(box[2], x), max(box[3], y)]
                stack.extend((x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy)
            if count >= min_pixels:
                boxes.append(box)

    merged = True
    while merged:
        merged = False
        for i in range(len(boxes)):
            for j in range(i + 1, len(boxes)):
                a, b = boxes[i], boxes[j]
                if a[0] - gap <= b[2] and b[0] - gap <= a[2] and a[1] - gap <= b[3] and b[1] - gap <= a[3]:
                    boxes[i] = [min(a[0], b[0]), min(a[1], b[1]), max(a[2], b[2]), max(a[3], b[3])]
                    del boxes[j]
                    merged = True
                    break
            if merged:
                break
    boxes.sort(key=lambda b: (b[1] // 16, b[0]))
    return [(b[0], b[1], b[2] + 1, b[3] + 1) for b in boxes]


def cut(choice):
    asset_id, number = parse_choice(choice)
    if asset_id not in SHEETS:
        raise SystemExit(f"--cut은 시트 id만 받는다: {list(SHEETS)}")
    folder = candidate_dir("retrodiffusion")
    path = os.path.join(folder, f"{asset_id}_{number}.png")
    if not os.path.exists(path):
        raise SystemExit(f"후보가 없다: {os.path.relpath(path, ROOT)}")
    for old in glob.glob(os.path.join(folder, f"{asset_id}_{number}-*.png")):
        os.remove(old)

    sheet = Image.open(path).convert("RGBA")
    boxes = item_boxes(sheet)
    cell = SHEETS[asset_id][3]
    scale = 6
    columns = 6
    tile = max(max(b[2] - b[0], b[3] - b[1]) for b in boxes) * scale + 16
    overview = Image.new("RGBA", (columns * tile, -(-len(boxes) // columns) * tile), (40, 40, 48, 255))
    for k, box in enumerate(boxes, 1):
        item = sheet.crop(box)
        name = f"{asset_id}_{number}-{k}"
        item.save(os.path.join(folder, name + ".png"))
        big = item.resize((item.width * scale, item.height * scale), Image.NEAREST)
        cx, cy = (k - 1) % columns * tile, (k - 1) // columns * tile
        overview.alpha_composite(big, (cx + 12, cy + 12))
        ImageDraw.Draw(overview).text((cx + 2, cy + 1), str(k), fill=(255, 255, 255, 255))
        side = max(item.size)
        note = "" if side <= cell else f", 칸 {cell}px에 맞춰 {cell / side:.2f}배로 줄인다"
        print(f"  {name}: {item.width}×{item.height}{note}")
    overview_path = os.path.join(folder, f"{asset_id}_{number}-items.png")
    overview.save(overview_path)
    print(f"  → {len(boxes)}개, 모아 보기 {os.path.relpath(overview_path, ROOT)} (번호는 읽는 순서: 위 → 아래, 왼쪽 → 오른쪽)")


def outline_inside(image, color):
    """덩어리 가장자리(투명이나 그림 끝에 닿은 칸)를 외곽선 색으로 칠한다. 크기는 그대로다."""
    width, height = image.size
    src, dst = image.copy().load(), image.load()
    for y in range(height):
        for x in range(width):
            if src[x, y][3] and any(not (0 <= x + dx < width and 0 <= y + dy < height) or src[x + dx, y + dy][3] == 0
                                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                dst[x, y] = color + (255,)
    return image


def fit_cell(image, cell):
    """반투명을 끊고 투명 바깥을 자른 뒤, 칸보다 크면 칸에 맞게 줄여 cell×cell 가운데에 둔다.
    줄일 때는 면적 평균 → 팔레트 색 → 안쪽 외곽선 순서다. 칸마다 가장 많은 색을 고르는 정수 배 줄이기는
    1px 외곽선과 용수철 같은 가는 선을 잃었다."""
    image = image.convert("RGBA")
    image.putalpha(image.getchannel("A").point(lambda a: 255 if a >= 128 else 0))
    box = image.getchannel("A").getbbox()
    if box:
        image = image.crop(box)
    if max(image.size) > cell:
        outline = min({p[:3] for p in image.getdata() if p[3]}, key=sum)
        k = cell / max(image.size)
        image = image.resize((max(1, round(image.width * k)), max(1, round(image.height * k))), Image.BOX)
        image.putalpha(image.getchannel("A").point(lambda a: 255 if a >= 110 else 0))
        image = outline_inside(snap_to_palette(image), outline)
    square = Image.new("RGBA", (cell, cell), (0, 0, 0, 0))
    square.paste(image, ((cell - image.width) // 2, (cell - image.height) // 2))
    return square


# ---------- PixelLab ----------

def pixellab_headers():
    key = os.environ.get("PIXELLAB_API_KEY")
    if not key:
        raise SystemExit("PIXELLAB_API_KEY가 없습니다.")
    return {"Authorization": "Bearer " + key}


def pixellab_cost(ids, count):
    b = http("GET", "https://api.pixellab.ai/v2/balance", pixellab_headers())
    sub = b.get("subscription") or {}
    # pixen은 미리 값을 묻는 API가 없다. 재 보니 그림 한 장에 생성 1회(구독·체험)였다.
    print(f"PixelLab pixen: {len(ids)}종 × {count}장 ≈ 생성 {len(ids) * count}회. "
          f"잔액 ${b['credits'].get('usd', 0):.2f}, 생성 횟수 {sub.get('generations')}/{sub.get('total')}")
    return True


def pixellab_generate(asset_id, count, seed):
    if asset_id in TILES:
        raise SystemExit("PixelLab으로는 타일을 뽑지 않는다(create-tileset이 따로 있다).")
    _, _, size, subject = SPRITES[asset_id]
    cfg = recipes.PIXELLAB
    images = []
    for k in range(count):
        body = {"description": subject, "image_size": {"width": size, "height": size}, "view": cfg["view"],
                "outline": cfg["outline"], "detail": cfg["detail"], "no_background": True}
        if seed is not None:
            body["seed"] = seed + k
        r = http("POST", cfg["endpoint"], pixellab_headers(), body)
        print(f"  {asset_id}: 사용 {r.get('usage')}")
        images.append(base64.b64decode(r["image"]["base64"].split(",")[-1]))
    return images


# ---------- 후보 저장 ----------

def save_candidates(provider, asset_id, images, note):
    folder = candidate_dir(provider)
    start = next_index(provider, asset_id)
    log_path = os.path.join(folder, asset_id + ".json")
    log = json.load(open(log_path)) if os.path.exists(log_path) else {}
    for k, data in enumerate(images):
        name = f"{asset_id}_{start + k}"
        with open(os.path.join(folder, name + ".png"), "wb") as f:
            f.write(data)
        image = Image.open(io.BytesIO(data)).convert("RGBA")
        image.resize((image.width * 8, image.height * 8), Image.NEAREST).save(os.path.join(folder, name + "_x8.png"))
        log[name] = note
        print(f"  → 후보 {os.path.relpath(os.path.join(folder, name + '.png'), ROOT)}")
    json.dump(log, open(log_path, "w"), ensure_ascii=False, indent=1)


# ---------- 고르기: 다듬어서 Assets에 넣는다 ----------

def tidy(image):
    """반투명을 0/255로 끊고, 투명 바깥을 잘라 정사각형 가운데에 둔다."""
    image = image.convert("RGBA")
    alpha = image.getchannel("A").point(lambda a: 255 if a >= 128 else 0)
    image.putalpha(alpha)
    box = alpha.getbbox()
    if box is None:
        return image
    image = image.crop(box)
    side = max(image.size)
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(image, ((side - image.width) // 2, (side - image.height) // 2))
    return square


def pad_to(image, side):
    """정사각형 그림을 side×side 투명 판 가운데에 둔다. 부품 아이콘은 모두 같은 32px 판이어야 UI가 정수 배로 그린다."""
    if image.width >= side and image.height >= side:
        return image
    board = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    board.paste(image, ((side - image.width) // 2, (side - image.height) // 2))
    return board


# Unity(6000.5)가 다시 쓰는 모양 그대로다. 모양이 다르면 Unity가 열면서 고쳐 쓰고,
# 그 사이 이쪽에서 같은 .meta를 고치면 머지 충돌이 난다.
# isReadable: 1은 발밑 그림자 때문이다. 게임이 그림을 불러올 때 칠해진 크기를 재려고 픽셀을 읽는다(ArtShadow).
META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 1
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: {wrap}
    wrapV: {wrap}
    wrapW: {wrap}
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: {mesh}
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 4
    buildTarget: Standalone
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 5e97eb03825dee720800000000000000
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def ensure_folder_meta(path):
    """Assets 아래 새 폴더마다 폴더 .meta를 둔다."""
    assets_root = os.path.join(ROOT, "Assets")
    path = os.path.abspath(path)
    while path != assets_root and path.startswith(assets_root):
        meta = path + ".meta"
        if not os.path.exists(meta):
            with open(meta, "w") as f:
                f.write(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n"
                        "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
        path = os.path.dirname(path)


def write_asset(name, image, is_tile, source_path):
    os.makedirs(ASSET_DIR, exist_ok=True)
    ensure_folder_meta(ASSET_DIR)
    target = os.path.join(ASSET_DIR, name + ".png")
    image.save(target)
    write_meta(target, image.width, is_tile)
    print(f"  → {os.path.relpath(target, ROOT)} ({image.width}×{image.height}) ← {os.path.relpath(source_path, ROOT)}")


def write_meta(target, size, is_tile):
    """target 옆에 .meta를 쓴다. 이미 있으면(깨졌어도) guid를 지킨다."""
    meta = target + ".meta"
    guid = uuid.uuid4().hex
    if os.path.exists(meta):
        for line in open(meta):
            if line.startswith("guid:"):
                guid = line.split(":", 1)[1].strip()
    with open(meta, "w", newline="\n") as f:
        f.write(META_TEMPLATE.format(guid=guid, ppu=size, mesh=0 if is_tile else 1, wrap=0 if is_tile else 1))


def rewrite_metas():
    """Assets에 넣은 그림의 .meta를 모두 다시 쓴다. 머지 충돌 표시가 남았을 때 쓴다."""
    for path in sorted(glob.glob(os.path.join(ASSET_DIR, "*.png"))):
        name = os.path.splitext(os.path.basename(path))[0]
        write_meta(path, Image.open(path).width, name in TILES)
        print(f"  → {os.path.relpath(path, ROOT)}.meta")


def install(asset_id, source_path):
    is_tile = asset_id in TILES
    image = Image.open(source_path).convert("RGBA")
    if not is_tile:
        image = tidy(image)
    if asset_id.startswith(ICON_PREFIX):
        image = pad_to(image, ICON_SIZE)
    write_asset(asset_id, image, is_tile, source_path)


def install_items(asset_id, spec):
    """시트에서 자른 물건(<id>_<시트>-<물건>)을 골라 <id>-1, <id>-2 …로 넣는다. 예전 <id>.png·<id>-*.png는 지운다."""
    folder = candidate_dir("retrodiffusion")
    paths = []
    for part in spec.split(","):
        path = os.path.join(folder, f"{asset_id}_{part.strip()}.png")
        if not os.path.exists(path):
            raise SystemExit(f"잘린 물건이 없다: {os.path.relpath(path, ROOT)} (먼저 --cut {asset_id}=시트번호)")
        paths.append(path)
    for old in glob.glob(os.path.join(ASSET_DIR, asset_id + ".png")) + glob.glob(os.path.join(ASSET_DIR, asset_id + "-*.png")):
        os.remove(old)
        if os.path.exists(old + ".meta"):
            os.remove(old + ".meta")
    cell = SHEETS[asset_id][3]
    for k, path in enumerate(paths, 1):
        write_asset(f"{asset_id}-{k}", fit_cell(Image.open(path), cell), False, path)


def pick(provider, choices):
    for choice in choices:
        asset_id, number = parse_choice(choice)
        if asset_id in SHEETS:
            install_items(asset_id, number)
            continue
        path = os.path.join(candidate_dir(provider), f"{asset_id}_{number}.png")
        if not os.path.exists(path):
            raise SystemExit(f"후보가 없다: {os.path.relpath(path, ROOT)}")
        install(asset_id, path)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("ids", nargs="*", help="뽑을 그림 id. 비우면 전부")
    parser.add_argument("--provider", choices=PROVIDERS, default="retrodiffusion")
    parser.add_argument("--count", type=int, default=1, help="id마다 뽑을 후보 수")
    parser.add_argument("--style", default=None, help="Retro Diffusion 스타일. 비우면 recipes를 따른다(타일은 따로)")
    parser.add_argument("--seed", type=int, default=None, help="비우면 무작위")
    parser.add_argument("--yes", action="store_true", help="값을 본 뒤 실제로 뽑는다")
    parser.add_argument("--pick", nargs="+", metavar="ID=번호", help="후보를 골라 Assets에 넣는다")
    parser.add_argument("--outpaint", metavar="ID=번호", help="Retro Diffusion 후보의 잘린 쪽을 넓혀 그려 새 후보로 둔다")
    parser.add_argument("--expand", nargs="+", metavar="쪽=픽셀", help="--outpaint로 넓힐 쪽: left·right·top·bottom")
    parser.add_argument("--prompt", default=None, help="--outpaint 설명. 비우면 recipes의 대상 설명")
    parser.add_argument("--reference", default=None, metavar="PNG", help="Retro Diffusion Pro에 줄 참고 그림(같은 모습을 지키게)")
    parser.add_argument("--cut", metavar="ID=번호", help="시트 후보를 물건마다 잘라 <id>_<번호>-<물건>.png로 둔다")
    parser.add_argument("--metas", action="store_true", help="넣은 그림의 .meta를 모두 다시 쓴다(guid는 지킨다)")
    args = parser.parse_args()

    if args.metas:
        rewrite_metas()
        return
    if args.pick:
        pick(args.provider, args.pick)
        return
    if args.outpaint:
        outpaint(args.outpaint, args.expand, args.prompt, args.seed, args.yes)
        return
    if args.cut:
        cut(args.cut)
        return

    known = list(SPRITES) + list(TILES) + list(SHEETS)
    unknown = [i for i in args.ids if i not in known]
    if unknown:
        raise SystemExit(f"모르는 id: {unknown}. 있는 것: {known}")
    ids = args.ids or known
    if args.reference and not os.path.exists(args.reference):
        raise SystemExit(f"참고 그림이 없다: {args.reference}")

    if args.provider == "pixellab":
        if args.reference or any(i in SHEETS for i in ids):
            raise SystemExit("PixelLab으로는 참고 그림·시트를 쓰지 않는다.")
        can_run = pixellab_cost(ids, args.count)
    else:
        can_run = rd_cost(ids, args.count, args.style, args.reference)

    if not args.yes:
        print("값만 봤습니다. 뽑으려면 --yes를 붙이세요.")
        return
    if not can_run:
        raise SystemExit("뽑지 않았습니다.")

    for asset_id in ids:
        entry = SPRITES.get(asset_id) or TILES.get(asset_id) or SHEETS[asset_id]
        print(f"{asset_id} ({entry[1]}, {entry[2]}px)")
        if args.provider == "pixellab":
            images = pixellab_generate(asset_id, args.count, args.seed)
            note = {"provider": "pixellab", "detail": recipes.PIXELLAB["detail"], "prompt": entry[-1]}
        else:
            style = style_for(asset_id, args.style)
            images, extra = rd_generate(asset_id, args.count, style, args.seed, args.reference)
            note = {"provider": "retrodiffusion", "style": style, "size": entry[2], "prompt": entry[-1], "seed": args.seed}
            if args.reference:
                note["reference"] = os.path.relpath(os.path.abspath(args.reference), ROOT)
            if extra:
                note["downloadable_data"] = extra
        save_candidates(args.provider, asset_id, images, note)


if __name__ == "__main__":
    main()

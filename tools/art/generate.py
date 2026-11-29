"""AI로 스프라이트 후보를 뽑고, 고른 것을 Assets/Art/Resources/Art/<id>.png로 넣는다.

    python3 tools/art/generate.py                         # 전부: 값과 잔액만 본다(청구 없음)
    python3 tools/art/generate.py drone player --count 2 --yes   # 후보 2장씩 뽑는다
    python3 tools/art/generate.py mini_cleaner --style rd_pro__topdown --yes   # 스타일을 바꿔 본다
    python3 tools/art/generate.py --outpaint robot_dog=1 --expand right=24 --yes   # 잘린 쪽을 넓혀 그린다
    python3 tools/art/generate.py --pick drone=1 player=0        # 후보를 골라 게임에 넣는다
    python3 tools/art/generate.py --provider pixellab drone --yes

생성은 돈(또는 체험 횟수)이 든다. --yes 없이 돌리면 값만 보여 주고 끝난다.
스타일은 recipes.RETRO_DIFFUSION의 "styles"(그림마다)나 "style"(나머지)을 따르고, --style이 둘 다 덮는다.
후보는 tools/art/out/<제공자>/<id>_<번호>.png로 쌓이고(git에 안 올린다), 번호는 이어서 붙는다.
고를 때 투명 바깥을 잘라 정사각형으로 맞추고(타일은 그대로), 점 필터·압축 없음 .meta를 쓴다. 픽셀은 늘이거나 줄이지 않는다.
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

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import recipes  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "tools", "art", "out")
ASSET_DIR = os.path.join(ROOT, "Assets", "Art", "Resources", "Art")
PROVIDERS = ("retrodiffusion", "pixellab")

SPRITES = {a[0]: a for a in recipes.ASSETS}
TILES = {t[0]: t for t in recipes.TILES}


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


def style_for(asset_id, override):
    if asset_id in TILES:
        return recipes.RETRO_DIFFUSION["tile_style"]
    return override or recipes.RETRO_DIFFUSION["styles"].get(asset_id, recipes.RETRO_DIFFUSION["style"])


# ---------- Retro Diffusion ----------

def rd_headers():
    key = os.environ.get("RETRO_DIFFUSION_API_KEY")
    if not key:
        raise SystemExit("RETRO_DIFFUSION_API_KEY가 없습니다.")
    return {"X-RD-Token": key}


def rd_body(asset_id, count, style, seed):
    if asset_id in TILES:
        _, _, size, subject = TILES[asset_id]
        body = {"prompt": subject, "prompt_style": style,
                "width": size, "height": size, "num_images": count, "tile_x": True, "tile_y": True}
    else:
        _, _, size, subject = SPRITES[asset_id]
        body = {"prompt": subject, "prompt_style": style, "width": size, "height": size,
                "num_images": count, "remove_bg": True, "input_palette": palette_png_base64()}
    if seed is not None:
        body["seed"] = seed
    return body


def rd_balance_line():
    credits = http("GET", recipes.RETRO_DIFFUSION["endpoint"] + "/credits", rd_headers())
    return f"잔액 ${credits.get('balance', 0):.2f} (웹 전용 크레딧 {credits.get('credits')})"


def rd_cost(ids, count, override):
    total = 0.0
    blocked = False
    by_style = {}
    for asset_id in ids:
        style = style_for(asset_id, override)
        r = http("POST", recipes.RETRO_DIFFUSION["endpoint"], rd_headers(), dict(rd_body(asset_id, count, style, None), check_cost=True))
        total += r.get("balance_cost", 0.0)
        blocked |= r.get("would_use") == "blocked"
        by_style.setdefault(style, []).append(asset_id)
    styles = ", ".join(f"{s}({len(v)})" for s, v in by_style.items())
    print(f"Retro Diffusion {styles}: {len(ids)}종 × {count}장 = ${total:.2f}. {rd_balance_line()}")
    if blocked:
        print("  → 잔액이 모자라 지금은 뽑을 수 없습니다. API는 미리 넣은 달러 잔액만 쓴다(웹의 무료 크레딧은 못 쓴다).")
    return not blocked


def rd_generate(asset_id, count, style, seed):
    headers = dict(rd_headers(), **{"Idempotency-Key": f"tl-{asset_id}-{uuid.uuid4().hex}"})
    r = http("POST", recipes.RETRO_DIFFUSION["endpoint"], headers, rd_body(asset_id, count, style, seed))
    task = r["task_id"]
    for _ in range(200):
        time.sleep(3)
        t = http("GET", f"{recipes.RETRO_DIFFUSION['endpoint']}/tasks/{task}", rd_headers())
        status = t.get("status")
        if status in ("completed", "succeeded"):
            result = t.get("result") or {}
            print(f"  {asset_id}: 청구 ${result.get('balance_cost', '?')}, 남은 잔액 ${result.get('remaining_balance', '?')}")
            return [base64.b64decode(b) for b in result.get("base64_images", [])]
        if status in ("failed", "error", "cancelled"):
            # 실패한 요청은 Retro Diffusion이 돌려준다. 나머지 그림은 이어서 뽑는다.
            print(f"  {asset_id}: 실패(청구 취소됨) {t.get('error')}")
            return []
    print(f"  {asset_id}: 시간 초과(task {task}). 나중에 GET /v2/inferences/tasks/{task}로 받을 수 있다.")
    return []


# ---------- 넓혀 그리기(outpainting, 장당 $0.12) ----------

def parse_choice(choice):
    if "=" not in choice:
        raise SystemExit(f"id=번호 꼴이어야 한다: {choice}")
    asset_id, number = choice.split("=", 1)
    if asset_id not in SPRITES and asset_id not in TILES:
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
    if asset_id in TILES:
        raise SystemExit("타일은 넓히지 않는다.")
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


META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
  isReadable: 0
  textureType: 8
  textureShape: 1
  spriteMode: 1
  spritePixelsToUnits: {ppu}
  spritePivot: {{x: 0.5, y: 0.5}}
  spriteMeshType: {mesh}
  alphaUsage: 1
  alphaIsTransparency: 1
  npotScale: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: {wrap}
    wrapV: {wrap}
    wrapW: {wrap}
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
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


def install(asset_id, source_path):
    is_tile = asset_id in TILES
    image = Image.open(source_path).convert("RGBA")
    if not is_tile:
        image = tidy(image)

    os.makedirs(ASSET_DIR, exist_ok=True)
    ensure_folder_meta(ASSET_DIR)
    target = os.path.join(ASSET_DIR, asset_id + ".png")
    image.save(target)

    meta = target + ".meta"
    guid = uuid.uuid4().hex
    if os.path.exists(meta):
        for line in open(meta):
            if line.startswith("guid:"):
                guid = line.split(":", 1)[1].strip()
    with open(meta, "w") as f:
        f.write(META_TEMPLATE.format(guid=guid, ppu=image.width, mesh=0 if is_tile else 1, wrap=0 if is_tile else 1))
    print(f"  → {os.path.relpath(target, ROOT)} ({image.width}×{image.height}) ← {os.path.relpath(source_path, ROOT)}")


def pick(provider, choices):
    for choice in choices:
        asset_id, number = parse_choice(choice)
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
    args = parser.parse_args()

    if args.pick:
        pick(args.provider, args.pick)
        return
    if args.outpaint:
        outpaint(args.outpaint, args.expand, args.prompt, args.seed, args.yes)
        return

    known = list(SPRITES) + list(TILES)
    unknown = [i for i in args.ids if i not in known]
    if unknown:
        raise SystemExit(f"모르는 id: {unknown}. 있는 것: {known}")
    ids = args.ids or known

    if args.provider == "pixellab":
        can_run = pixellab_cost(ids, args.count)
    else:
        can_run = rd_cost(ids, args.count, args.style)

    if not args.yes:
        print("값만 봤습니다. 뽑으려면 --yes를 붙이세요.")
        return
    if not can_run:
        raise SystemExit("뽑지 않았습니다.")

    for asset_id in ids:
        entry = SPRITES.get(asset_id) or TILES[asset_id]
        print(f"{asset_id} ({entry[1]}, {entry[2]}px)")
        if args.provider == "pixellab":
            images = pixellab_generate(asset_id, args.count, args.seed)
            note = {"provider": "pixellab", "detail": recipes.PIXELLAB["detail"], "prompt": entry[3]}
        else:
            style = style_for(asset_id, args.style)
            images = rd_generate(asset_id, args.count, style, args.seed)
            note = {"provider": "retrodiffusion", "style": style, "prompt": entry[3], "seed": args.seed}
        save_candidates(args.provider, asset_id, images, note)


if __name__ == "__main__":
    main()

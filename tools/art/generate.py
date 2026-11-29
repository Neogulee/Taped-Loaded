"""AI로 스프라이트를 뽑아 Assets/Art/Resources/Art/<제공자>/<id>.png로 넣는다.

    python3 tools/art/generate.py pixellab               # 값과 잔액만 보여 준다(청구 없음)
    python3 tools/art/generate.py pixellab --yes         # 실제로 뽑는다
    python3 tools/art/generate.py retrodiffusion drone player --yes
    python3 tools/art/generate.py retrodiffusion --style rd_pro__topdown

생성은 돈(또는 체험 횟수)이 든다. --yes 없이 돌리면 값만 보여 주고 끝난다.
받은 원본은 tools/art/out/<제공자>/에 남긴다(git에 안 올린다).
게임에 넣는 그림은 투명 바깥을 잘라 정사각형으로 맞춘 것이고, 픽셀은 늘이거나 줄이지 않는다.
"""

import argparse
import base64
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
PROVIDERS = ("pixellab", "retrodiffusion")


def http(method, url, headers, body=None, timeout=180):
    data = json.dumps(body).encode() if body is not None else None
    request = urllib.request.Request(url, data=data, method=method, headers=dict(headers, **{"Content-Type": "application/json"}))
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            return json.loads(response.read().decode())
    except urllib.error.HTTPError as e:
        raise SystemExit(f"{method} {url} → HTTP {e.code}: {e.read().decode()[:500]}")


def prompt_of(subject):
    return f"{subject}, {recipes.STYLE}"


# ---------- PixelLab ----------

def pixellab_headers():
    key = os.environ.get("PIXELLAB_API_KEY")
    if not key:
        raise SystemExit("PIXELLAB_API_KEY가 없습니다.")
    return {"Authorization": "Bearer " + key}


def pixellab_balance():
    b = http("GET", "https://api.pixellab.ai/v2/balance", pixellab_headers())
    sub = b.get("subscription") or {}
    return f"${b['credits'].get('usd', 0):.2f}, 생성 횟수 {sub.get('generations')}/{sub.get('total')} ({sub.get('status')})"


def pixellab_cost(assets):
    # pixen은 미리 값을 묻는 API가 없다. 재 보니 그림 한 장에 생성 1회(구독·체험) 또는 약 $0.01~0.02다.
    print(f"PixelLab pixen: {len(assets)}장 ≈ 생성 {len(assets)}회. 잔액: {pixellab_balance()}")


def pixellab_generate(asset_id, size, subject):
    cfg = recipes.PIXELLAB
    body = {
        "description": prompt_of(subject),
        "image_size": {"width": size, "height": size},
        "view": cfg["view"],
        "outline": cfg["outline"],
        "detail": cfg["detail"],
        "no_background": True,
        "seed": recipes.SEED,
    }
    r = http("POST", cfg["endpoint"], pixellab_headers(), body)
    print(f"  {asset_id}: 사용 {r.get('usage')}")
    return [base64.b64decode(r["image"]["base64"].split(",")[-1])]


# ---------- Retro Diffusion ----------

def rd_headers():
    key = os.environ.get("RETRO_DIFFUSION_API_KEY")
    if not key:
        raise SystemExit("RETRO_DIFFUSION_API_KEY가 없습니다.")
    return {"X-RD-Token": key}


def rd_body(size, subject, style):
    return {
        "prompt": subject,
        "prompt_style": style,
        "width": size,
        "height": size,
        "num_images": 1,
        "remove_bg": True,
        "seed": recipes.SEED,
    }


def rd_cost(assets, style):
    total = 0.0
    blocked = False
    for asset_id, _, size, subject in assets:
        r = http("POST", recipes.RETRO_DIFFUSION["endpoint"], rd_headers(), dict(rd_body(size, subject, style), check_cost=True))
        total += r.get("balance_cost", 0.0)
        blocked |= r.get("would_use") == "blocked"
    credits = http("GET", recipes.RETRO_DIFFUSION["endpoint"] + "/credits", rd_headers())
    print(f"Retro Diffusion {style}: {len(assets)}장 ${total:.2f}. 잔액 ${credits.get('balance', 0):.2f}"
          f" (웹 전용 크레딧 {credits.get('credits')})")
    if blocked:
        print("  → 잔액이 모자라 지금은 뽑을 수 없습니다. API는 미리 낸 달러 잔액만 쓴다(웹의 무료 크레딧은 못 쓴다).")
    return not blocked


def rd_generate(asset_id, size, subject, style):
    headers = dict(rd_headers(), **{"Idempotency-Key": f"tl-{asset_id}-{style}-{recipes.SEED}-{uuid.uuid4().hex[:8]}"})
    r = http("POST", recipes.RETRO_DIFFUSION["endpoint"], headers, rd_body(size, subject, style))
    task = r["task_id"]
    for _ in range(120):
        time.sleep(3)
        t = http("GET", f"{recipes.RETRO_DIFFUSION['endpoint']}/tasks/{task}", rd_headers())
        status = t.get("status")
        if status in ("completed", "succeeded"):
            result = t.get("result") or {}
            print(f"  {asset_id}: 청구 ${result.get('balance_cost', '?')}")
            return [base64.b64decode(b) for b in result.get("base64_images", [])]
        if status in ("failed", "error", "cancelled"):
            raise SystemExit(f"  {asset_id}: 실패 {t.get('error')}")
    raise SystemExit(f"  {asset_id}: 시간 초과(task {task})")


# ---------- 다듬기와 저장 ----------

def tidy(png_bytes):
    """반투명을 0/255로 끊고, 투명 바깥을 잘라 정사각형 가운데에 둔다."""
    image = Image.open(io.BytesIO(png_bytes)).convert("RGBA")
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
  alphaUsage: 1
  alphaIsTransparency: 1
  npotScale: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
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


def save(provider, asset_id, images):
    raw_dir = os.path.join(OUT, provider)
    os.makedirs(raw_dir, exist_ok=True)
    for i, data in enumerate(images):
        with open(os.path.join(raw_dir, f"{asset_id}_{i}.png"), "wb") as f:
            f.write(data)

    target_dir = os.path.join(ASSET_DIR, provider)
    os.makedirs(target_dir, exist_ok=True)
    ensure_folder_meta(target_dir)
    image = tidy(images[0])
    target = os.path.join(target_dir, asset_id + ".png")
    image.save(target)

    meta = target + ".meta"
    guid = uuid.uuid4().hex
    if os.path.exists(meta):
        for line in open(meta):
            if line.startswith("guid:"):
                guid = line.split(":", 1)[1].strip()
    with open(meta, "w") as f:
        f.write(META_TEMPLATE.format(guid=guid, ppu=image.width))

    # 눈으로 보기 쉽게 8배로 키운 판.
    image.resize((image.width * 8, image.height * 8), Image.NEAREST).save(os.path.join(raw_dir, asset_id + "_x8.png"))
    print(f"  → {os.path.relpath(target, ROOT)} ({image.width}×{image.height})")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("provider", choices=PROVIDERS)
    parser.add_argument("ids", nargs="*", help="뽑을 그림 id. 비우면 전부")
    parser.add_argument("--yes", action="store_true", help="값을 본 뒤 실제로 뽑는다")
    parser.add_argument("--style", default=recipes.RETRO_DIFFUSION["style"], help="Retro Diffusion 스타일")
    args = parser.parse_args()

    known = {a[0] for a in recipes.ASSETS}
    unknown = [i for i in args.ids if i not in known]
    if unknown:
        raise SystemExit(f"모르는 id: {unknown}. 있는 것: {sorted(known)}")
    assets = [a for a in recipes.ASSETS if not args.ids or a[0] in args.ids]

    if args.provider == "pixellab":
        pixellab_cost(assets)
        can_run = True
    else:
        can_run = rd_cost(assets, args.style)

    if not args.yes:
        print("값만 봤습니다. 뽑으려면 --yes를 붙이세요.")
        return
    if not can_run:
        raise SystemExit("뽑지 않았습니다.")

    for asset_id, label, size, subject in assets:
        print(f"{asset_id} ({label}, {size}px)")
        if args.provider == "pixellab":
            images = pixellab_generate(asset_id, size, subject)
        else:
            images = rd_generate(asset_id, size, subject, args.style)
        save(args.provider, asset_id, images)

    if args.provider == "pixellab":
        print("잔액:", pixellab_balance())


if __name__ == "__main__":
    main()

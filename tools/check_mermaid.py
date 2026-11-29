#!/usr/bin/env python3
"""설계 문서(docs/ooad/*.md)와 README.md의 Mermaid 다이어그램이 그려지는지 본다.

Mermaid CLI(mmdc)로 블록마다 SVG를 그려 보고, 실패한 블록만 알려 준다. 모두 그려지면 0, 아니면 1로 끝난다.

    python3 tools/check_mermaid.py
    python3 tools/check_mermaid.py --png 04-design 4   # 04-design.md의 다섯 번째 블록을 PNG로 그려 눈으로 본다

mmdc는 PATH, ~/.npm-global/bin, 환경 변수 MMDC 순서로 찾는다. 없으면 `npm i -g @mermaid-js/mermaid-cli`로 설치한다.
"""
import argparse
import json
import os
import pathlib
import re
import shutil
import subprocess
import sys
import tempfile

HERE = pathlib.Path(__file__).resolve().parent
REPO = HERE.parent
BLOCK = re.compile(r"```mermaid\n(.*?)```", re.S)


def find_mmdc():
    candidates = [os.environ.get("MMDC"), shutil.which("mmdc"), str(pathlib.Path.home() / ".npm-global/bin/mmdc")]
    for candidate in candidates:
        if candidate and pathlib.Path(candidate).exists():
            return candidate
    return None


def blocks():
    files = sorted((REPO / "docs" / "ooad").glob("*.md")) + [REPO / "README.md"]
    for path in files:
        for index, match in enumerate(BLOCK.finditer(path.read_text(encoding="utf-8"))):
            yield path, index, match.group(1)


def render(mmdc, source, out, config, extra=()):
    with tempfile.NamedTemporaryFile("w", suffix=".mmd", delete=False, encoding="utf-8") as f:
        f.write(source)
        src = f.name
    try:
        result = subprocess.run([mmdc, "-q", "-p", config, "-i", src, "-o", out, *extra],
                                capture_output=True, text=True, timeout=120)
        return result.returncode == 0, (result.stderr or result.stdout).strip()
    finally:
        os.unlink(src)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--png", nargs=2, metavar=("문서", "번호"), help="그 문서의 n번째(0부터) 블록을 tools/out/에 PNG로 그린다")
    args = parser.parse_args()

    mmdc = find_mmdc()
    if mmdc is None:
        print("mmdc를 찾지 못했어요. `npm i -g @mermaid-js/mermaid-cli`로 설치하거나 MMDC에 경로를 넣어 주세요.")
        return 2

    work = pathlib.Path(tempfile.mkdtemp(prefix="mermaid-"))
    config = work / "puppeteer.json"
    config.write_text(json.dumps({"args": ["--no-sandbox", "--disable-setuid-sandbox"]}), encoding="utf-8")

    if args.png:
        stem, number = args.png[0].removesuffix(".md"), int(args.png[1])
        for path, index, source in blocks():
            if path.stem == stem and index == number:
                out_dir = HERE / "out"
                out_dir.mkdir(exist_ok=True)
                out = out_dir / f"{stem}_{index:02d}.png"
                ok, message = render(mmdc, source, str(out), str(config), ("-w", "1600", "-b", "white"))
                print(out if ok else message)
                return 0 if ok else 1
        print("그런 블록이 없어요.")
        return 1

    failed = 0
    total = 0
    for path, index, source in blocks():
        total += 1
        ok, message = render(mmdc, source, str(work / f"{path.stem}_{index:02d}.svg"), str(config))
        if not ok:
            failed += 1
            first = message.splitlines()[0] if message else "(메시지 없음)"
            print(f"실패: {path.relative_to(REPO)} {index}번째 블록: {first}")
    print(f"Mermaid 블록 {total}개 중 실패 {failed}개.")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())

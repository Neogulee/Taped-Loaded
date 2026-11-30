#!/usr/bin/env python3
"""파일 내용을 GitHub Actions notice 주석으로 남긴다(.github/workflows/ci.yml의 balance 작업).

    python3 tools/ci/notice_file.py "부품 밸런스 측정" ci/out/balance.md

주석은 Checks API로 읽을 수 있어서(tools/ci/status.py) Actions 로그를 못 읽는 곳에서도 결과 표를 받는다.
한 주석은 4KB 남짓에서 잘리므로 줄 단위로 나눠 "제목 (1/3)"처럼 남긴다. tools/ci/status.py --save로 순서대로 다시 붙인다.
"""
import sys

LIMIT = 3500  # 바이트. 주석 하나가 4KB 남짓에서 잘린다(한글은 한 글자에 3바이트)


def escape(text):
    return text.replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")


def main(title, path):
    with open(path, encoding="utf-8") as f:
        lines = f.read().rstrip("\n").split("\n")
    chunks, current = [], []
    for line in lines:
        if current and sum(len(l.encode('utf-8')) + 1 for l in current) + len(line.encode('utf-8')) > LIMIT:
            chunks.append(current)
            current = []
        current.append(line)
    chunks.append(current)
    for i, chunk in enumerate(chunks, 1):
        name = title if len(chunks) == 1 else f"{title} ({i}/{len(chunks)})"
        print(f"::notice title={escape(name)}::{escape(chr(10).join(chunk))}")
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 3:
        print(__doc__)
        sys.exit(2)
    sys.exit(main(sys.argv[1], sys.argv[2]))

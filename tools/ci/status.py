#!/usr/bin/env python3
"""푸시한 커밋의 CI 결과를 기다렸다가 보여 준다(.github/workflows/ci.yml).

    python3 tools/ci/status.py            # 지금 HEAD 커밋
    python3 tools/ci/status.py <sha>      # 그 커밋
    python3 tools/ci/status.py --no-wait  # 기다리지 않고 지금 상태만
    python3 tools/ci/status.py --save "부품 밸런스 측정" docs/balance-measure.md
                                          # 그 제목의 notice 조각들을 순서대로 붙여 파일로(화면에는 안 찍는다)

gh CLI로 Checks API(커밋의 check-run과 그 주석)를 읽는다. 이 작업 환경의 프록시는 Actions API(실행 로그)를 막아 두어서
로그 대신 워크플로가 남긴 주석을 본다: 테스트 개수(notice), 실패한 테스트(이름·메시지·파일 줄), 컴파일 오류(파일:줄), 정적 점검 새 지적.
끝나면 성공 0, 실패 1, 시간 초과나 못 읽음 2로 끝난다.
"""
import argparse
import json
import re
import subprocess
import sys
import time

REPO = "Neogulee/Taped-Loaded"
POLL_SECONDS = 15
TIMEOUT_SECONDS = 600


def gh(path):
    result = subprocess.run(["gh", "api", path], capture_output=True, text=True, encoding="utf-8")
    if result.returncode != 0:
        raise RuntimeError(result.stderr.strip() or result.stdout.strip())
    return json.loads(result.stdout)


def head_sha():
    return subprocess.run(["git", "rev-parse", "HEAD"], capture_output=True, text=True, check=True).stdout.strip()


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("sha", nargs="?", help="커밋(기본: HEAD)")
    parser.add_argument("--no-wait", action="store_true", help="끝나기를 기다리지 않는다")
    parser.add_argument("--save", nargs=2, metavar=("TITLE", "PATH"), help="이 제목의 notice를 순서대로 붙여 파일로 쓴다")
    args = parser.parse_args()
    sha = args.sha or head_sha()

    deadline = time.time() + TIMEOUT_SECONDS
    runs = []
    while True:
        try:
            runs = gh(f"repos/{REPO}/commits/{sha}/check-runs")["check_runs"]
        except RuntimeError as error:
            print(f"CI 결과를 못 읽었어요: {error}")
            return 2
        done = runs and all(run["status"] == "completed" for run in runs)
        if done or args.no_wait:
            break
        if time.time() > deadline:
            print(f"{TIMEOUT_SECONDS}초 안에 끝나지 않았어요. 나중에 다시 보세요: python3 tools/ci/status.py {sha[:7]}")
            return 2
        state = ", ".join(f"{run['name']}: {run['status']}" for run in runs) or "아직 시작 안 함"
        print(f"기다리는 중… ({state})", flush=True)
        time.sleep(POLL_SECONDS)

    if not runs:
        print(f"{sha[:7]}에 CI 실행이 없어요(푸시했는지, 워크플로가 있는 브랜치인지 보세요).")
        return 2

    saved = []  # (순번, 내용)
    ok = True
    for run in runs:
        conclusion = run["conclusion"] or run["status"]
        ok &= conclusion in ("success", "skipped", "neutral")
        print(f"\n■ {run['name']}: {conclusion}  ({sha[:7]})")
        for note in gh(f"repos/{REPO}/check-runs/{run['id']}/annotations"):
            message = note["message"]
            if message.startswith("Process completed with exit code") or "Node.js" in message:
                continue
            title_text = note.get("title") or ""
            if args.save and re.fullmatch(re.escape(args.save[0]) + r"( \((\d+)/\d+\))?", title_text):
                part = re.search(r"\((\d+)/\d+\)$", title_text)
                saved.append((int(part.group(1)) if part else 1, message))
                continue
            where = f"{note['path']}:{note['start_line']} " if note["path"] and not note["path"].startswith(".github") else ""
            title = f"[{note['title']}] " if note.get("title") else ""
            print(f"  {note['annotation_level']}: {title}{where}{message}")
    if args.save:
        if not saved:
            print(f"\n'{args.save[0]}' notice가 없어요.")
            return 2
        with open(args.save[1], "w", encoding="utf-8") as f:
            f.write("\n".join(message for _, message in sorted(saved)) + "\n")
        print(f"\n'{args.save[0]}' {len(saved)}조각 → {args.save[1]}")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())

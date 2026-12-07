#!/usr/bin/env python3
"""main에 올리기 전에, 내 커밋이 남의 변경을 지우지 않는지 본다(CLAUDE.md "main에 올리는 법").

    python3 tools/git/push_check.py              # git fetch 뒤 origin/main..HEAD를 본다(푸시 직전에)
    python3 tools/git/push_check.py --no-fetch   # fetch 없이
    python3 tools/git/push_check.py --range A..B # 이미 올라간 커밋 묶음을 본다(CI가 쓴다: 푸시 전 main..푸시 후 main)

보는 것:
1. 최신 main이 내 HEAD의 조상인가. 아니면 main이 그 사이 바뀐 것이니 `git rebase origin/main`부터 한다.
2. 내 커밋 묶음이 지우는 줄 가운데, 바로 앞 커밋들(묶음 시작 전 --lookback개)이 새로 넣은 줄이 있는가.
   2026-12-07 사고(6fc95e3 → 507479c, 507479c·fc66c58 → 979ad5f)가 정확히 이 모양이었다. 묵은 작업 폴더의 파일을 통째로
   새 커밋으로 올리면, 부모는 최신 main이라 1은 통과하지만 그 사이 남이 넣은 줄이 지워진다.
   일부러 고친 줄도 걸리므로(남이 넣은 줄을 내가 고쳤을 때) 실패가 아니라 "이게 내 뜻이 맞나" 목록이다.
   묶음 안의 커밋이 스스로 넣었다 지운 줄은 세지 않는다.
3. 앞 커밋들이 새로 만든 파일을 내 묶음이 지우는가.

끝나면: 문제 없음 0, 2·3이 있음 1, 1(main이 앞서 있음) 2. --warn-only면 늘 0으로 끝나고 GitHub 주석(::warning)으로 남긴다.
"""
import argparse
import signal
import subprocess
import sys
from collections import Counter


def git(*args, check=True):
    result = subprocess.run(["git", *args], capture_output=True, text=True)
    if check and result.returncode != 0:
        sys.stderr.write(result.stderr)
        raise SystemExit(f"git {' '.join(args)} 실패")
    return result.stdout


def changed_lines(a, b):
    """a..b 차이에서 파일마다 지운 줄과 넣은 줄(앞뒤 공백 무시, 빈 줄과 아주 짧은 줄은 뺀다)."""
    removed, added = {}, {}
    current = None
    for line in git("diff", "--no-color", "--no-renames", "-U0", a, b).splitlines():
        if line.startswith("+++ "):
            path = line[4:]
            current = path[2:] if path.startswith("b/") else path
            if current == "/dev/null":
                current = None
            continue
        if line.startswith("--- "):
            path = line[4:]
            if path != "/dev/null":
                current = path[2:] if path.startswith("a/") else path
            continue
        if current is None or line.startswith("@@"):
            continue
        text = line[1:].strip()
        if len(text) < 4 or text in ("{", "}", "};", "<summary>", "/// </summary>", "/// <summary>"):
            continue
        if line.startswith("-"):
            removed.setdefault(current, Counter())[text] += 1
        elif line.startswith("+"):
            added.setdefault(current, Counter())[text] += 1
    return removed, added


def status_of(a, b):
    """a..b에서 새로 생긴 파일(A)과 지운 파일(D)."""
    created, deleted = set(), set()
    for line in git("diff", "--name-status", "--no-renames", a, b).splitlines():
        parts = line.split("\t")
        if len(parts) < 2:
            continue
        if parts[0] == "A":
            created.add(parts[1])
        elif parts[0] == "D":
            deleted.add(parts[1])
    return created, deleted


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--range", help="A..B. 주지 않으면 origin/main..HEAD")
    parser.add_argument("--no-fetch", action="store_true")
    parser.add_argument("--lookback", type=int, default=8, help="묶음 앞의 몇 커밋이 넣은 줄을 지키나(기본 8)")
    parser.add_argument("--warn-only", action="store_true", help="CI용: 늘 0으로 끝나고 ::warning 주석을 남긴다")
    args = parser.parse_args()

    if args.range:
        base, head = args.range.split("..", 1)
    else:
        if not args.no_fetch:
            subprocess.run(["git", "fetch", "-q", "origin", "main"], check=False)
        base, head = "origin/main", "HEAD"
        ancestor = subprocess.run(["git", "merge-base", "--is-ancestor", base, head]).returncode == 0
        if not ancestor:
            ahead = git("log", "--oneline", f"{head}..{base}").strip()
            print("main이 그 사이 바뀌었다. 먼저 `git rebase origin/main`으로 내 커밋만 위에 얹는다:")
            print(ahead)
            return 0 if args.warn_only else 2

    mine = git("log", "--format=%h %s", f"{base}..{head}").strip()
    if not mine:
        print(f"{base}..{head}에 올릴 커밋이 없다.")
        return 0

    # 묶음 앞 커밋들: base에서 거슬러 lookback개. 얕은 클론이면 있는 만큼만.
    history = git("rev-list", f"--max-count={args.lookback + 1}", base, check=False).split()
    if len(history) < 2:
        print("앞 커밋 기록이 없어 2·3을 못 본다(얕은 클론이면 git fetch --depth=20 origin main).")
        return 0
    before = history[-1]

    theirs_removed, theirs_added = changed_lines(before, base)
    mine_removed, mine_added = changed_lines(base, head)
    theirs_created, _ = status_of(before, base)
    _, mine_deleted = status_of(base, head)

    problems = []
    for path, lines in mine_removed.items():
        if path not in theirs_added:
            continue
        hit = []
        for text, n in lines.items():
            # 내가 같은 줄을 다시 넣었으면(옮기기·들여쓰기) 지운 것으로 치지 않는다.
            gone = min(n, theirs_added[path][text]) - mine_added.get(path, Counter())[text]
            if gone > 0:
                hit.append(text)
        if hit:
            problems.append((path, hit))

    deleted = sorted(p for p in mine_deleted if p in theirs_created)

    if not problems and not deleted:
        print(f"좋다: {base}..{head}({len(mine.splitlines())}커밋)가 앞 {len(history) - 1}커밋이 넣은 줄을 지우지 않는다.")
        return 0

    commits = git("log", "--format=%h %s", f"{before}..{base}").strip()
    print(f"{base}..{head}가 앞 커밋들이 넣은 것을 지운다. 일부러 고친 것이 아니면 그 내용을 되살린다.")
    print(f"\n내 커밋:\n{mine}\n\n앞 커밋({before[:7]}..{base}):\n{commits}\n")
    for path in deleted:
        print(f"- 파일을 지움: {path}")
        if args.warn_only:
            print(f"::warning file={path},title=main 덮어쓰기?::앞 커밋이 만든 파일을 이 푸시가 지웠다")
    for path, hit in problems:
        print(f"- {path}: 앞 커밋이 넣은 줄 {len(hit)}개를 지움")
        for text in hit[:5]:
            print(f"    {text[:110]}")
        if len(hit) > 5:
            print(f"    … {len(hit) - 5}줄 더")
        if args.warn_only:
            sample = hit[0][:120].replace("%", "%25")
            print(f"::warning file={path},title=main 덮어쓰기?::앞 커밋이 넣은 줄 {len(hit)}개를 이 푸시가 지웠다. 예: {sample}")
    return 0 if args.warn_only else 1


if __name__ == "__main__":
    signal.signal(signal.SIGPIPE, signal.SIG_DFL)  # | head로 잘라 볼 때 BrokenPipeError 없이
    sys.exit(main())

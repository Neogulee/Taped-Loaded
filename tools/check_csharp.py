#!/usr/bin/env python3
"""C# 정적 점검 묶음. C# 컴파일러가 없는 환경에서 Unity 코드를 고친 뒤에 돌린다.

세 점검(tools/csharp/)을 Assets에 돌리고, 이미 알고 있는 오탐(tools/csharp/baseline.txt)을 뺀
새 지적만 보여 준다. 새 지적이 없으면 0, 있으면 1로 끝난다.

    python3 tools/check_csharp.py            # 새 지적만
    python3 tools/check_csharp.py --all      # 오탐까지 전부
    python3 tools/check_csharp.py --update   # 지금 지적을 모두 오탐으로 기록(새 지적이 오탐임을 확인한 뒤에만)

점검은 어림이다. 통과해도 컴파일이 된다는 보장은 없고, 실제 컴파일과 테스트는 Unity에서 한다.
"""
import argparse
import pathlib
import re
import subprocess
import sys

HERE = pathlib.Path(__file__).resolve().parent
REPO = HERE.parent
CHECKERS = ("cscheck.py", "usingcheck.py", "aritycheck.py")
BASELINE = HERE / "csharp" / "baseline.txt"


def normalize(line):
    """줄 번호를 뺀다. 코드가 위아래로 밀려도 같은 오탐은 같은 줄로 보이게."""
    line = re.sub(r": line \d+:", ":", line)
    line = re.sub(r"(\.cs):\d+ ", r"\1 ", line)
    return line.strip()


def run_checkers():
    findings = []
    for name in CHECKERS:
        result = subprocess.run(
            [sys.executable, str(HERE / "csharp" / name), str(REPO / "Assets")],
            capture_output=True, text=True, encoding="utf-8")
        if result.returncode != 0:
            sys.stderr.write(f"{name}가 실패했어요:\n{result.stderr}")
            sys.exit(2)
        findings += [line for line in result.stdout.splitlines() if line.startswith("[")]
    return findings


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--all", action="store_true", help="알려진 오탐까지 모두 보여 준다")
    parser.add_argument("--update", action="store_true", help="지금 지적을 모두 오탐으로 기록한다")
    args = parser.parse_args()

    findings = run_checkers()
    if args.update:
        BASELINE.write_text("\n".join(sorted({normalize(f) for f in findings})) + "\n", encoding="utf-8")
        print(f"오탐 목록을 새로 썼어요: {len(findings)}개 → {BASELINE.relative_to(REPO)}")
        return 0

    known = set()
    if BASELINE.exists():
        known = {line.strip() for line in BASELINE.read_text(encoding="utf-8").splitlines() if line.strip()}

    new = [f for f in findings if normalize(f) not in known]
    shown = findings if args.all else new
    for line in shown:
        print(line)

    gone = known - {normalize(f) for f in findings}
    print(f"\n지적 {len(findings)}개 중 새것 {len(new)}개, 알려진 오탐 {len(findings) - len(new)}개."
          + (f" 오탐 목록에서 사라진 것 {len(gone)}개(--update로 정리)." if gone else ""))
    if new:
        print("새 지적은 하나씩 보고 진짜 문제면 고치고, 오탐이면 tools/README.md의 오탐 유형을 보고 --update 한다.")
    return 1 if new else 0


if __name__ == "__main__":
    sys.exit(main())

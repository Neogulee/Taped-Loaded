#!/usr/bin/env python3
"""dotnet test가 남긴 .trx를 읽어 GitHub Actions 주석(annotation)으로 바꾼다(.github/workflows/ci.yml).

    python3 tools/ci/trx_annotations.py ci/out/test/results.trx

- 통과·실패·건너뜀 수를 ::notice 한 줄로 남긴다.
- 실패한 테스트마다 ::error 한 줄(이름과 메시지 첫 몇 줄)을 남긴다. GitHub는 한 단계에 오류 주석을 10개까지만 보여 주므로
  앞의 10개만 남기고 나머지는 개수만 적는다.
주석은 Checks API(커밋의 check-run annotations)로도 읽을 수 있어서, Actions 로그를 못 읽는 곳에서도 실패 까닭을 본다.
실패가 있으면 1로 끝난다. 파일이 없으면(빌드 실패 등) 2로 끝난다.
"""
import sys
import xml.etree.ElementTree as ET

NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
MAX_ERRORS = 10


def escape(text):
    """워크플로 명령의 값에서 줄바꿈과 % 를 감춘다."""
    return text.replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")


def main(path):
    try:
        root = ET.parse(path).getroot()
    except (OSError, ET.ParseError) as error:
        print(f"::error title=테스트 결과 없음::{escape(str(error))}")
        return 2

    counters = root.find("t:ResultSummary/t:Counters", NS)
    total = int(counters.get("total", 0))
    passed = int(counters.get("passed", 0))
    failed = int(counters.get("failed", 0)) + int(counters.get("error", 0))
    skipped = total - passed - failed

    failures = []
    for result in root.iterfind("t:Results/t:UnitTestResult", NS):
        if result.get("outcome") not in ("Failed", "Error"):
            continue
        name = result.get("testName", "?")
        message = result.findtext("t:Output/t:ErrorInfo/t:Message", default="", namespaces=NS).strip()
        stack = result.findtext("t:Output/t:ErrorInfo/t:StackTrace", default="", namespaces=NS).strip()
        where = next((line.strip() for line in stack.splitlines() if "Assets/" in line or "Assets\\" in line), "")
        failures.append((name, "\n".join(message.splitlines()[:6]), where))

    print(f"::notice title=EditMode 테스트::{total}개 중 통과 {passed}, 실패 {failed}, 건너뜀 {skipped}")
    for name, message, where in failures[:MAX_ERRORS]:
        body = message + (f"\n{where}" if where else "")
        print(f"::error title={escape(name)}::{escape(body)}")
    if len(failures) > MAX_ERRORS:
        print(f"::error title=실패 더 있음::{len(failures) - MAX_ERRORS}개 더 실패했다. 위 10개를 고친 뒤 다시 본다.")
    return 1 if failed else 0


if __name__ == "__main__":
    if len(sys.argv) != 2:
        print(__doc__)
        sys.exit(2)
    sys.exit(main(sys.argv[1]))

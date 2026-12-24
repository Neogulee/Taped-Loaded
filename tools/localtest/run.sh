#!/bin/bash
# 로컬에서 순수 C# 계층을 컴파일하고 EditMode 테스트를 돌린다(Unity·NuGet 없이).
#   tools/localtest/run.sh            전부
#   tools/localtest/run.sh GameFlow   이름에 "GameFlow"가 든 테스트만
#   tools/localtest/run.sh --sim 30   런 시뮬레이션을 전략마다 30판(시작 선물 측정은 뺀다). 결과는 ci/out/sim.md
# 준비(한 번): apt-get update && apt-get install -y --no-install-recommends dotnet-sdk-8.0
# nuget.org에 못 닿아도 되도록 빈 폴더를 패키지 원본으로 준다. .NET Standard 2.1 참조는 SDK와 같이 깔린다.
set -e
cd "$(dirname "$0")/../.."
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
mkdir -p ci/out/emptyfeed
FEED="-p:RestoreSources=$PWD/ci/out/emptyfeed -p:NuGetAudit=false"
if [ "$1" = "--sim" ]; then
  OUT=$(dotnet build ci/TapedLoaded.Balance -c Release $FEED -v q 2>&1 | grep -E 'error|Build succeeded' | sort -u)
  echo "$OUT"
  if echo "$OUT" | grep -q 'error'; then exit 1; fi
  dotnet ci/out/bin/TapedLoaded.Balance/Release/net8.0/TapedLoaded.Balance.dll --runs "${2:-30}" ci/out/sim.md 0 > /dev/null
  echo "ci/out/sim.md"
  exit 0
fi
# 컴파일이 깨지면 여기서 멈춘다(지난 빌드의 dll을 돌려 "통과"로 보이면 안 된다).
OUT=$(dotnet build tools/localtest/TapedLoaded.Tests.EditMode.csproj -c Release $FEED -v q 2>&1 | grep -E 'error|Build succeeded' | sed -E 's/ \[[^]]*\]$//' | sort -u)
echo "$OUT"
if echo "$OUT" | grep -q 'error'; then exit 1; fi
dotnet ci/out/bin/LocalTests/Release/net8.0/TapedLoaded.Tests.EditMode.dll "$@"
